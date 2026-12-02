using Microsoft.EntityFrameworkCore;
using MurimRise.Core.Config;
using MurimRise.Core.Contracts;
using MurimRise.Domain.Entities;
using MurimRise.Infrastructure.Persistence;

namespace MurimRise.Infrastructure.Services;

/// <summary>
/// Authoritative M6 Service for the 4-Week Seasonal Faction War Cycle,
/// Regional Truce Meter, Three War Fronts, Underdog Point Scaling,
/// 30-Day Asymmetric Leadership (Orthodox 50/50 Assembly+Council vs Cult 100% Blood Succession),
/// Daily Strategic Decrees (max 2/day), Abdication, and Faction Red Envelopes.
/// </summary>
public sealed class SeasonalWarAndLeadershipService
{
    private readonly MurimRiseDbContext _db;
    private readonly TimeProvider _clock;
    private readonly ISeasonWeekProvider _seasonWeekProvider;

    public SeasonalWarAndLeadershipService(
        MurimRiseDbContext db,
        TimeProvider clock,
        ISeasonWeekProvider seasonWeekProvider)
    {
        _db = db;
        _clock = clock;
        _seasonWeekProvider = seasonWeekProvider;
    }

    private DateTime UtcNow => _clock.GetUtcNow().UtcDateTime;

    // =========================================================================
    // 1. 4-WEEK SEASON CYCLE & REGIONAL TRUCE METER
    // =========================================================================

    public async Task<SeasonStateDto> GetCurrentSeasonAsync(CancellationToken ct = default)
    {
        var season = await GetOrCreateActiveSeasonAsync(ct);
        var (orthPop, cultPop) = await GetFactionPopulationsAsync(ct);
        return ToSeasonDto(season, orthPop, cultPop);
    }

    public async Task<SeasonStateDto> SetSeasonWeekAsync(int week, CancellationToken ct = default)
    {
        int clamped = Math.Clamp(week, 1, SeasonalWarCatalog.CycleDurationWeeks);
        var season = await GetOrCreateActiveSeasonAsync(ct);
        season.CurrentWeek = clamped;
        season.UpdatedUtc = UtcNow;
        if (_seasonWeekProvider is DefaultSeasonWeekProvider mutable)
            mutable.CurrentSeasonWeek = clamped;

        await _db.SaveChangesAsync(ct);
        var (orthPop, cultPop) = await GetFactionPopulationsAsync(ct);
        return ToSeasonDto(season, orthPop, cultPop);
    }

    // =========================================================================
    // 2. THREE WAR FRONTS & UNDERDOG POINT SCALING
    // =========================================================================

