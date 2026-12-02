using Microsoft.EntityFrameworkCore;
using MurimRise.Core.Config;
using MurimRise.Core.Contracts;
using MurimRise.Core.Formulas;
using MurimRise.Domain.Entities;
using MurimRise.Domain.Services;
using MurimRise.Infrastructure.Iap;
using MurimRise.Infrastructure.Persistence;

namespace MurimRise.Infrastructure.Services;

public sealed class DomainException : Exception
{
    public int StatusCode { get; }
    public string ErrorCode { get; }

    public DomainException(int statusCode, string errorCode, string message) : base(message)
    {
        StatusCode = statusCode;
        ErrorCode = errorCode;
    }
}

/// <summary>
/// Consolidated Authoritative M3 Backend Application Service covering Passes 1-5:
/// - Pass 1: Guest registration & profile loading
/// - Pass 2: Deterministic TimeProvider cultivation sync, offline claim & sub-stage refine
/// - Pass 3: Immutable currency ledger, daily VIP drip (15 XP/day) & Mockable IAP verification
/// - Pass 4: Atomic row-locked Gacha rolls (CSPRNG + pity + duplicate shard conversion)
/// - Pass 5: Breakthrough Trial stat-snapshot sessions, anti-cheat verification & Meridian Recovery
/// </summary>
public sealed class AuthoritativeGameplayService
{
    private readonly MurimRiseDbContext _db;
    private readonly TimeProvider _clock;
    private readonly IIapReceiptValidator _iapValidator;
    private readonly GachaEngine _gachaEngine;
    private readonly CombatVerifier _combatVerifier;

    public AuthoritativeGameplayService(
        MurimRiseDbContext db,
        TimeProvider clock,
        IIapReceiptValidator iapValidator,
        GachaEngine gachaEngine,
        CombatVerifier combatVerifier)
    {
        _db = db;
        _clock = clock;
        _iapValidator = iapValidator;
        _gachaEngine = gachaEngine;
        _combatVerifier = combatVerifier;
    }

    private DateTime UtcNow => _clock.GetUtcNow().UtcDateTime;

    // --- PASS 1: AUTH & PLAYER PROFILE ---

    public async Task<(Player player, bool isNew)> GuestLoginOrCreateAsync(string deviceId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(deviceId))
            throw new DomainException(400, "INVALID_DEVICE_ID", "deviceId is required.");

        string trimmed = deviceId.Trim();
        var existingAccount = await _db.Accounts.Include(a => a.Player).FirstOrDefaultAsync(a => a.DeviceId == trimmed, ct);
        if (existingAccount?.Player != null)
            return (existingAccount.Player, false);

        DateTime now = UtcNow;
        var account = new Account { DeviceId = trimmed, CreatedUtc = now };
        var player = new Player
        {
            AccountId = account.Id,
            DisplayName = "Disciple_" + (trimmed.Length >= 6 ? trimmed[..6] : trimmed),
            RealmIndex = 1,
            SubStage = 1,
            CurrentQi = 0.0,
            Silver = 1800,
            Jade = 320,
            VipLevel = 0,
            VipXp = 0,
            LastSavedUtc = now
        };

        _db.Accounts.Add(account);
        _db.Players.Add(player);
        _db.PlayerInventoryItems.Add(new PlayerInventoryItem
        {
            PlayerId = player.Id,
            ItemId = "pill_qi_gathering",
            ItemType = InventoryItemType.Pill,
            Quantity = 1,
            StarLevel = 1
        });
        _db.PlayerInventoryItems.Add(new PlayerInventoryItem
        {
            PlayerId = player.Id,
            ItemId = "calming_pill",
            ItemType = InventoryItemType.Pill,
            Quantity = 2,
            StarLevel = 1
        });

