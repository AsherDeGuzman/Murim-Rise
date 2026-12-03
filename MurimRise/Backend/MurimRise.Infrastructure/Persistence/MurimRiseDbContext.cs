using Microsoft.EntityFrameworkCore;
using MurimRise.Domain.Entities;

namespace MurimRise.Infrastructure.Persistence;

/// <summary>
/// Authoritative PostgreSQL 16 EF Core DbContext implementing all 9 M3 schema tables
/// with non-negative currency check constraints, xmin row versioning, composite keys,
/// and SELECT ... FOR UPDATE row-level locking support.
/// </summary>
public sealed class MurimRiseDbContext : DbContext
{
    public MurimRiseDbContext(DbContextOptions<MurimRiseDbContext> options) : base(options) { }

    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Player> Players => Set<Player>();
    public DbSet<CurrencyLedgerEntry> CurrencyLedger => Set<CurrencyLedgerEntry>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();
    public DbSet<IapReceipt> IapReceipts => Set<IapReceipt>();
    public DbSet<PlayerFirstPurchaseFlag> PlayerFirstPurchaseFlags => Set<PlayerFirstPurchaseFlag>();
    public DbSet<GachaPityState> GachaPityStates => Set<GachaPityState>();
    public DbSet<PlayerInventoryItem> PlayerInventoryItems => Set<PlayerInventoryItem>();
    public DbSet<TrialSession> TrialSessions => Set<TrialSession>();

    // M4 All 11 Organizations & Betrayal Tables
    public DbSet<PlayerOrgMembership> PlayerOrgMemberships => Set<PlayerOrgMembership>();
    public DbSet<OrgEntryTrial> OrgEntryTrials => Set<OrgEntryTrial>();
    public DbSet<OathbreakerBounty> OathbreakerBounties => Set<OathbreakerBounty>();
    public DbSet<BetrayalEscapeSession> BetrayalEscapeSessions => Set<BetrayalEscapeSession>();

    // M5 Economy, Crafting, Martial Exchange, Co-op Bosses & Investigation Board
    public DbSet<CraftingJob> CraftingJobs => Set<CraftingJob>();
    public DbSet<MarketListing> MarketListings => Set<MarketListing>();
    public DbSet<MarketPriceAverage> MarketPriceAverages => Set<MarketPriceAverage>();
    public DbSet<PlayerInvestigationClue> PlayerInvestigationClues => Set<PlayerInvestigationClue>();
    public DbSet<CoopBossRaid> CoopBossRaids => Set<CoopBossRaid>();
    public DbSet<CoopBossContribution> CoopBossContributions => Set<CoopBossContribution>();

    // M6 Seasonal Faction Wars, 30-Day Asymmetric Leadership & Faction Red Envelopes
    public DbSet<SeasonState> Seasons => Set<SeasonState>();
    public DbSet<WarFrontContribution> WarFrontContributions => Set<WarFrontContribution>();
    public DbSet<LeadershipCandidacy> LeadershipCandidacies => Set<LeadershipCandidacy>();
    public DbSet<AllianceCouncilVote> AllianceCouncilVotes => Set<AllianceCouncilVote>();
    public DbSet<StrategicDecree> StrategicDecrees => Set<StrategicDecree>();
    public DbSet<FactionRedEnvelope> FactionRedEnvelopes => Set<FactionRedEnvelope>();
    public DbSet<RedEnvelopeClaim> RedEnvelopeClaims => Set<RedEnvelopeClaim>();