    public async Task<WarFrontContributeResponse> ContributeToWarFrontAsync(Guid playerId, WarFrontContributeRequest req, string idempotencyKey, CancellationToken ct = default)
    {
        if (!Enum.TryParse<WarFrontKind>(req.Front, true, out var front))
            throw new DomainException(400, M6ErrorCodes.InvalidWarFront, $"Invalid war front: {req.Front}");

        double rawPoints = Math.Clamp(req.RawPoints, 1.0, 2500.0);

        await using var tx = await BeginOptionalTransactionAsync(ct);
        var player = await _db.LockPlayerForUpdateAsync(playerId, ct)
            ?? throw new DomainException(404, "PLAYER_NOT_FOUND", "Player not found.");
        var membership = await _db.PlayerOrgMemberships.AsNoTracking().FirstOrDefaultAsync(m => m.PlayerId == player.Id, ct);
        var faction = membership?.Faction ?? FactionType.Unaffiliated;
        if (faction == FactionType.Unaffiliated)
            throw new DomainException(403, M4ErrorCodes.WrongFactionForOrg, "Join Orthodox Alliance or Heavenly Demon Cult to participate in Seasonal Faction Wars.");

        var season = await GetOrCreateActiveSeasonAsync(ct);
        var (orthPop, cultPop) = await GetFactionPopulationsAsync(ct);

        double underdogMult = faction == FactionType.Orthodox
            ? SeasonalWarCatalog.CalculateUnderdogMultiplier(orthPop, cultPop)
            : SeasonalWarCatalog.CalculateUnderdogMultiplier(cultPop, orthPop);

        double fortressBuffApplied = 0.0;
        DateTime now = UtcNow;

        if (front == WarFrontKind.SupplyLinesSabotage)
        {
            double buffDelta = 1.5;
            if (req.ConsumeSupplyWarKit)
            {
                var kit = await _db.PlayerInventoryItems.FirstOrDefaultAsync(
                    i => i.PlayerId == player.Id && i.ItemId == "war_kit_supply_line", ct);
                if (kit == null || kit.Quantity < 1)
                    throw new DomainException(400, M6ErrorCodes.MissingWarKit, "Requires 1x Supply Line War Kit (crafted in Formation Workshop).");

                kit.Quantity -= 1;
                buffDelta = 5.0; // Crafted War Kits heavily reinforce frontline fortresses!
                rawPoints *= 1.5;
            }

            if (faction == FactionType.Orthodox)
                season.OrthodoxSupplyBuffPct = Math.Min(SeasonalWarCatalog.MaxSupplyLineFortressBuffPercent, season.OrthodoxSupplyBuffPct + buffDelta);
            else
                season.CultSupplyBuffPct = Math.Min(SeasonalWarCatalog.MaxSupplyLineFortressBuffPercent, season.CultSupplyBuffPct + buffDelta);
        }
        else if (front == WarFrontKind.FrontlineStrongholds)
        {
            fortressBuffApplied = faction == FactionType.Orthodox ? season.OrthodoxSupplyBuffPct : season.CultSupplyBuffPct;
        }

        // Check active WarRally Strategic Decree (+10% War Score)
        bool hasWarRally = await _db.StrategicDecrees.AnyAsync(
            d => d.Faction == faction && d.DecreeKind == StrategicDecreeKind.WarRally && d.ExpiresUtc > now, ct);
        double decreeMult = hasWarRally ? 1.10 : 1.00;

        double awarded = Math.Round(rawPoints * (1.0 + fortressBuffApplied / 100.0) * underdogMult * decreeMult, 2);

        if (faction == FactionType.Orthodox) season.OrthodoxWarScore += awarded;
        else season.CultWarScore += awarded;

        // Escalate Regional Truce Meter (Uneasy Peace -> Border Skirmishes -> Broken Truce)
        double truceBump = Math.Min(12.0, Math.Max(1.0, awarded / 100.0));
        season.RegionalTrucePercent = Math.Min(100.0, season.RegionalTrucePercent + truceBump);
        season.UpdatedUtc = now;

        _db.WarFrontContributions.Add(new WarFrontContribution
        {
            SeasonNumber = season.SeasonNumber,
            PlayerId = player.Id,
            Faction = faction,
            OrgId = membership?.OrgId,
            Front = front,
            PointsAwarded = awarded,
            CreatedUtc = now
        });

        // Shadow Front guarantees higher personal Silver rewards for all players regardless of CP
        long personalSilver = front == WarFrontKind.ShadowFront ? 2000L : 850L;
        player.Silver += personalSilver;
        _db.CurrencyLedger.Add(new CurrencyLedgerEntry
        {
            PlayerId = player.Id,
            CurrencyType = CurrencyType.Silver,
            Delta = personalSilver,
            BalanceAfter = player.Silver,
            Reason = $"war_front:{front}",
            IdempotencyKey = idempotencyKey,
            CreatedUtc = now
        });

        await _db.SaveChangesAsync(ct);
        if (tx != null) await tx.CommitAsync(ct);

        return new WarFrontContributeResponse
        {
            Front = front.ToString(),
            AwardedWarPoints = awarded,
            UnderdogMultiplierApplied = underdogMult,
            FortressBuffBonusAppliedPct = fortressBuffApplied,
            NewRegionalTrucePercent = season.RegionalTrucePercent,
            NewTruceStage = SeasonalWarCatalog.ResolveTruceStage(season.RegionalTrucePercent).ToString(),
            PersonalSilverReward = personalSilver
        };
    }