        await _db.SaveChangesAsync(ct);
        return (player, true);
    }

    public async Task<PlayerStateDto> GetProfileAsync(Guid playerId, CancellationToken ct = default)
    {
        var player = await _db.Players.AsNoTracking().FirstOrDefaultAsync(p => p.Id == playerId, ct)
            ?? throw new DomainException(404, "PLAYER_NOT_FOUND", "Player not found.");

        var inventory = await _db.PlayerInventoryItems.AsNoTracking()
            .Where(i => i.PlayerId == playerId)
            .Select(i => new InventoryItemDto
            {
                ItemId = i.ItemId,
                ItemType = i.ItemType.ToString(),
                Quantity = i.Quantity,
                StarLevel = i.StarLevel
            })
            .ToListAsync(ct);

        return new PlayerStateDto
        {
            PlayerId = player.Id,
            DisplayName = player.DisplayName,
            RealmIndex = player.RealmIndex,
            SubStage = player.SubStage,
            CurrentQi = player.CurrentQi,
            QiPerSec = ComputePlayerQiPerSec(player),
            Silver = player.Silver,
            Jade = player.Jade,
            VipLevel = player.VipLevel,
            VipXp = player.VipXp,
            HasSupremeCard = player.HasSupremeCard,
            MeridianRecoveryUntilUtc = player.MeridianRecoveryUntilUtc,
            Inventory = inventory
        };
    }

    // --- PASS 2: CULTIVATION & OFFLINE CLAIMS ---

    public async Task<CultivationSyncResponse> SyncCultivationAsync(Guid playerId, CancellationToken ct = default)
    {
        await using var tx = await BeginOptionalTransactionAsync(ct);
        var player = await _db.LockPlayerForUpdateAsync(playerId, ct)
            ?? throw new DomainException(404, "PLAYER_NOT_FOUND", "Player not found.");

        DateTime now = UtcNow;
        double elapsedSec = Math.Max(0.0, (now - player.LastSavedUtc).TotalSeconds);
        double qiPerSec = ComputePlayerQiPerSec(player);
        double capHours = CultivationMath.GetTotalOfflineCapHours(player.RealmIndex, player.VipLevel, player.HasSupremeCard);
        double clampedSec = Math.Min(elapsedSec, capHours * 3600.0);
        double qiAdded = qiPerSec * clampedSec;

        player.CurrentQi += qiAdded;
        player.LastSavedUtc = now;

        await _db.SaveChangesAsync(ct);
        if (tx != null) await tx.CommitAsync(ct);

        return new CultivationSyncResponse
        {
            QiAdded = qiAdded,
            CurrentQi = player.CurrentQi,
            QiPerSec = qiPerSec
        };
    }

    public async Task<OfflineClaimResponseDto> ClaimOfflineAsync(Guid playerId, CancellationToken ct = default)
    {
        await using var tx = await BeginOptionalTransactionAsync(ct);
        var player = await _db.LockPlayerForUpdateAsync(playerId, ct)
            ?? throw new DomainException(404, "PLAYER_NOT_FOUND", "Player not found.");

        DateTime now = UtcNow;
        double secondsAway = Math.Max(0.0, (now - player.LastSavedUtc).TotalSeconds);
        double capHours = CultivationMath.GetTotalOfflineCapHours(player.RealmIndex, player.VipLevel, player.HasSupremeCard);
        double cappedSeconds = Math.Min(secondsAway, capHours * 3600.0);
        double efficiency = CultivationMath.GetOfflineEfficiency(player.VipLevel, player.HasSupremeCard);
        double qiPerSec = ComputePlayerQiPerSec(player);
        double qiEarned = CultivationMath.CalculateOfflineQi(qiPerSec, secondsAway, capHours, efficiency);

        player.CurrentQi += qiEarned;
        player.LastSavedUtc = now;

        await _db.SaveChangesAsync(ct);
        if (tx != null) await tx.CommitAsync(ct);

        return new OfflineClaimResponseDto
        {
            SecondsAway = secondsAway,
            CappedSeconds = cappedSeconds,
            Efficiency = efficiency,
            QiEarned = qiEarned,
            CurrentQi = player.CurrentQi
        };
    }

    public async Task<RefineResponseDto> RefineSubStageAsync(Guid playerId, CancellationToken ct = default)
    {
        await using var tx = await BeginOptionalTransactionAsync(ct);
        var player = await _db.LockPlayerForUpdateAsync(playerId, ct)
            ?? throw new DomainException(404, "PLAYER_NOT_FOUND", "Player not found.");

        if (player.SubStage >= RealmTable.SubStagesPerRealm)
            throw new DomainException(400, ErrorCodes.PeakRequiresBreakthrough, "At Peak sub-stage (4). Clear Breakthrough Trial to advance realm.");

        double cost = CultivationMath.GetSubStageCost(player.RealmIndex, player.SubStage);
        if (player.CurrentQi + 0.0001 < cost)
            throw new DomainException(400, ErrorCodes.InsufficientQi, $"Insufficient Qi: need {cost:0.##}, have {player.CurrentQi:0.##}.");

        player.CurrentQi = Math.Max(0.0, player.CurrentQi - cost);
        player.SubStage++;
        player.LastSavedUtc = UtcNow;

        await _db.SaveChangesAsync(ct);
        if (tx != null) await tx.CommitAsync(ct);

        return new RefineResponseDto
        {
            RealmIndex = player.RealmIndex,
            SubStage = player.SubStage,
            QiSpent = cost,
            CurrentQi = player.CurrentQi
        };
    }

    // --- PASS 3: LEDGER, VIP & MOCKABLE IAP ---

    public async Task<VipDailyClaimResponse> ClaimDailyVipAsync(Guid playerId, string idempotencyKey, CancellationToken ct = default)
    {
        await using var tx = await BeginOptionalTransactionAsync(ct);
        var player = await _db.LockPlayerForUpdateAsync(playerId, ct)
            ?? throw new DomainException(404, "PLAYER_NOT_FOUND", "Player not found.");

        DateTime now = UtcNow;
        if (player.LastDailyVipClaimUtc.HasValue && player.LastDailyVipClaimUtc.Value.Date == now.Date)
            throw new DomainException(409, ErrorCodes.DailyVipAlreadyClaimed, "Daily VIP XP already claimed for today (UTC).");

        long xpGrant = VipTable.DailyLoginVipXpDrip; // 15 VIP XP/day
        player.VipXp += xpGrant;
        player.VipLevel = VipTable.ResolveTierFromXp(player.VipXp);
        player.LastDailyVipClaimUtc = now;

        _db.CurrencyLedger.Add(new CurrencyLedgerEntry
        {
            PlayerId = player.Id,
            CurrencyType = CurrencyType.VipXp,
            Delta = xpGrant,
            BalanceAfter = player.VipXp,
            Reason = "vip_daily_login_drip",
            IdempotencyKey = idempotencyKey,
            CreatedUtc = now
        });

        await _db.SaveChangesAsync(ct);
        if (tx != null) await tx.CommitAsync(ct);

        return new VipDailyClaimResponse
        {
            VipXpGranted = xpGrant,
            TotalVipXp = player.VipXp,
            VipLevel = player.VipLevel
        };
    }

    public async Task<IapVerifyResponse> VerifyIapAsync(Guid playerId, IapVerifyRequest req, string idempotencyKey, CancellationToken ct = default)
    {
        var validation = await _iapValidator.ValidateAsync(req.Platform, req.ProductId, req.ReceiptToken, ct);
        if (!validation.IsValid || validation.Product == null)
            throw new DomainException(400, ErrorCodes.InvalidReceipt, validation.Error ?? "Invalid receipt.");

        await using var tx = await BeginOptionalTransactionAsync(ct);
        var player = await _db.LockPlayerForUpdateAsync(playerId, ct)
            ?? throw new DomainException(404, "PLAYER_NOT_FOUND", "Player not found.");

        bool duplicate = await _db.IapReceipts.AnyAsync(r => r.ReceiptToken == req.ReceiptToken, ct);
        if (duplicate)
            throw new DomainException(409, ErrorCodes.DuplicateReceipt, "Receipt token has already been verified.");

        DateTime now = UtcNow;
        var product = validation.Product;
        bool alreadyBoughtProduct = await _db.PlayerFirstPurchaseFlags
            .AnyAsync(f => f.PlayerId == player.Id && f.ProductId == product.ProductId, ct);

        bool applyFirstBuyDouble = product.EligibleForFirstBuyDouble && !alreadyBoughtProduct;
        long jadeGranted = applyFirstBuyDouble ? product.BaseJade * 2 : product.BaseJade;
        long vipXpGranted = MockIapValidator.CalculateVipXpFromCents(product.UsdCents);

        if (!alreadyBoughtProduct)
        {
            _db.PlayerFirstPurchaseFlags.Add(new PlayerFirstPurchaseFlag
            {
                PlayerId = player.Id,
                ProductId = product.ProductId,
                ClaimedUtc = now
            });
        }

        if (product.GrantsSupremeCard)
            player.HasSupremeCard = true;

        player.Jade += jadeGranted;
        player.VipXp += vipXpGranted;
        player.VipLevel = VipTable.ResolveTierFromXp(player.VipXp);

        _db.IapReceipts.Add(new IapReceipt
        {
            PlayerId = player.Id,
            StorePlatform = validation.Platform,
            ReceiptToken = req.ReceiptToken,
            ProductId = product.ProductId,
            UsdCents = product.UsdCents,
            JadeGranted = jadeGranted,
            VipXpGranted = vipXpGranted,
            VerifiedUtc = now
        });

        _db.CurrencyLedger.Add(new CurrencyLedgerEntry
        {
            PlayerId = player.Id,
            CurrencyType = CurrencyType.Jade,
            Delta = jadeGranted,
            BalanceAfter = player.Jade,
            Reason = $"iap:{product.ProductId}",
            IdempotencyKey = idempotencyKey,
            CreatedUtc = now
        });

        _db.CurrencyLedger.Add(new CurrencyLedgerEntry
        {
            PlayerId = player.Id,
            CurrencyType = CurrencyType.VipXp,
            Delta = vipXpGranted,
            BalanceAfter = player.VipXp,
            Reason = $"iap_vip:{product.ProductId}",
            IdempotencyKey = idempotencyKey,
            CreatedUtc = now
        });

        await _db.SaveChangesAsync(ct);
        if (tx != null) await tx.CommitAsync(ct);

        return new IapVerifyResponse
        {
            ProductId = product.ProductId,
            JadeGranted = jadeGranted,
            VipXpGranted = vipXpGranted,
            WasFirstPurchaseBonus = applyFirstBuyDouble,
            TotalJade = player.Jade,
            VipLevel = player.VipLevel,
            TotalVipXp = player.VipXp
        };
    }

    public async Task<List<CurrencyLedgerEntryDto>> GetLedgerAsync(Guid playerId, int limit, CancellationToken ct = default)
    {
        int clamped = Math.Clamp(limit, 1, 200);
        return await _db.CurrencyLedger.AsNoTracking()
            .Where(l => l.PlayerId == playerId)
            .OrderByDescending(l => l.CreatedUtc)
            .Take(clamped)
            .Select(l => new CurrencyLedgerEntryDto
            {
                Id = l.Id,
                CurrencyType = l.CurrencyType.ToString(),
                Delta = l.Delta,
                BalanceAfter = l.BalanceAfter,
                Reason = l.Reason,
                IdempotencyKey = l.IdempotencyKey,
                CreatedUtc = l.CreatedUtc
            })
            .ToListAsync(ct);
    }

    // --- PASS 4: GACHA ENGINE (PAVILION OF LOST ARTS) ---

    public async Task<List<GachaBannerViewDto>> GetGachaBannersAsync(Guid playerId, CancellationToken ct = default)
    {
        var pities = await _db.GachaPityStates.AsNoTracking()
            .Where(p => p.PlayerId == playerId)
            .ToDictionaryAsync(p => p.BannerId, StringComparer.OrdinalIgnoreCase, ct);

        var views = new List<GachaBannerViewDto>();
        foreach (var banner in GachaTables.AllBanners)
        {
            pities.TryGetValue(banner.BannerId, out var state);
            views.Add(new GachaBannerViewDto
            {
                BannerId = banner.BannerId,
                DisplayName = banner.DisplayName,
                SinglePullJadeCost = GachaTables.SinglePullJadeCost,
                TenPullJadeCost = GachaTables.TenPullJadeCost,
                LegendaryHardPity = banner.LegendaryHardPity,
                MythicHardPity = banner.MythicHardPity,
                TenPullEpicPlusGuarantee = true,
                PublishedRates = _gachaEngine.GetPublishedRates(banner.BannerId),
                PlayerPity = new GachaPityStateDto
                {
                    BannerId = banner.BannerId,
                    PullsSinceEpic = state?.PullsSinceEpic ?? 0,
                    PullsSinceLegendary = state?.PullsSinceLegendary ?? 0,
                    PullsSinceMythic = state?.PullsSinceMythic ?? 0,
                    GuaranteedFeaturedNext = state?.GuaranteedFeaturedNext ?? false
                }
            });
        }

        return views;
    }

    public async Task<GachaPullResponse> PullGachaAsync(Guid playerId, GachaPullRequest req, string idempotencyKey, CancellationToken ct = default)
    {
        if (req.Count != 1 && req.Count != 10)
            throw new DomainException(400, ErrorCodes.InvalidPullCount, "Gacha pull count must be 1 or 10.");

        var resolved = _gachaEngine.ResolveBanner(req.BannerId)
            ?? throw new DomainException(400, ErrorCodes.InvalidBanner, $"Unknown bannerId: {req.BannerId}");
        string canonicalBannerId = resolved.banner.BannerId;

        long totalCost = req.Count == 10 ? GachaTables.TenPullJadeCost : GachaTables.SinglePullJadeCost;

        await using var tx = await BeginOptionalTransactionAsync(ct);
        var player = await _db.LockPlayerForUpdateAsync(playerId, ct)
            ?? throw new DomainException(404, "PLAYER_NOT_FOUND", "Player not found.");

        if (player.Jade < totalCost)
            throw new DomainException(400, ErrorCodes.InsufficientJade, $"Insufficient Jade: need {totalCost}, have {player.Jade}.");

        DateTime now = UtcNow;
        player.Jade -= totalCost;

        _db.CurrencyLedger.Add(new CurrencyLedgerEntry
        {
            PlayerId = player.Id,
            CurrencyType = CurrencyType.Jade,
            Delta = -totalCost,
            BalanceAfter = player.Jade,
            Reason = $"gacha_pull:{canonicalBannerId}x{req.Count}",
            IdempotencyKey = idempotencyKey,
            CreatedUtc = now
        });

        var pity = await _db.GachaPityStates.FirstOrDefaultAsync(p => p.PlayerId == player.Id && p.BannerId == canonicalBannerId, ct);
        if (pity == null)
        {
            pity = new GachaPityState { PlayerId = player.Id, BannerId = canonicalBannerId };
            _db.GachaPityStates.Add(pity);
        }

        var rolls = _gachaEngine.RollBatch(canonicalBannerId, req.Count, pity);
        var invMap = await _db.PlayerInventoryItems
            .Where(i => i.PlayerId == player.Id)
            .ToDictionaryAsync(i => i.ItemId, StringComparer.OrdinalIgnoreCase, ct);

        var resultDtos = new List<GachaPullItemResultDto>(rolls.Count);
        foreach (var roll in rolls)
        {
            bool isDup = invMap.TryGetValue(roll.Item.ItemId, out var owned);
            int shards = 0;
            int dust = 0;

            if (!isDup)
            {
                var newItem = new PlayerInventoryItem
                {
                    PlayerId = player.Id,
                    ItemId = roll.Item.ItemId,
                    ItemType = roll.Item.ItemType,
                    Quantity = 1,
                    StarLevel = 1
                };
                _db.PlayerInventoryItems.Add(newItem);
                invMap[roll.Item.ItemId] = newItem;
            }
            else
            {
                shards = GachaTables.GetDuplicateShards(roll.Item.Rarity);
                if (roll.Item.Rarity == GachaRarity.Rare && owned!.StarLevel >= GachaTables.MaxAwakeningStars)
                {
                    dust = shards;
                    shards = 0;
                    AddOrIncrementInventory(player.Id, invMap, "refining_dust", InventoryItemType.Dust, dust);
                }
                else
                {
                    AddOrIncrementInventory(player.Id, invMap, $"shard_{roll.Item.ItemId}", InventoryItemType.Shard, shards);
                }
            }

            resultDtos.Add(new GachaPullItemResultDto
            {
                ItemId = roll.Item.ItemId,
                Name = roll.Item.Name,
                ItemType = roll.Item.ItemType.ToString(),
                Rarity = roll.Item.Rarity.ToString(),
                IsDuplicate = isDup,
                ShardsGranted = shards,
                RefiningDustGranted = dust,
                TriggeredHardPity = roll.TriggeredHardPity
            });
        }

        await _db.SaveChangesAsync(ct);
        if (tx != null) await tx.CommitAsync(ct);

        return new GachaPullResponse
        {
            RemainingJade = player.Jade,
            Results = resultDtos,
            UpdatedPity = new GachaPityStateDto
            {
                BannerId = pity.BannerId,
                PullsSinceEpic = pity.PullsSinceEpic,
                PullsSinceLegendary = pity.PullsSinceLegendary,
                PullsSinceMythic = pity.PullsSinceMythic,
                GuaranteedFeaturedNext = pity.GuaranteedFeaturedNext
            }
        };
    }

    // --- PASS 5: COMBAT VERIFICATION & BREAKTHROUGH TRIALS ---

    public async Task<TrialStartResponse> StartBreakthroughTrialAsync(Guid playerId, CancellationToken ct = default)
    {
        await using var tx = await BeginOptionalTransactionAsync(ct);
        var player = await _db.LockPlayerForUpdateAsync(playerId, ct)
            ?? throw new DomainException(404, "PLAYER_NOT_FOUND", "Player not found.");

        DateTime now = UtcNow;
        if (player.RealmIndex >= RealmTable.MaxRealmNumber)
            throw new DomainException(400, "REALM_CAP_REACHED", "Player has already reached Martial Saint cap.");
        if (player.SubStage < RealmTable.SubStagesPerRealm)
            throw new DomainException(400, "NOT_AT_PEAK", "Must reach Peak sub-stage (4) before starting a Breakthrough Trial.");
        if (player.MeridianRecoveryUntilUtc.HasValue && player.MeridianRecoveryUntilUtc.Value > now)
            throw new DomainException(400, ErrorCodes.MeridianRecoveryActive, "Meridian Recovery cooldown is active.");

        double peakCost = CultivationMath.GetSubStageCost(player.RealmIndex, RealmTable.SubStagesPerRealm);
        if (player.CurrentQi + 0.0001 < peakCost)
            throw new DomainException(400, ErrorCodes.InsufficientQi, $"Need {peakCost:0.##} Qi at Peak before challenging the trial.");

        var realm = RealmTable.GetByNumber(player.RealmIndex);
        var pillItem = await _db.PlayerInventoryItems.FirstOrDefaultAsync(
            i => i.PlayerId == player.Id && i.ItemId == realm.BreakthroughPillId, ct);
        if (pillItem == null || pillItem.Quantity < realm.BreakthroughPillQty)
            throw new DomainException(400, ErrorCodes.InsufficientPills, $"Need {realm.BreakthroughPillQty}x {realm.BreakthroughPillName}.");

        // Authoritative server-side stat snapshot
        var (atk, hp, def, cp) = ComputePlayerSnapshotStats(player);
        var bossConfig = BuildTrialBossConfig(player.RealmIndex + 1, hp, def, cp);

        var session = new TrialSession
        {
            PlayerId = player.Id,
            TargetRealm = player.RealmIndex + 1,
            SnapshotAtk = atk,
            SnapshotHp = hp,
            SnapshotDef = def,
            SnapshotCp = cp,
            StartedUtc = now,
            ExpiresUtc = now.AddSeconds(bossConfig.TimeLimitSeconds + 30),
            Status = TrialSessionStatus.Active
        };

        _db.TrialSessions.Add(session);
        await _db.SaveChangesAsync(ct);
        if (tx != null) await tx.CommitAsync(ct);

        return new TrialStartResponse
        {
            TrialSessionId = session.Id,
            BossConfig = bossConfig,
            ExpiresUtc = session.ExpiresUtc
        };
    }

    public async Task<TrialCompleteResponse> CompleteBreakthroughTrialAsync(Guid playerId, TrialCompleteRequest req, CancellationToken ct = default)
    {
        await using var tx = await BeginOptionalTransactionAsync(ct);
        var player = await _db.LockPlayerForUpdateAsync(playerId, ct)
            ?? throw new DomainException(404, "PLAYER_NOT_FOUND", "Player not found.");

        var session = await _db.TrialSessions.FirstOrDefaultAsync(
            s => s.Id == req.TrialSessionId && s.PlayerId == playerId, ct)
            ?? throw new DomainException(404, ErrorCodes.TrialNotFound, "Trial session not found.");

        DateTime now = UtcNow;
        var bossConfig = BuildTrialBossConfig(session.TargetRealm, session.SnapshotHp, session.SnapshotDef, session.SnapshotCp);
        var verification = _combatVerifier.VerifyBreakthroughTrial(session, req, bossConfig.BossMaxHp, bossConfig.BossDef, now);

        if (!verification.IsValid)
        {
            session.Status = TrialSessionStatus.Rejected;
            await _db.SaveChangesAsync(ct);
            if (tx != null) await tx.CommitAsync(ct);
            throw new DomainException(422, ErrorCodes.CombatVerificationRejected, verification.Reason);
        }

        bool isVictory = string.Equals(req.Outcome, "Victory", StringComparison.OrdinalIgnoreCase);
        if (isVictory)
        {
            var realm = RealmTable.GetByNumber(player.RealmIndex);
            var pillItem = await _db.PlayerInventoryItems.FirstOrDefaultAsync(
                i => i.PlayerId == player.Id && i.ItemId == realm.BreakthroughPillId, ct);
            if (pillItem != null)
                pillItem.Quantity = Math.Max(0, pillItem.Quantity - realm.BreakthroughPillQty);

            player.RealmIndex = Math.Min(RealmTable.MaxRealmNumber, session.TargetRealm);
            player.SubStage = 1;
            player.CurrentQi = 0.0;
            player.MeridianRecoveryUntilUtc = null;
            session.Status = TrialSessionStatus.Passed;
        }
        else
        {
            // Zero-RNG Defeat rule: keep CurrentQi and Breakthrough Pills intact; apply 30-min Meridian Recovery
            player.MeridianRecoveryUntilUtc = now.AddSeconds(CultivationMath.MeridianRecoveryCooldownSeconds);
            session.Status = TrialSessionStatus.Failed;
        }

        await _db.SaveChangesAsync(ct);
        if (tx != null) await tx.CommitAsync(ct);

        return new TrialCompleteResponse
        {
            Status = session.Status.ToString(),
            Message = isVictory ? $"Breakthrough verified! Advanced to Realm {player.RealmIndex}." : "Trial failed. Stored Qi preserved; 30-min Meridian Recovery applied.",
            RealmIndex = player.RealmIndex,
            SubStage = player.SubStage,
            CurrentQi = player.CurrentQi,
            MeridianRecoveryUntilUtc = player.MeridianRecoveryUntilUtc
        };
    }

    public async Task<TrialRecoverResponse> RecoverMeridiansAsync(Guid playerId, TrialRecoverRequest req, string idempotencyKey, CancellationToken ct = default)
    {
        await using var tx = await BeginOptionalTransactionAsync(ct);
        var player = await _db.LockPlayerForUpdateAsync(playerId, ct)
            ?? throw new DomainException(404, "PLAYER_NOT_FOUND", "Player not found.");

        DateTime now = UtcNow;
        var pill = await _db.PlayerInventoryItems.FirstOrDefaultAsync(
            i => i.PlayerId == player.Id && i.ItemId == "calming_pill", ct);

        bool useJade = string.Equals(req.Method, "Jade", StringComparison.OrdinalIgnoreCase);
        if (useJade)
        {
            long cost = CultivationMath.MeridianRecoveryJadeSkipCost; // 50 Jade
            if (player.Jade < cost)
                throw new DomainException(400, ErrorCodes.InsufficientJade, $"Need {cost} Jade to clear Meridian Recovery.");

            player.Jade -= cost;
            player.MeridianRecoveryUntilUtc = null;
            _db.CurrencyLedger.Add(new CurrencyLedgerEntry
            {
                PlayerId = player.Id,
                CurrencyType = CurrencyType.Jade,
                Delta = -cost,
                BalanceAfter = player.Jade,
                Reason = "meridian_recovery_skip",
                IdempotencyKey = idempotencyKey,
                CreatedUtc = now
            });
        }
        else
        {
            if (pill == null || pill.Quantity < 1)
                throw new DomainException(400, ErrorCodes.InsufficientPills, "Need 1x Calming Pill to clear Meridian Recovery.");

            pill.Quantity -= 1;
            player.MeridianRecoveryUntilUtc = null;
        }

        await _db.SaveChangesAsync(ct);
        if (tx != null) await tx.CommitAsync(ct);

        return new TrialRecoverResponse
        {
            Recovered = true,
            MethodUsed = useJade ? "Jade" : "CalmingPill",
            RemainingJade = player.Jade,
            RemainingCalmingPills = pill?.Quantity ?? 0
        };
    }

    // --- HELPERS ---

    private double ComputePlayerQiPerSec(Player player)
    {
        var vip = VipTable.GetTier(player.VipLevel);
        double cardMult = player.HasSupremeCard ? 0.20 : 0.0;
        return CultivationMath.GetEffectiveQiPerSecForRealm(player.RealmIndex, 0.0, 0.0, vip.IdleQiBonus + cardMult, 0.0);
    }

    private static (double atk, double hp, double def, double cp) ComputePlayerSnapshotStats(Player player)
    {
        double scale = Math.Pow(2.4, player.RealmIndex - 1) * (1.0 + (player.SubStage - 1) * 0.16);
        double atk = Math.Round(48.0 * scale);
        double hp = Math.Round(600.0 * scale);
        double def = Math.Round(26.0 * scale);
        double critRate = 5.0 + (player.RealmIndex - 1) * 2.0;
        double cp = CombatMath.CalculateCombatPower(atk, hp, def, critRate, 10.0 * player.RealmIndex);
        return (atk, hp, def, cp);
    }

    private static TrialBossConfigDto BuildTrialBossConfig(int targetRealm, double heroHp, double heroDef, double heroCp)
    {
        return new TrialBossConfigDto
        {
            BossName = $"Gatekeeper of Realm {targetRealm}",
            TargetRealm = targetRealm,
            BossMaxHp = Math.Round(heroHp * 3.2),
            BossDef = Math.Round(heroDef * 1.15),
            RecommendedAutoCp = Math.Round(heroCp * 1.15),
            ClearableManualCp = Math.Round(heroCp * 0.92),
            TimeLimitSeconds = 120
        };
    }

    private void AddOrIncrementInventory(Guid playerId, Dictionary<string, PlayerInventoryItem> map, string itemId, InventoryItemType type, long delta)
    {
        if (map.TryGetValue(itemId, out var existing))
        {
            existing.Quantity += delta;
        }
        else
        {
            var created = new PlayerInventoryItem
            {
                PlayerId = playerId,
                ItemId = itemId,
                ItemType = type,
                Quantity = delta,
                StarLevel = 1
            };
            _db.PlayerInventoryItems.Add(created);
            map[itemId] = created;
        }
    }

    private async Task<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction?> BeginOptionalTransactionAsync(CancellationToken ct)
    {
        if (_db.Database.IsRelational())
            return await _db.Database.BeginTransactionAsync(ct);
        return null;
    }
}