    // M7 Post-Launch LiveOps, DTC Webshop, Expanded Mastery Trees & Multi-Phase World Bosses
    public DbSet<WebshopOrder> WebshopOrders => Set<WebshopOrder>();
    public DbSet<LiveOpsEvent> LiveOpsEvents => Set<LiveOpsEvent>();
    public DbSet<PlayerEventProgress> PlayerEventProgress => Set<PlayerEventProgress>();
    public DbSet<PlayerMasteryNode> PlayerMasteryNodes => Set<PlayerMasteryNode>();
    public DbSet<WorldBossEncounter> WorldBossEncounters => Set<WorldBossEncounter>();
    public DbSet<WorldBossRanking> WorldBossRankings => Set<WorldBossRanking>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Account>(e =>
        {
            e.ToTable("accounts");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.DeviceId).HasColumnName("device_id").IsRequired();
            e.HasIndex(x => x.DeviceId).IsUnique();
            e.Property(x => x.Email).HasColumnName("email");
            e.HasIndex(x => x.Email).IsUnique();
            e.Property(x => x.PasswordHash).HasColumnName("password_hash");
            e.Property(x => x.CreatedUtc).HasColumnName("created_utc");
        });

        modelBuilder.Entity<Player>(e =>
        {
            e.ToTable("players", t =>
            {
                t.HasCheckConstraint("ck_players_silver_non_negative", "silver >= 0");
                t.HasCheckConstraint("ck_players_jade_non_negative", "jade >= 0");
                t.HasCheckConstraint("ck_players_realm_range", "realm_index >= 1 AND realm_index <= 9");
                t.HasCheckConstraint("ck_players_substage_range", "sub_stage >= 1 AND sub_stage <= 4");
            });
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.AccountId).HasColumnName("account_id");
            e.HasOne(x => x.Account).WithOne(a => a.Player).HasForeignKey<Player>(x => x.AccountId);
            e.Property(x => x.DisplayName).HasColumnName("display_name").IsRequired();
            e.Property(x => x.RealmIndex).HasColumnName("realm_index");
            e.Property(x => x.SubStage).HasColumnName("sub_stage");
            e.Property(x => x.CurrentQi).HasColumnName("current_qi");
            e.Property(x => x.Silver).HasColumnName("silver");
            e.Property(x => x.Jade).HasColumnName("jade");
            e.Property(x => x.VipLevel).HasColumnName("vip_level");
            e.Property(x => x.VipXp).HasColumnName("vip_xp");
            e.Property(x => x.HasSupremeCard).HasColumnName("has_supreme_card");
            e.Property(x => x.LastSavedUtc).HasColumnName("last_saved_utc");
            e.Property(x => x.LastDailyVipClaimUtc).HasColumnName("last_daily_vip_claim_utc");
            e.Property(x => x.MeridianRecoveryUntilUtc).HasColumnName("meridian_recovery_until_utc");
            e.Property(x => x.RowVersion).HasColumnName("xmin").HasColumnType("xid").ValueGeneratedOnAddOrUpdate().IsConcurrencyToken();
        });

        modelBuilder.Entity<CurrencyLedgerEntry>(e =>
        {
            e.ToTable("currency_ledger");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.PlayerId).HasColumnName("player_id");
            e.Property(x => x.CurrencyType).HasColumnName("currency_type").HasConversion<string>();
            e.Property(x => x.Delta).HasColumnName("delta");
            e.Property(x => x.BalanceAfter).HasColumnName("balance_after");
            e.Property(x => x.Reason).HasColumnName("reason").IsRequired();
            e.Property(x => x.IdempotencyKey).HasColumnName("idempotency_key").IsRequired();
            e.Property(x => x.CreatedUtc).HasColumnName("created_utc");
            e.HasIndex(x => new { x.PlayerId, x.CreatedUtc });
        });

        modelBuilder.Entity<IdempotencyRecord>(e =>
        {
            e.ToTable("idempotency_records");
            e.HasKey(x => x.Key);
            e.Property(x => x.Key).HasColumnName("key");
            e.Property(x => x.PlayerId).HasColumnName("player_id");
            e.Property(x => x.Endpoint).HasColumnName("endpoint").IsRequired();
            e.Property(x => x.StatusCode).HasColumnName("status_code");
            e.Property(x => x.ResponseBody).HasColumnName("response_body").HasColumnType("jsonb");
            e.Property(x => x.CreatedUtc).HasColumnName("created_utc");
        });

        modelBuilder.Entity<IapReceipt>(e =>
        {
            e.ToTable("iap_receipts");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.PlayerId).HasColumnName("player_id");
            e.Property(x => x.StorePlatform).HasColumnName("store_platform").HasConversion<string>();
            e.Property(x => x.ReceiptToken).HasColumnName("receipt_token").IsRequired();
            e.HasIndex(x => x.ReceiptToken).IsUnique();
            e.Property(x => x.ProductId).HasColumnName("product_id").IsRequired();
            e.Property(x => x.UsdCents).HasColumnName("usd_cents");
            e.Property(x => x.JadeGranted).HasColumnName("jade_granted");
            e.Property(x => x.VipXpGranted).HasColumnName("vip_xp_granted");
            e.Property(x => x.VerifiedUtc).HasColumnName("verified_utc");
        });

        modelBuilder.Entity<PlayerFirstPurchaseFlag>(e =>
        {
            e.ToTable("player_first_purchase_flags");
            e.HasKey(x => new { x.PlayerId, x.ProductId });
            e.Property(x => x.PlayerId).HasColumnName("player_id");
            e.Property(x => x.ProductId).HasColumnName("product_id");
            e.Property(x => x.ClaimedUtc).HasColumnName("claimed_utc");
        });

        modelBuilder.Entity<GachaPityState>(e =>
        {
            e.ToTable("gacha_pity_states");
            e.HasKey(x => new { x.PlayerId, x.BannerId });
            e.Property(x => x.PlayerId).HasColumnName("player_id");
            e.Property(x => x.BannerId).HasColumnName("banner_id");
            e.Property(x => x.PullsSinceEpic).HasColumnName("pulls_since_epic");
            e.Property(x => x.PullsSinceLegendary).HasColumnName("pulls_since_legendary");
            e.Property(x => x.PullsSinceMythic).HasColumnName("pulls_since_mythic");
            e.Property(x => x.GuaranteedFeaturedNext).HasColumnName("guaranteed_featured_next");
        });

        modelBuilder.Entity<PlayerInventoryItem>(e =>
        {
            e.ToTable("player_inventory_items");
            e.HasKey(x => new { x.PlayerId, x.ItemId });
            e.Property(x => x.PlayerId).HasColumnName("player_id");
            e.Property(x => x.ItemId).HasColumnName("item_id");
            e.Property(x => x.ItemType).HasColumnName("item_type").HasConversion<string>();
            e.Property(x => x.Quantity).HasColumnName("quantity");
            e.Property(x => x.StarLevel).HasColumnName("star_level");
            e.Property(x => x.IsBound).HasColumnName("is_bound");
        });

        modelBuilder.Entity<TrialSession>(e =>
        {
            e.ToTable("trial_sessions");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.PlayerId).HasColumnName("player_id");
            e.Property(x => x.TargetRealm).HasColumnName("target_realm");
            e.Property(x => x.SnapshotAtk).HasColumnName("snapshot_atk");
            e.Property(x => x.SnapshotHp).HasColumnName("snapshot_hp");
            e.Property(x => x.SnapshotDef).HasColumnName("snapshot_def");
            e.Property(x => x.SnapshotCp).HasColumnName("snapshot_cp");
            e.Property(x => x.StartedUtc).HasColumnName("started_utc");
            e.Property(x => x.ExpiresUtc).HasColumnName("expires_utc");
            e.Property(x => x.Status).HasColumnName("status").HasConversion<string>();
        });

        modelBuilder.Entity<PlayerOrgMembership>(e =>
        {
            e.ToTable("player_org_memberships");
            e.HasKey(x => x.PlayerId);
            e.Property(x => x.PlayerId).HasColumnName("player_id");
            e.Property(x => x.Faction).HasColumnName("faction").HasConversion<string>();
            e.Property(x => x.OrgId).HasColumnName("org_id");
            e.Property(x => x.OrgRank).HasColumnName("org_rank");
            e.Property(x => x.ContributionTokens).HasColumnName("contribution_tokens");
            e.Property(x => x.JoinedUtc).HasColumnName("joined_utc");
            e.Property(x => x.TransferCooldownUntilUtc).HasColumnName("transfer_cooldown_until_utc");
            e.Property(x => x.BetrayalCooldownUntilUtc).HasColumnName("betrayal_cooldown_until_utc");
            e.Property(x => x.IsLeadershipHolder).HasColumnName("is_leadership_holder");
            e.Property(x => x.ApostateUntilUtc).HasColumnName("apostate_until_utc");
        });

        modelBuilder.Entity<OrgEntryTrial>(e =>
        {
            e.ToTable("org_entry_trials");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.PlayerId).HasColumnName("player_id");
            e.Property(x => x.TargetOrgId).HasColumnName("target_org_id").IsRequired();
            e.Property(x => x.Status).HasColumnName("status").HasConversion<string>();
            e.Property(x => x.StartedUtc).HasColumnName("started_utc");
            e.Property(x => x.CompletedUtc).HasColumnName("completed_utc");
        });

        modelBuilder.Entity<OathbreakerBounty>(e =>
        {
            e.ToTable("oathbreaker_bounties");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.TargetPlayerId).HasColumnName("target_player_id");
            e.Property(x => x.FormerFaction).HasColumnName("former_faction").HasConversion<string>();
            e.Property(x => x.ExpiresUtc).HasColumnName("expires_utc");
            e.Property(x => x.TimesHunted).HasColumnName("times_hunted");
            e.Property(x => x.IsActive).HasColumnName("is_active");
        });

        modelBuilder.Entity<BetrayalEscapeSession>(e =>
        {
            e.ToTable("betrayal_escape_sessions");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.PlayerId).HasColumnName("player_id");
            e.Property(x => x.FromFaction).HasColumnName("from_faction").HasConversion<string>();
            e.Property(x => x.ToFaction).HasColumnName("to_faction").HasConversion<string>();
            e.Property(x => x.StartedUtc).HasColumnName("started_utc");
            e.Property(x => x.ExpiresUtc).HasColumnName("expires_utc");
            e.Property(x => x.Status).HasColumnName("status").HasConversion<string>();
        });

        modelBuilder.Entity<CraftingJob>(e =>
        {
            e.ToTable("crafting_jobs");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.PlayerId).HasColumnName("player_id");
            e.Property(x => x.Station).HasColumnName("station").HasConversion<string>();
            e.Property(x => x.RecipeId).HasColumnName("recipe_id").IsRequired();
            e.Property(x => x.OutputItemId).HasColumnName("output_item_id").IsRequired();
            e.Property(x => x.OutputQuantity).HasColumnName("output_quantity");
            e.Property(x => x.OrgSynergyBonusPercent).HasColumnName("org_synergy_bonus_percent");
            e.Property(x => x.StartedUtc).HasColumnName("started_utc");
            e.Property(x => x.CompletesUtc).HasColumnName("completes_utc");
            e.Property(x => x.IsClaimed).HasColumnName("is_claimed");
        });

        modelBuilder.Entity<MarketListing>(e =>
        {
            e.ToTable("market_listings");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.SellerPlayerId).HasColumnName("seller_player_id");
            e.Property(x => x.ItemId).HasColumnName("item_id").IsRequired();
            e.Property(x => x.Currency).HasColumnName("currency").HasConversion<string>();
            e.Property(x => x.Quantity).HasColumnName("quantity");
            e.Property(x => x.UnitPrice).HasColumnName("unit_price");
            e.Property(x => x.Status).HasColumnName("status").HasConversion<string>();
            e.Property(x => x.CreatedUtc).HasColumnName("created_utc");
            e.Property(x => x.SoldUtc).HasColumnName("sold_utc");
        });

        modelBuilder.Entity<MarketPriceAverage>(e =>
        {
            e.ToTable("market_price_averages");
            e.HasKey(x => x.ItemId);
            e.Property(x => x.ItemId).HasColumnName("item_id");
            e.Property(x => x.Currency).HasColumnName("currency").HasConversion<string>();
            e.Property(x => x.Rolling7DayAvgPrice).HasColumnName("rolling_7day_avg_price");
            e.Property(x => x.TradeSampleCount).HasColumnName("trade_sample_count");
            e.Property(x => x.UpdatedUtc).HasColumnName("updated_utc");
        });

        modelBuilder.Entity<PlayerInvestigationClue>(e =>
        {
            e.ToTable("player_investigation_clues");
            e.HasKey(x => new { x.PlayerId, x.ClueId });
            e.Property(x => x.PlayerId).HasColumnName("player_id");
            e.Property(x => x.ClueId).HasColumnName("clue_id");
            e.Property(x => x.OrthodoxHalfUnlocked).HasColumnName("orthodox_half_unlocked");
            e.Property(x => x.CultHalfUnlocked).HasColumnName("cult_half_unlocked");
            e.Property(x => x.UpdatedUtc).HasColumnName("updated_utc");
        });

        modelBuilder.Entity<CoopBossRaid>(e =>
        {
            e.ToTable("coop_boss_raids");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.BossId).HasColumnName("boss_id");
            e.Property(x => x.BossName).HasColumnName("boss_name");
            e.Property(x => x.MaxHp).HasColumnName("max_hp");
            e.Property(x => x.RemainingHp).HasColumnName("remaining_hp");
            e.Property(x => x.Status).HasColumnName("status").HasConversion<string>();
            e.Property(x => x.StartedUtc).HasColumnName("started_utc");
            e.Property(x => x.ExpiresUtc).HasColumnName("expires_utc");
        });

        modelBuilder.Entity<CoopBossContribution>(e =>
        {
            e.ToTable("coop_boss_contributions");
            e.HasKey(x => new { x.RaidId, x.PlayerId });
            e.Property(x => x.RaidId).HasColumnName("raid_id");
            e.Property(x => x.PlayerId).HasColumnName("player_id");
            e.Property(x => x.TotalDamage).HasColumnName("total_damage");
            e.Property(x => x.RewardClaimed).HasColumnName("reward_claimed");
            e.Property(x => x.UpdatedUtc).HasColumnName("updated_utc");
        });

        modelBuilder.Entity<SeasonState>(e =>
        {
            e.ToTable("seasons");
            e.HasKey(x => x.SeasonNumber);
            e.Property(x => x.SeasonNumber).HasColumnName("season_number");
            e.Property(x => x.CurrentWeek).HasColumnName("current_week");
            e.Property(x => x.RegionalTrucePercent).HasColumnName("regional_truce_percent");
            e.Property(x => x.OrthodoxWarScore).HasColumnName("orthodox_war_score");
            e.Property(x => x.CultWarScore).HasColumnName("cult_war_score");
            e.Property(x => x.OrthodoxSupplyBuffPct).HasColumnName("orthodox_supply_buff_pct");
            e.Property(x => x.CultSupplyBuffPct).HasColumnName("cult_supply_buff_pct");
            e.Property(x => x.StartedUtc).HasColumnName("started_utc");
            e.Property(x => x.UpdatedUtc).HasColumnName("updated_utc");
        });

        modelBuilder.Entity<WarFrontContribution>(e =>
        {
            e.ToTable("war_front_contributions");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.SeasonNumber).HasColumnName("season_number");
            e.Property(x => x.PlayerId).HasColumnName("player_id");
            e.Property(x => x.Faction).HasColumnName("faction").HasConversion<string>();
            e.Property(x => x.OrgId).HasColumnName("org_id");
            e.Property(x => x.Front).HasColumnName("front").HasConversion<string>();
            e.Property(x => x.PointsAwarded).HasColumnName("points_awarded");
            e.Property(x => x.CreatedUtc).HasColumnName("created_utc");
        });

        modelBuilder.Entity<LeadershipCandidacy>(e =>
        {
            e.ToTable("leadership_candidacies");
            e.HasKey(x => new { x.SeasonNumber, x.PlayerId });
            e.Property(x => x.SeasonNumber).HasColumnName("season_number");
            e.Property(x => x.PlayerId).HasColumnName("player_id");
            e.Property(x => x.Faction).HasColumnName("faction").HasConversion<string>();
            e.Property(x => x.OrgId).HasColumnName("org_id");
            e.Property(x => x.AssemblyOrGauntletScore).HasColumnName("assembly_or_gauntlet_score");
            e.Property(x => x.CouncilVotesReceived).HasColumnName("council_votes_received");
            e.Property(x => x.CrownedTitle).HasColumnName("crowned_title").HasConversion<string>();
            e.Property(x => x.TermExpiresUtc).HasColumnName("term_expires_utc");
        });

        modelBuilder.Entity<AllianceCouncilVote>(e =>
        {
            e.ToTable("alliance_council_votes");
            e.HasKey(x => new { x.SeasonNumber, x.VoterPlayerId });
            e.Property(x => x.SeasonNumber).HasColumnName("season_number");
            e.Property(x => x.VoterPlayerId).HasColumnName("voter_player_id");
            e.Property(x => x.CandidatePlayerId).HasColumnName("candidate_player_id");
            e.Property(x => x.VoteWeight).HasColumnName("vote_weight");
            e.Property(x => x.VotedUtc).HasColumnName("voted_utc");
        });

        modelBuilder.Entity<StrategicDecree>(e =>
        {
            e.ToTable("strategic_decrees");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Faction).HasColumnName("faction").HasConversion<string>();
            e.Property(x => x.IssuedByPlayerId).HasColumnName("issued_by_player_id");
            e.Property(x => x.DecreeKind).HasColumnName("decree_kind").HasConversion<string>();
            e.Property(x => x.BonusPercent).HasColumnName("bonus_percent");
            e.Property(x => x.IssuedUtc).HasColumnName("issued_utc");
            e.Property(x => x.ExpiresUtc).HasColumnName("expires_utc");
        });

        modelBuilder.Entity<FactionRedEnvelope>(e =>
        {
            e.ToTable("faction_red_envelopes");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Faction).HasColumnName("faction").HasConversion<string>();
            e.Property(x => x.SenderPlayerId).HasColumnName("sender_player_id");
            e.Property(x => x.SenderDisplayName).HasColumnName("sender_display_name");
            e.Property(x => x.Label).HasColumnName("label");
            e.Property(x => x.RemainingJadePool).HasColumnName("remaining_jade_pool");
            e.Property(x => x.RemainingSlots).HasColumnName("remaining_slots");
            e.Property(x => x.CreatedUtc).HasColumnName("created_utc");
            e.Property(x => x.ExpiresUtc).HasColumnName("expires_utc");
        });

        modelBuilder.Entity<RedEnvelopeClaim>(e =>
        {
            e.ToTable("red_envelope_claims");
            e.HasKey(x => new { x.EnvelopeId, x.ClaimerPlayerId });
            e.Property(x => x.EnvelopeId).HasColumnName("envelope_id");
            e.Property(x => x.ClaimerPlayerId).HasColumnName("claimer_player_id");
            e.Property(x => x.JadeClaimed).HasColumnName("jade_claimed");
            e.Property(x => x.ClaimedUtc).HasColumnName("claimed_utc");
        });

        modelBuilder.Entity<WebshopOrder>(e =>
        {
            e.ToTable("webshop_orders");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.PlayerId).HasColumnName("player_id");
            e.Property(x => x.Provider).HasColumnName("provider").IsRequired();
            e.Property(x => x.ProviderEventId).HasColumnName("provider_event_id").IsRequired();
            e.HasIndex(x => x.ProviderEventId).IsUnique();
            e.Property(x => x.SkuId).HasColumnName("sku_id").IsRequired();
            e.Property(x => x.UsdCents).HasColumnName("usd_cents");
            e.Property(x => x.BaseJade).HasColumnName("base_jade");
            e.Property(x => x.BonusJade).HasColumnName("bonus_jade");
            e.Property(x => x.VipXpGranted).HasColumnName("vip_xp_granted");
            e.Property(x => x.FulfilledUtc).HasColumnName("fulfilled_utc");
        });

        modelBuilder.Entity<LiveOpsEvent>(e =>
        {
            e.ToTable("liveops_events");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.EventKey).HasColumnName("event_key").IsRequired();
            e.HasIndex(x => x.EventKey).IsUnique();
            e.Property(x => x.EventType).HasColumnName("event_type").HasConversion<string>();
            e.Property(x => x.StartsUtc).HasColumnName("starts_utc");
            e.Property(x => x.EndsUtc).HasColumnName("ends_utc");
            e.Property(x => x.ConfigJson).HasColumnName("config_json").HasColumnType("jsonb");
            e.Property(x => x.IsActive).HasColumnName("is_active");
        });

        modelBuilder.Entity<PlayerEventProgress>(e =>
        {
            e.ToTable("player_event_progress");
            e.HasKey(x => new { x.EventId, x.PlayerId });
            e.Property(x => x.EventId).HasColumnName("event_id");
            e.Property(x => x.PlayerId).HasColumnName("player_id");
            e.Property(x => x.Points).HasColumnName("points");
            e.Property(x => x.HasPremiumPass).HasColumnName("has_premium_pass");
            e.Property(x => x.ClaimedTiersJson).HasColumnName("claimed_tiers").HasColumnType("jsonb");
            e.Property(x => x.UpdatedUtc).HasColumnName("updated_utc");
        });

        modelBuilder.Entity<PlayerMasteryNode>(e =>
        {
            e.ToTable("player_mastery_nodes");
            e.HasKey(x => new { x.PlayerId, x.OrganizationId, x.NodeId });
            e.Property(x => x.PlayerId).HasColumnName("player_id");
            e.Property(x => x.OrganizationId).HasColumnName("organization_id");
            e.Property(x => x.NodeId).HasColumnName("node_id");
            e.Property(x => x.Rank).HasColumnName("rank");
            e.Property(x => x.UnlockedUtc).HasColumnName("unlocked_utc");
        });

        modelBuilder.Entity<WorldBossEncounter>(e =>
        {
            e.ToTable("world_boss_encounters");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.BossKey).HasColumnName("boss_key").HasConversion<string>();
            e.Property(x => x.Phase).HasColumnName("phase");
            e.Property(x => x.MaxHp).HasColumnName("max_hp");
            e.Property(x => x.CurrentHp).HasColumnName("current_hp");
            e.Property(x => x.StartsUtc).HasColumnName("starts_utc");
            e.Property(x => x.EndsUtc).HasColumnName("ends_utc");
            e.Property(x => x.Status).HasColumnName("status").HasConversion<string>();
        });

        modelBuilder.Entity<WorldBossRanking>(e =>
        {
            e.ToTable("world_boss_rankings");
            e.HasKey(x => new { x.EncounterId, x.PlayerId });
            e.Property(x => x.EncounterId).HasColumnName("encounter_id");
            e.Property(x => x.PlayerId).HasColumnName("player_id");
            e.Property(x => x.TotalDamage).HasColumnName("total_damage");
            e.Property(x => x.UpdatedUtc).HasColumnName("updated_utc");
        });
    }

    /// <summary>
    /// Acquires an exclusive PostgreSQL row-level lock (SELECT ... FOR UPDATE) inside an active transaction
    /// so concurrent Jade/Silver/Gacha requests can never double-spend or produce negative balances.
    /// </summary>
    public async Task<Player?> LockPlayerForUpdateAsync(Guid playerId, CancellationToken ct = default)
    {
        if (Database.IsNpgsql())
        {
            return await Players
                .FromSqlInterpolated($"SELECT * FROM players WHERE id = {playerId} FOR UPDATE")
                .FirstOrDefaultAsync(ct);
        }

        return await Players.FirstOrDefaultAsync(p => p.Id == playerId, ct);
    }
}