    // =========================================================================
    // 3. ASYMMETRIC 30-DAY LEADERSHIP (ORTHODOX 50/50 vs CULT 100% GAUNTLET)
    // =========================================================================

    public async Task SubmitLeadershipTrialScoreAsync(Guid playerId, SubmitLeadershipScoreRequest req, CancellationToken ct = default)
    {
        var season = await GetOrCreateActiveSeasonAsync(ct);
        var mem = await _db.PlayerOrgMemberships.AsNoTracking().FirstOrDefaultAsync(m => m.PlayerId == playerId, ct)
            ?? throw new DomainException(400, M4ErrorCodes.WrongFactionForOrg, "Player must belong to a faction.");

        var cand = await _db.LeadershipCandidacies.FirstOrDefaultAsync(
            c => c.SeasonNumber == season.SeasonNumber && c.PlayerId == playerId, ct);
        if (cand == null)
        {
            cand = new LeadershipCandidacy
            {
                SeasonNumber = season.SeasonNumber,
                PlayerId = playerId,
                Faction = mem.Faction,
                OrgId = mem.OrgId,
                AssemblyOrGauntletScore = Math.Max(0.0, req.TrialScore)
            };
            _db.LeadershipCandidacies.Add(cand);
        }
        else
        {
            cand.AssemblyOrGauntletScore = Math.Max(cand.AssemblyOrGauntletScore, req.TrialScore);
            cand.Faction = mem.Faction;
            cand.OrgId = mem.OrgId;
        }

        await _db.SaveChangesAsync(ct);
    }

    public async Task<CastCouncilVoteResponse> CastAllianceCouncilVoteAsync(Guid voterId, CastCouncilVoteRequest req, CancellationToken ct = default)
    {
        var season = await GetOrCreateActiveSeasonAsync(ct);
        var voterMem = await _db.PlayerOrgMemberships.AsNoTracking().FirstOrDefaultAsync(m => m.PlayerId == voterId, ct);
        if (voterMem == null || voterMem.Faction != FactionType.Orthodox)
            throw new DomainException(403, M6ErrorCodes.WrongFactionForCouncilVote, "Only Orthodox Alliance members may vote in the Alliance Council.");

        bool alreadyVoted = await _db.AllianceCouncilVotes.AnyAsync(
            v => v.SeasonNumber == season.SeasonNumber && v.VoterPlayerId == voterId, ct);
        if (alreadyVoted)
            throw new DomainException(409, M6ErrorCodes.AlreadyVotedThisSeason, "Already cast Alliance Council vote this season.");

        var cand = await _db.LeadershipCandidacies.FirstOrDefaultAsync(
            c => c.SeasonNumber == season.SeasonNumber && c.PlayerId == req.CandidatePlayerId && c.Faction == FactionType.Orthodox, ct)
            ?? throw new DomainException(404, "CANDIDATE_NOT_FOUND", "Orthodox candidate not found.");

        int weight = voterMem.IsLeadershipHolder ? SeasonalWarCatalog.ClanMasterVoteWeight : SeasonalWarCatalog.ActiveMemberVoteWeight;
        cand.CouncilVotesReceived += weight;

        _db.AllianceCouncilVotes.Add(new AllianceCouncilVote
        {
            SeasonNumber = season.SeasonNumber,
            VoterPlayerId = voterId,
            CandidatePlayerId = req.CandidatePlayerId,
            VoteWeight = weight,
            VotedUtc = UtcNow
        });

        await _db.SaveChangesAsync(ct);
        return new CastCouncilVoteResponse
        {
            CandidatePlayerId = cand.PlayerId,
            VoteWeightApplied = weight,
            CandidateTotalVotes = cand.CouncilVotesReceived
        };
    }

