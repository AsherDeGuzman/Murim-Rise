using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MurimRiseServer.Models;

namespace MurimRiseServer.Services;

/// <summary>
/// Loads canonical M0 JSON balance sheets directly from ../DesignData so the ASP.NET Core backend
/// and Unity client share one exact source of truth for realms, VIP tiers, and gacha drop tables.
/// </summary>
public sealed class GameDataCatalogService
{
    public JsonDocument CultivationDoc { get; }
    public JsonDocument MonetizationDoc { get; }
    public JsonDocument OrganizationsDoc { get; }
    public JsonDocument EconomyDoc { get; }

    public GameDataCatalogService(IWebHostEnvironment env)
    {
        string designDir = Path.GetFullPath(Path.Combine(env.ContentRootPath, "..", "DesignData"));
        CultivationDoc = LoadJson(Path.Combine(designDir, "cultivation_realms.json"));
        MonetizationDoc = LoadJson(Path.Combine(designDir, "monetization_vip_gacha.json"));
        OrganizationsDoc = LoadJson(Path.Combine(designDir, "organizations.json"));
        EconomyDoc = LoadJson(Path.Combine(designDir, "economy_crafting_seasons.json"));
    }

    private static JsonDocument LoadJson(string path)
    {
        if (!File.Exists(path))
            throw new FileNotFoundException($"Missing canonical M0 DesignData file: {path}");
        return JsonDocument.Parse(File.ReadAllText(path));
    }

    public (double baseQiPerSec, double baseCap, double baseAtk, double baseHp) GetRealmStats(int realmIndex, int subStageIndex)
    {
        var realms = CultivationDoc.RootElement.GetProperty("realms");
        int rIdx = Math.Clamp(realmIndex, 0, realms.GetArrayLength() - 1);
        var r = realms[rIdx];

        var subs = CultivationDoc.RootElement.GetProperty("subStageMultipliers");
        int sIdx = Math.Clamp(subStageIndex, 0, subs.GetArrayLength() - 1);
        var s = subs[sIdx];

        double qiRate = r.GetProperty("baseQiPerSec").GetDouble() * s.GetProperty("qiRateFactor").GetDouble();
        double qiCap = r.GetProperty("baseSubStageQiCap").GetDouble() * s.GetProperty("qiCapFactor").GetDouble();
        double statFac = s.GetProperty("statFactor").GetDouble();
        var bs = r.GetProperty("baseStats");
        double atk = bs.GetProperty("attack").GetDouble() * statFac;
        double hp = bs.GetProperty("maxHp").GetDouble() * statFac;
        return (qiRate, qiCap, atk, hp);
    }

    public (int tier, double offlineCapHours, double taxPercent, JsonElement? redEnvelope) ResolveVipTier(long cumulativeVipXp)
    {
        var tiers = MonetizationDoc.RootElement.GetProperty("vipPatronage").GetProperty("tiers");
        int bestTier = 0;
        double capHours = 8.0;
        double tax = 10.0;
        JsonElement? env = null;

        foreach (var t in tiers.EnumerateArray())
        {
            long req = t.GetProperty("cumulativeVipXp").GetInt64();
            if (cumulativeVipXp >= req)
            {
                bestTier = t.GetProperty("tier").GetInt32();
                capHours = t.GetProperty("offlineCapHours").GetDouble();
                tax = t.GetProperty("marketplaceTaxPercent").GetDouble();
                var re = t.GetProperty("factionRedEnvelopeGrant");
                env = re.ValueKind == JsonValueKind.Object ? re : null;
            }
        }
        return (bestTier, capHours, tax, env);
    }
}

/// <summary>
/// Thread-safe durable store for accounts, processed IAP receipts (idempotency),
/// Faction Red Envelopes, Anti-Cheat audit trail, and an append-only SHA-256 hash-chained
/// Immutable Currency Ledger (Master Plan Section 09 & Section 11).
/// </summary>
public sealed class ImmutableLedgerAndStore
{
    private readonly object _lock = new();
    private readonly string _dataDir;
    private readonly string _accountsPath;
    private readonly string _ledgerPath;
    private readonly string _receiptsPath;
    private readonly string _envelopesPath;
    private readonly string _antiCheatPath;