    public async Task<CrownSeasonLeadersResponse> CrownSeasonLeadersAsync(CancellationToken ct = default)
    {
        var season = await GetOrCreateActiveSeasonAsync(ct);
        DateTime now = UtcNow;
        DateTime termExpires = now.AddDays(SeasonalWarCatalog.LeadershipTermDays);

        var candidates = await _db.LeadershipCandidacies
            .Where(c => c.SeasonNumber == season.SeasonNumber)
            .ToListAsync(ct);

        var crownedDtos = new List<CrownedLeaderDto>();
        var crownedPlayerIds = new HashSet<Guid>();
        int envelopesSpawned = 0;

        // 1. Orthodox Alliance: 7 Clan Masters (top per clan) + Supreme Alliance Leader (50% Martial Assembly + 50% Council Vote)
        var orthCands = candidates.Where(c => c.Faction == FactionType.Orthodox).ToList();
        if (orthCands.Count > 0)
        {
            double maxAssembly = orthCands.Max(c => c.AssemblyOrGauntletScore);
            long maxVotes = orthCands.Max(c => c.CouncilVotesReceived);

            var supremeLeader = orthCands
                .OrderByDescending(c => SeasonalWarCatalog.CalculateAllianceLeaderCompositeScore(c.AssemblyOrGauntletScore, maxAssembly, c.CouncilVotesReceived, maxVotes))
                .First();

            supremeLeader.CrownedTitle = LeadershipTitle.SupremeAllianceLeader;
            supremeLeader.TermExpiresUtc = termExpires;
            crownedPlayerIds.Add(supremeLeader.PlayerId);

            foreach (var clanGroup in orthCands.Where(c => !string.IsNullOrEmpty(c.OrgId) && c.PlayerId != supremeLeader.PlayerId).GroupBy(c => c.OrgId!))
            {
                var master = clanGroup.OrderByDescending(c => c.AssemblyOrGauntletScore).First();
                master.CrownedTitle = LeadershipTitle.ClanMaster;
                master.TermExpiresUtc = termExpires;
                crownedPlayerIds.Add(master.PlayerId);
            }

            // Spawn Coronation Red Envelope shower for the whole Orthodox Alliance!
            var leaderName = (await _db.Players.AsNoTracking().FirstOrDefaultAsync(p => p.Id == supremeLeader.PlayerId, ct))?.DisplayName ?? "Supreme Alliance Leader";
            _db.FactionRedEnvelopes.Add(new FactionRedEnvelope
            {
                Faction = FactionType.Orthodox,
                SenderPlayerId = supremeLeader.PlayerId,
                SenderDisplayName = leaderName,
                Label = $"Coronation Red Envelope — {leaderName}",
                RemainingJadePool = 6000,
                RemainingSlots = 60,
                CreatedUtc = now,
                ExpiresUtc = now.AddDays(3)
            });
            envelopesSpawned++;
        }

        // 2. Heavenly Demon Cult: 4 Demon Lords (top per hall) + Heavenly Demon (100% Blood Succession Gauntlet)
        var cultCands = candidates.Where(c => c.Faction == FactionType.Cult).ToList();
        if (cultCands.Count > 0)
        {
            var heavenlyDemon = cultCands.OrderByDescending(c => c.AssemblyOrGauntletScore).First();
            heavenlyDemon.CrownedTitle = LeadershipTitle.HeavenlyDemon;
            heavenlyDemon.TermExpiresUtc = termExpires;
            crownedPlayerIds.Add(heavenlyDemon.PlayerId);

            foreach (var hallGroup in cultCands.Where(c => !string.IsNullOrEmpty(c.OrgId) && c.PlayerId != heavenlyDemon.PlayerId).GroupBy(c => c.OrgId!))
            {
                var lord = hallGroup.OrderByDescending(c => c.AssemblyOrGauntletScore).First();
                lord.CrownedTitle = LeadershipTitle.DemonLord;
                lord.TermExpiresUtc = termExpires;
                crownedPlayerIds.Add(lord.PlayerId);
            }

            var demonName = (await _db.Players.AsNoTracking().FirstOrDefaultAsync(p => p.Id == heavenlyDemon.PlayerId, ct))?.DisplayName ?? "Heavenly Demon";
            _db.FactionRedEnvelopes.Add(new FactionRedEnvelope
            {
                Faction = FactionType.Cult,
                SenderPlayerId = heavenlyDemon.PlayerId,
                SenderDisplayName = demonName,
                Label = $"Coronation Red Envelope — {demonName}",
                RemainingJadePool = 6000,
                RemainingSlots = 60,
                CreatedUtc = now,
                ExpiresUtc = now.AddDays(3)
            });
            envelopesSpawned++;
        }

        // Update IsLeadershipHolder flags on PlayerOrgMemberships (enforces M4 abdication-before-betrayal rule!)
        var memberships = await _db.PlayerOrgMemberships.Where(m => crownedPlayerIds.Contains(m.PlayerId)).ToListAsync(ct);
        foreach (var m in memberships) m.IsLeadershipHolder = true;

        var playerNames = await _db.Players.AsNoTracking()
            .Where(p => crownedPlayerIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.DisplayName, ct);

        foreach (var c in candidates.Where(c => c.CrownedTitle != LeadershipTitle.None))
        {
            crownedDtos.Add(new CrownedLeaderDto
            {
                PlayerId = c.PlayerId,
                DisplayName = playerNames.TryGetValue(c.PlayerId, out var dn) ? dn : "Murim Sovereign",
                Faction = c.Faction.ToString(),
                OrgId = c.OrgId,
                Title = c.CrownedTitle.ToString(),
                TermExpiresUtc = c.TermExpiresUtc ?? termExpires
            });
        }

        await _db.SaveChangesAsync(ct);
        return new CrownSeasonLeadersResponse
        {
            SeasonNumber = season.SeasonNumber,
            CrownedLeaders = crownedDtos,
            CoronationRedEnvelopesSpawned = envelopesSpawned
        };
    }