    private Dictionary<string, AccountRecord> _accounts = new();
    private HashSet<string> _processedReceipts = new();
    private List<FactionRedEnvelopeDto> _envelopes = new();
    private string _lastLedgerHash = "GENESIS_MURIM_RISE_LEDGER_V1";

    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };

    public sealed class AccountRecord
    {
        public string AccountId { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public PlayerSaveSnapshot Save { get; set; } = new();
    }

    public ImmutableLedgerAndStore(IWebHostEnvironment env)
    {
        _dataDir = Path.Combine(env.ContentRootPath, "DataStore");
        Directory.CreateDirectory(_dataDir);
        _accountsPath = Path.Combine(_dataDir, "accounts.json");
        _ledgerPath = Path.Combine(_dataDir, "currency_ledger.jsonl");
        _receiptsPath = Path.Combine(_dataDir, "processed_receipts.json");
        _envelopesPath = Path.Combine(_dataDir, "faction_envelopes.json");
        _antiCheatPath = Path.Combine(_dataDir, "anticheat_audit.jsonl");

        LoadFromDisk();
    }

    private void LoadFromDisk()
    {
        if (File.Exists(_accountsPath))
            _accounts = JsonSerializer.Deserialize<Dictionary<string, AccountRecord>>(File.ReadAllText(_accountsPath)) ?? new();
        if (File.Exists(_receiptsPath))
            _processedReceipts = JsonSerializer.Deserialize<HashSet<string>>(File.ReadAllText(_receiptsPath)) ?? new();
        if (File.Exists(_envelopesPath))
            _envelopes = JsonSerializer.Deserialize<List<FactionRedEnvelopeDto>>(File.ReadAllText(_envelopesPath)) ?? new();
        if (File.Exists(_ledgerPath))
        {
            var lastLine = File.ReadLines(_ledgerPath).LastOrDefault(l => !string.IsNullOrWhiteSpace(l));
            if (lastLine != null)
            {
                var entry = JsonSerializer.Deserialize<CurrencyLedgerEntry>(lastLine);
                if (entry != null && !string.IsNullOrEmpty(entry.EntryHash))
                    _lastLedgerHash = entry.EntryHash;
            }
        }
    }

    private void PersistAccountsLocked() => File.WriteAllText(_accountsPath, JsonSerializer.Serialize(_accounts, JsonOpts));
    private void PersistReceiptsLocked() => File.WriteAllText(_receiptsPath, JsonSerializer.Serialize(_processedReceipts, JsonOpts));
    private void PersistEnvelopesLocked() => File.WriteAllText(_envelopesPath, JsonSerializer.Serialize(_envelopes, JsonOpts));

    public AccountRecord? FindByUsername(string username)
    {
        lock (_lock)
            return _accounts.Values.FirstOrDefault(a => a.Username.Equals(username, StringComparison.OrdinalIgnoreCase));
    }

    public AccountRecord? FindByAccountId(string accountId)
    {
        lock (_lock)
            return _accounts.TryGetValue(accountId, out var acc) ? acc : null;
    }

    public void SaveAccount(AccountRecord record)
    {
        lock (_lock)
        {
            _accounts[record.AccountId] = record;
            PersistAccountsLocked();
        }
    }

    public bool TryMarkReceiptProcessed(string transactionId)
    {
        lock (_lock)
        {
            if (!_processedReceipts.Add(transactionId)) return false;
            PersistReceiptsLocked();
            return true;
        }
    }

    public CurrencyLedgerEntry AppendCurrencyChange(string accountId, string currencyType, long delta, long balanceAfter, string reason, string idempotencyKey)
    {
        lock (_lock)
        {
            var entry = new CurrencyLedgerEntry
            {
                AccountId = accountId,
                CurrencyType = currencyType,
                Delta = delta,
                BalanceAfter = balanceAfter,
                Reason = reason,
                IdempotencyKey = idempotencyKey,
                PrevHash = _lastLedgerHash
            };

            string payload = $"{entry.EntryId}|{entry.AccountId}|{entry.UtcTimestampUnix}|{entry.CurrencyType}|{entry.Delta}|{entry.BalanceAfter}|{entry.Reason}|{entry.IdempotencyKey}|{entry.PrevHash}";
            entry.EntryHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(payload)));
            _lastLedgerHash = entry.EntryHash;

            File.AppendAllText(_ledgerPath, JsonSerializer.Serialize(entry) + Environment.NewLine);
            return entry;
        }
    }

    public List<CurrencyLedgerEntry> GetRecentLedgerEntries(string accountId, int limit = 25)
    {
        lock (_lock)
        {
            if (!File.Exists(_ledgerPath)) return new();
            var list = new List<CurrencyLedgerEntry>();
            foreach (var line in File.ReadLines(_ledgerPath))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var e = JsonSerializer.Deserialize<CurrencyLedgerEntry>(line);
                if (e != null && e.AccountId == accountId) list.Add(e);
            }
            return list.TakeLast(limit).Reverse().ToList();
        }
    }

    public void AddRedEnvelope(FactionRedEnvelopeDto env)
    {
        lock (_lock)
        {
            _envelopes.Add(env);
            PersistEnvelopesLocked();
        }
    }

    public List<FactionRedEnvelopeDto> GetActiveEnvelopes(string factionId)
    {
        lock (_lock)
            return _envelopes.Where(e => e.RemainingSlots > 0 && (e.FactionId == factionId || e.FactionId == "unaffiliated")).ToList();
    }

    public (bool ok, long jadeAwarded, string msg) ClaimRedEnvelope(string envelopeId, string accountId)
    {
        lock (_lock)
        {
            var env = _envelopes.FirstOrDefault(e => e.EnvelopeId == envelopeId);
            if (env == null || env.RemainingSlots <= 0) return (false, 0, "Red Envelope depleted.");
            if (env.ClaimedAccountIds.Contains(accountId)) return (false, 0, "Already claimed this Red Envelope.");

            long share = Math.Max(15, env.TotalBoundJadePool / Math.Max(1, env.RemainingSlots + env.ClaimedAccountIds.Count));
            env.RemainingSlots--;
            env.ClaimedAccountIds.Add(accountId);
            PersistEnvelopesLocked();
            return (true, share, $"Claimed +{share} Bound Jade from {env.SenderUsername}'s {env.EnvelopeTier} Red Envelope!");
        }
    }

    public void LogAntiCheatAudit(AntiCheatAuditEntry audit)
    {
        lock (_lock)
            File.AppendAllText(_antiCheatPath, JsonSerializer.Serialize(audit) + Environment.NewLine);
    }
}

public sealed class AuthTokenService
{
    private readonly byte[] _signingKey;

    public AuthTokenService(IConfiguration config)
    {
        string secret = config["MurimRise:JwtHmacSecret"] ?? "MURIM_RISE_DEV_AUTHORITATIVE_SECRET_CHANGE_IN_PROD_2026";
        _signingKey = Encoding.UTF8.GetBytes(secret);
    }

    public string HashPassword(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);
        return $"{Convert.ToBase64String(salt)}:{Convert.ToBase64String(hash)}";
    }

    public bool VerifyPassword(string password, string stored)
    {
        var parts = stored.Split(':');
        if (parts.Length != 2) return false;
        byte[] salt = Convert.FromBase64String(parts[0]);
        byte[] expected = Convert.FromBase64String(parts[1]);
        byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);
        return CryptographicOperations.FixedTimeEquals(expected, actual);
    }

    public (string token, long expiresUnix) IssueToken(string accountId, string username)
    {
        long exp = DateTimeOffset.UtcNow.AddDays(7).ToUnixTimeSeconds();
        string payload = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{accountId}|{username}|{exp}"));
        string sig = Convert.ToBase64String(HMACSHA256.HashData(_signingKey, Encoding.UTF8.GetBytes(payload)));
        return ($"{payload}.{sig}", exp);
    }

    public string? ValidateToken(string? authHeader)
    {
        if (string.IsNullOrWhiteSpace(authHeader) || !authHeader.StartsWith("Bearer ")) return null;
        var parts = authHeader["Bearer ".Length..].Trim().Split('.');
        if (parts.Length != 2) return null;

        string expectedSig = Convert.ToBase64String(HMACSHA256.HashData(_signingKey, Encoding.UTF8.GetBytes(parts[0])));
        if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expectedSig), Encoding.UTF8.GetBytes(parts[1])))
            return null;

        var decoded = Encoding.UTF8.GetString(Convert.FromBase64String(parts[0])).Split('|');
        if (decoded.Length != 3 || !long.TryParse(decoded[2], out long exp)) return null;
        if (DateTimeOffset.UtcNow.ToUnixTimeSeconds() > exp) return null;
        return decoded[0];
    }
}