    public async Task<StrategicDecreeDto> IssueStrategicDecreeAsync(Guid leaderId, IssueDecreeRequest req, CancellationToken ct = default)
    {
        if (!Enum.TryParse<StrategicDecreeKind>(req.DecreeKind, true, out var kind))
            throw new DomainException(400, "INVALID_DECREE", "DecreeKind must be QiSurge or WarRally.");

        var mem = await _db.PlayerOrgMemberships.AsNoTracking().FirstOrDefaultAsync(m => m.PlayerId == leaderId, ct);
        if (mem == null || !mem.IsLeadershipHolder || mem.Faction == FactionType.Unaffiliated)
            throw new DomainException(403, M6ErrorCodes.NotSittingLeader, "Only sitting faction leaders may issue Strategic Decrees.");

        DateTime now = UtcNow;
        DateTime dayStart = now.Date;
        int issuedToday = await _db.StrategicDecrees.CountAsync(
            d => d.Faction == mem.Faction && d.IssuedUtc >= dayStart, ct);
        if (issuedToday >= SeasonalWarCatalog.MaxDailyStrategicDecrees)
            throw new DomainException(400, M6ErrorCodes.DailyDecreeLimitReached, $"Faction daily Strategic Decree limit ({SeasonalWarCatalog.MaxDailyStrategicDecrees}/day) reached.");

        double bonus = kind == StrategicDecreeKind.QiSurge ? 15.0 : 10.0;
        var decree = new StrategicDecree
        {
            Faction = mem.Faction,
            IssuedByPlayerId = leaderId,
            DecreeKind = kind,
            BonusPercent = bonus,
            IssuedUtc = now,
            ExpiresUtc = now.AddHours(4)
        };
        _db.StrategicDecrees.Add(decree);
        await _db.SaveChangesAsync(ct);

        return new StrategicDecreeDto
        {
            DecreeId = decree.Id,
            Faction = decree.Faction.ToString(),
            DecreeKind = decree.DecreeKind.ToString(),
            BonusPercent = decree.BonusPercent,
            IssuedUtc = decree.IssuedUtc,
            ExpiresUtc = decree.ExpiresUtc
        };
    }

    public async Task<bool> AbdicateLeadershipAsync(Guid leaderId, CancellationToken ct = default)
    {
        var mem = await _db.PlayerOrgMemberships.FirstOrDefaultAsync(m => m.PlayerId == leaderId, ct);
        if (mem == null || !mem.IsLeadershipHolder)
            throw new DomainException(400, M6ErrorCodes.NotSittingLeader, "Caller does not hold an active leadership title.");

        mem.IsLeadershipHolder = false;
        await _db.SaveChangesAsync(ct);
        return true;
    }

    // =========================================================================
    // 4. FACTION RED ENVELOPES
    // =========================================================================

    public async Task<List<FactionRedEnvelopeViewDto>> GetActiveRedEnvelopesAsync(Guid playerId, CancellationToken ct = default)
    {
        var mem = await _db.PlayerOrgMemberships.AsNoTracking().FirstOrDefaultAsync(m => m.PlayerId == playerId, ct);
        DateTime now = UtcNow;
        var query = _db.FactionRedEnvelopes.AsNoTracking()
            .Where(e => e.RemainingSlots > 0 && e.RemainingJadePool > 0 && e.ExpiresUtc > now);

        if (mem != null && mem.Faction != FactionType.Unaffiliated)
            query = query.Where(e => e.Faction == mem.Faction);

        return await query.OrderByDescending(e => e.CreatedUtc).Take(30)
            .Select(e => new FactionRedEnvelopeViewDto
            {
                EnvelopeId = e.Id,
                Faction = e.Faction.ToString(),
                SenderDisplayName = e.SenderDisplayName,
                Label = e.Label,
                RemainingJadePool = e.RemainingJadePool,
                RemainingSlots = e.RemainingSlots,
                ExpiresUtc = e.ExpiresUtc
            }).ToListAsync(ct);
    }

    public async Task<ClaimRedEnvelopeResponse> ClaimRedEnvelopeAsync(Guid playerId, Guid envelopeId, string idempotencyKey, CancellationToken ct = default)
    {
        await using var tx = await BeginOptionalTransactionAsync(ct);
        var player = await _db.LockPlayerForUpdateAsync(playerId, ct)
            ?? throw new DomainException(404, "PLAYER_NOT_FOUND", "Player not found.");
        var mem = await _db.PlayerOrgMemberships.AsNoTracking().FirstOrDefaultAsync(m => m.PlayerId == player.Id, ct);

        var env = await _db.FactionRedEnvelopes.FirstOrDefaultAsync(e => e.Id == envelopeId, ct)
            ?? throw new DomainException(404, M6ErrorCodes.EnvelopeNotFound, "Red Envelope not found.");

        DateTime now = UtcNow;
        if (mem == null || mem.Faction != env.Faction)
            throw new DomainException(403, M6ErrorCodes.EnvelopeWrongFaction, "Red Envelope belongs to a different faction.");
        if (env.RemainingSlots <= 0 || env.RemainingJadePool <= 0 || now > env.ExpiresUtc)
            throw new DomainException(400, M6ErrorCodes.EnvelopeEmpty, "Red Envelope has already been emptied or expired.");

        bool alreadyClaimed = await _db.RedEnvelopeClaims.AnyAsync(c => c.EnvelopeId == env.Id && c.ClaimerPlayerId == player.Id, ct);
        if (alreadyClaimed)
            throw new DomainException(409, M6ErrorCodes.EnvelopeAlreadyClaimed, "Already claimed this Faction Red Envelope.");

        long share = Math.Max(1L, env.RemainingJadePool / env.RemainingSlots);
        env.RemainingJadePool = Math.Max(0L, env.RemainingJadePool - share);
        env.RemainingSlots -= 1;

        player.Jade += share;
        _db.RedEnvelopeClaims.Add(new RedEnvelopeClaim
        {
            EnvelopeId = env.Id,
            ClaimerPlayerId = player.Id,
            JadeClaimed = share,
            ClaimedUtc = now
        });
        _db.CurrencyLedger.Add(new CurrencyLedgerEntry
        {
            PlayerId = player.Id,
            CurrencyType = CurrencyType.Jade,
            Delta = share,
            BalanceAfter = player.Jade,
            Reason = $"faction_red_envelope:{env.Id}",
            IdempotencyKey = idempotencyKey,
            CreatedUtc = now
        });

        await _db.SaveChangesAsync(ct);
        if (tx != null) await tx.CommitAsync(ct);

        return new ClaimRedEnvelopeResponse
        {
            EnvelopeId = env.Id,
            JadeClaimed = share,
            RemainingSlots = env.RemainingSlots,
            PlayerTotalJade = player.Jade
        };
    }

    // --- HELPERS ---

    private async Task<SeasonState> GetOrCreateActiveSeasonAsync(CancellationToken ct)
    {
        var season = await _db.Seasons.OrderByDescending(s => s.SeasonNumber).FirstOrDefaultAsync(ct);
        if (season != null) return season;

        DateTime now = UtcNow;
        season = new SeasonState
        {
            SeasonNumber = 1,
            CurrentWeek = _seasonWeekProvider.CurrentSeasonWeek,
            RegionalTrucePercent = 10.0,
            StartedUtc = now,
            UpdatedUtc = now
        };
        _db.Seasons.Add(season);
        await _db.SaveChangesAsync(ct);
        return season;
    }

    private async Task<(int orthPop, int cultPop)> GetFactionPopulationsAsync(CancellationToken ct)
    {
        int orth = await _db.PlayerOrgMemberships.CountAsync(m => m.Faction == FactionType.Orthodox, ct);
        int cult = await _db.PlayerOrgMemberships.CountAsync(m => m.Faction == FactionType.Cult, ct);
        return (Math.Max(1, orth), Math.Max(1, cult));
    }

    private static SeasonStateDto ToSeasonDto(SeasonState s, int orthPop, int cultPop) => new SeasonStateDto
    {
        SeasonNumber = s.SeasonNumber,
        CurrentWeek = s.CurrentWeek,
        PhaseName = SeasonalWarCatalog.GetPhaseForWeek(s.CurrentWeek).ToString(),
        BetrayalOpen = SeasonalWarCatalog.IsBetrayalOpen(s.CurrentWeek),
        RegionalTrucePercent = s.RegionalTrucePercent,
        TruceStage = SeasonalWarCatalog.ResolveTruceStage(s.RegionalTrucePercent).ToString(),
        OrthodoxWarScore = s.OrthodoxWarScore,
        CultWarScore = s.CultWarScore,
        OrthodoxSupplyFortressBuffPct = s.OrthodoxSupplyBuffPct,
        CultSupplyFortressBuffPct = s.CultSupplyBuffPct,
        OrthodoxUnderdogMultiplier = SeasonalWarCatalog.CalculateUnderdogMultiplier(orthPop, cultPop),
        CultUnderdogMultiplier = SeasonalWarCatalog.CalculateUnderdogMultiplier(cultPop, orthPop)
    };

    private async Task<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction?> BeginOptionalTransactionAsync(CancellationToken ct)
    {
        if (_db.Database.IsRelational())
            return await _db.Database.BeginTransactionAsync(ct);
        return null;
    }
}
