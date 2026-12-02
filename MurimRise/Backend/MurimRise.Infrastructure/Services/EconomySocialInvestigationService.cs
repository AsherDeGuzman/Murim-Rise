using Microsoft.EntityFrameworkCore;
using MurimRise.Core.Config;
using MurimRise.Core.Contracts;
using MurimRise.Domain.Entities;
using MurimRise.Infrastructure.Persistence;

namespace MurimRise.Infrastructure.Services;

/// <summary>
/// Authoritative M5 Backend Service:
/// 1. Three Streamlined Crafting Stations (Alchemy Furnace, Blacksmith Forge, Formation Workshop) with VIP queue slots & Org synergy
/// 2. The Martial Exchange (Two-tier Silver/Market Jade, 6-10% VIP tax sink, +/-30-50% Anti-RMT price bands, anonymous lowest-price-first matching, Bind-on-Purchase, Third-Rate + Faction selling gate, zero VIP XP from trades)
/// 3. Heaven Usurping Investigation Board (cross-faction clue persistence) & Co-op Boss Raids
/// </summary>
public sealed class EconomySocialInvestigationService
{
    private readonly MurimRiseDbContext _db;
    private readonly TimeProvider _clock;

    public EconomySocialInvestigationService(MurimRiseDbContext db, TimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    private DateTime UtcNow => _clock.GetUtcNow().UtcDateTime;

    // =========================================================================
    // 1. THREE STREAMLINED CRAFTING STATIONS
    // =========================================================================

    public async Task<List<CraftJobDto>> GetCraftingJobsAsync(Guid playerId, CancellationToken ct = default)
    {
        return await _db.CraftingJobs.AsNoTracking()
            .Where(j => j.PlayerId == playerId && !j.IsClaimed)
            .OrderBy(j => j.CompletesUtc)
            .Select(j => new CraftJobDto
            {
                JobId = j.Id,
                Station = j.Station.ToString(),
                RecipeId = j.RecipeId,
                OutputItemId = j.OutputItemId,
                StartedUtc = j.StartedUtc,
                CompletesUtc = j.CompletesUtc,
                IsClaimed = j.IsClaimed,
                OrgSynergyBonusPercent = j.OrgSynergyBonusPercent
            })
            .ToListAsync(ct);
    }

    public async Task<CraftJobDto> StartCraftAsync(Guid playerId, StartCraftRequest req, string idempotencyKey, CancellationToken ct = default)
    {
        var recipe = CraftingAndInvestigationCatalog.FindRecipe(req.RecipeId)
            ?? throw new DomainException(404, M5ErrorCodes.UnknownRecipe, $"Unknown crafting recipe: {req.RecipeId}");

        await using var tx = await BeginOptionalTransactionAsync(ct);
        var player = await _db.LockPlayerForUpdateAsync(playerId, ct)
            ?? throw new DomainException(404, "PLAYER_NOT_FOUND", "Player not found.");

        // Enforce VIP queue capacity per station (Alchemy / Blacksmith / Formation)
        var vip = VipTable.GetTier(player.VipLevel);
        int maxSlots = recipe.Station switch
        {
            CraftingStationType.AlchemyFurnace => vip.AlchemyQueues,
            CraftingStationType.BlacksmithForge => vip.BlacksmithQueues,
            _ => vip.FormationQueues
        };
        int activeCount = await _db.CraftingJobs.CountAsync(
            j => j.PlayerId == player.Id && j.Station == recipe.Station && !j.IsClaimed, ct);
        if (activeCount >= maxSlots)
            throw new DomainException(400, M5ErrorCodes.CraftingQueueFull, $"{recipe.Station} queue full ({activeCount}/{maxSlots} slots for VIP {player.VipLevel}).");

        if (player.Silver < recipe.SilverCost)
            throw new DomainException(400, M5ErrorCodes.InsufficientSilver, $"Need {recipe.SilverCost} Silver to craft {recipe.DisplayName}.");

        // Validate & deduct required ingredients
        var ingIds = recipe.Ingredients.Select(i => i.ItemId).ToList();
        var invItems = await _db.PlayerInventoryItems
            .Where(i => i.PlayerId == player.Id && ingIds.Contains(i.ItemId))
            .ToDictionaryAsync(i => i.ItemId, StringComparer.OrdinalIgnoreCase, ct);

        foreach (var ing in recipe.Ingredients)
        {
            if (!invItems.TryGetValue(ing.ItemId, out var owned) || owned.Quantity < ing.Quantity)
                throw new DomainException(400, M5ErrorCodes.InsufficientIngredients, $"Missing ingredient {ing.ItemId} (need {ing.Quantity}).");
        }
        foreach (var ing in recipe.Ingredients)
            invItems[ing.ItemId].Quantity -= ing.Quantity;

        DateTime now = UtcNow;
        player.Silver -= recipe.SilverCost;
        _db.CurrencyLedger.Add(new CurrencyLedgerEntry
        {
            PlayerId = player.Id,
            CurrencyType = CurrencyType.Silver,
            Delta = -recipe.SilverCost,
            BalanceAfter = player.Silver,
            Reason = $"craft:{recipe.RecipeId}",
            IdempotencyKey = idempotencyKey,
            CreatedUtc = now
        });

        // Organization synergy speeds up craft duration (Tang/Blood/Nether Alchemy, Asura/Shaolin/Namgung Forge, Zhuge Formation)
        var membership = await _db.PlayerOrgMemberships.AsNoTracking().FirstOrDefaultAsync(m => m.PlayerId == player.Id, ct);
        double synergyBonus = CraftingAndInvestigationCatalog.GetOrgCraftingSpeedBonus(membership?.OrgId, recipe.Station);
        double effectiveSec = Math.Max(5.0, recipe.CraftTimeSec / (1.0 + synergyBonus));

        var job = new CraftingJob
        {
            PlayerId = player.Id,
            Station = recipe.Station,
            RecipeId = recipe.RecipeId,
            OutputItemId = recipe.OutputItemId,
            OutputQuantity = 1,
            OrgSynergyBonusPercent = synergyBonus * 100.0,
            StartedUtc = now,
            CompletesUtc = now.AddSeconds(effectiveSec),
            IsClaimed = false
        };
        _db.CraftingJobs.Add(job);

        await _db.SaveChangesAsync(ct);
        if (tx != null) await tx.CommitAsync(ct);

        return new CraftJobDto
        {
            JobId = job.Id,
            Station = job.Station.ToString(),
            RecipeId = job.RecipeId,
            OutputItemId = job.OutputItemId,
            StartedUtc = job.StartedUtc,
            CompletesUtc = job.CompletesUtc,
            IsClaimed = job.IsClaimed,
            OrgSynergyBonusPercent = job.OrgSynergyBonusPercent
        };
    }

    public async Task<ClaimCraftResponse> ClaimCraftAsync(Guid playerId, Guid jobId, CancellationToken ct = default)
    {
        await using var tx = await BeginOptionalTransactionAsync(ct);
        var job = await _db.CraftingJobs.FirstOrDefaultAsync(j => j.Id == jobId && j.PlayerId == playerId, ct)
            ?? throw new DomainException(404, M5ErrorCodes.CraftJobNotFound, "Crafting job not found.");

        if (job.IsClaimed)
            throw new DomainException(400, "CRAFT_ALREADY_CLAIMED", "Crafting job already claimed.");
        if (UtcNow < job.CompletesUtc)
            throw new DomainException(400, M5ErrorCodes.CraftNotReady, $"Craft finishes at {job.CompletesUtc:O}.");

        job.IsClaimed = true;
        var owned = await _db.PlayerInventoryItems.FirstOrDefaultAsync(
            i => i.PlayerId == playerId && i.ItemId == job.OutputItemId, ct);
        if (owned == null)
        {
            _db.PlayerInventoryItems.Add(new PlayerInventoryItem
            {
                PlayerId = playerId,
                ItemId = job.OutputItemId,
                ItemType = InventoryItemType.Pill,
                Quantity = job.OutputQuantity,
                StarLevel = 1,
                IsBound = false // Newly crafted items can be traded once in the Martial Exchange!
            });
        }
        else
        {
            owned.Quantity += job.OutputQuantity;
        }

        await _db.SaveChangesAsync(ct);
        if (tx != null) await tx.CommitAsync(ct);

        return new ClaimCraftResponse
        {
            JobId = job.Id,
            OutputItemId = job.OutputItemId,
            QuantityGranted = job.OutputQuantity
        };
    }

    // =========================================================================
    // 2. THE MARTIAL EXCHANGE (ANONYMOUS ANTI-RMT MARKETPLACE)
    // =========================================================================

    public async Task<MarketListingDto> CreateMarketListingAsync(Guid sellerId, CreateMarketListingRequest req, CancellationToken ct = default)
    {
        if (req.Quantity <= 0 || req.UnitPrice <= 0)
            throw new DomainException(400, "INVALID_LISTING", "Quantity and UnitPrice must be positive.");

        if (CraftingAndInvestigationCatalog.IsPermanentlyAccountBound(req.ItemId))
            throw new DomainException(403, M5ErrorCodes.ItemIsAccountBound, $"Item '{req.ItemId}' is permanently account-bound and cannot be sold.");

        await using var tx = await BeginOptionalTransactionAsync(ct);
        var seller = await _db.LockPlayerForUpdateAsync(sellerId, ct)
            ?? throw new DomainException(404, "PLAYER_NOT_FOUND", "Seller not found.");
        var membership = await _db.PlayerOrgMemberships.AsNoTracking().FirstOrDefaultAsync(m => m.PlayerId == sellerId, ct);

        // Anti-RMT Selling Gate: Third-Rate (Realm 2+) + Faction Entry Trial complete
        if (seller.RealmIndex < 2 || membership == null || membership.Faction == FactionType.Unaffiliated)
            throw new DomainException(403, M5ErrorCodes.MarketSellingGateNotMet, "Selling on the Martial Exchange requires Third-Rate Warrior + completed Faction Entry Trial.");

        var item = await _db.PlayerInventoryItems.FirstOrDefaultAsync(i => i.PlayerId == sellerId && i.ItemId == req.ItemId, ct);
        if (item == null || item.Quantity < req.Quantity)
            throw new DomainException(400, M5ErrorCodes.InsufficientIngredients, $"Insufficient quantity of '{req.ItemId}' to list.");

        // Bind-on-Purchase (1-trade rule): previously purchased items can never be resold!
        if (item.IsBound)
            throw new DomainException(403, M5ErrorCodes.ItemIsBindOnPurchase, $"Item '{req.ItemId}' is bound on purchase and cannot be resold.");

        // Dynamic Anti-RMT Price Band check (+/-30% consumables/mats, +/-50% rare armor/boss drops)
        var (currency, avgPrice, minAllowed, maxAllowed) = await GetItemPriceBandAsync(req.ItemId, ct);
        if (req.UnitPrice < minAllowed || req.UnitPrice > maxAllowed)
            throw new DomainException(400, M5ErrorCodes.PriceOutsideAntiRmtBand, $"UnitPrice {req.UnitPrice} outside Anti-RMT band [{minAllowed}..{maxAllowed}] (7d avg: {avgPrice}).");

        item.Quantity -= req.Quantity;
        DateTime now = UtcNow;
        var listing = new MarketListing
        {
            SellerPlayerId = sellerId,
            ItemId = req.ItemId,
            Currency = currency,
            Quantity = req.Quantity,
            UnitPrice = req.UnitPrice,
            Status = MarketListingStatus.Active,
            CreatedUtc = now
        };
        _db.MarketListings.Add(listing);

        await _db.SaveChangesAsync(ct);
        if (tx != null) await tx.CommitAsync(ct);

        return new MarketListingDto
        {
            ListingId = listing.Id,
            ItemId = listing.ItemId,
            Currency = listing.Currency.ToString(),
            Quantity = listing.Quantity,
            UnitPrice = listing.UnitPrice,
            Rolling7DayAverage = avgPrice,
            MinAllowedPrice = minAllowed,
            MaxAllowedPrice = maxAllowed,
            CreatedUtc = listing.CreatedUtc
        };
    }

    public async Task<List<MarketListingDto>> GetMarketOrderBookAsync(string itemId, CancellationToken ct = default)
    {
        var (_, avgPrice, minAllowed, maxAllowed) = await GetItemPriceBandAsync(itemId, ct);
        // Strictly anonymous: NEVER expose SellerPlayerId! Lowest-price-first ordering.
        return await _db.MarketListings.AsNoTracking()
            .Where(l => l.ItemId == itemId && l.Status == MarketListingStatus.Active)
            .OrderBy(l => l.UnitPrice)
            .ThenBy(l => l.CreatedUtc)
            .Take(25)
            .Select(l => new MarketListingDto
            {
                ListingId = l.Id,
                ItemId = l.ItemId,
                Currency = l.Currency.ToString(),
                Quantity = l.Quantity,
                UnitPrice = l.UnitPrice,
                Rolling7DayAverage = avgPrice,
                MinAllowedPrice = minAllowed,
                MaxAllowedPrice = maxAllowed,
                CreatedUtc = l.CreatedUtc
            })
            .ToListAsync(ct);
    }

    public async Task<BuyLowestMarketResponse> BuyLowestListingAsync(Guid buyerId, BuyLowestMarketRequest req, string idempotencyKey, CancellationToken ct = default)
    {
        await using var tx = await BeginOptionalTransactionAsync(ct);

        // Anonymous Lowest-Price-First matching (no direct 1-on-1 trade; excludes buyer's own listings)
        var listing = await _db.MarketListings
            .Where(l => l.ItemId == req.ItemId &&
                        l.Status == MarketListingStatus.Active &&
                        l.SellerPlayerId != buyerId &&
                        (req.MaxUnitPrice <= 0 || l.UnitPrice <= req.MaxUnitPrice))
            .OrderBy(l => l.UnitPrice)
            .ThenBy(l => l.CreatedUtc)
            .FirstOrDefaultAsync(ct)
            ?? throw new DomainException(404, M5ErrorCodes.NoMatchingMarketListing, $"No active listing found for '{req.ItemId}' within price cap.");

        // Lock buyer & seller in deterministic Guid order to avoid deadlocks!
        Guid firstId = buyerId.CompareTo(listing.SellerPlayerId) < 0 ? buyerId : listing.SellerPlayerId;
        Guid secondId = firstId == buyerId ? listing.SellerPlayerId : buyerId;
        var firstPlayer = await _db.LockPlayerForUpdateAsync(firstId, ct);
        var secondPlayer = await _db.LockPlayerForUpdateAsync(secondId, ct);
        var buyer = firstId == buyerId ? firstPlayer : secondPlayer;
        var seller = firstId == buyerId ? secondPlayer : firstPlayer;

        if (buyer == null || seller == null)
            throw new DomainException(404, "PLAYER_NOT_FOUND", "Buyer or seller account not found.");

        long totalCost = listing.UnitPrice * listing.Quantity;
        var sellerVip = VipTable.GetTier(seller.VipLevel);
        double taxPct = sellerVip.MarketplaceTaxPercent; // 10% -> 8% @ VIP 5 -> 6% @ VIP 8+
        long taxAmount = Math.Max(1L, (long)Math.Round(totalCost * (taxPct / 100.0)));
        long sellerNet = Math.Max(0L, totalCost - taxAmount);

        DateTime now = UtcNow;
        if (listing.Currency == MarketCurrencyKind.MarketJade)
        {
            if (buyer.Jade < totalCost)
                throw new DomainException(400, ErrorCodes.InsufficientJade, $"Need {totalCost} Market Jade to buy {listing.ItemId}.");
            buyer.Jade -= totalCost;
            seller.Jade += sellerNet;

            _db.CurrencyLedger.Add(new CurrencyLedgerEntry { PlayerId = buyer.Id, CurrencyType = CurrencyType.Jade, Delta = -totalCost, BalanceAfter = buyer.Jade, Reason = $"market_buy:{listing.ItemId}", IdempotencyKey = idempotencyKey + "_b", CreatedUtc = now });
            _db.CurrencyLedger.Add(new CurrencyLedgerEntry { PlayerId = seller.Id, CurrencyType = CurrencyType.Jade, Delta = sellerNet, BalanceAfter = seller.Jade, Reason = $"market_sell_net:{listing.ItemId}:tax_{taxAmount}", IdempotencyKey = idempotencyKey + "_s", CreatedUtc = now });
        }
        else
        {
            if (buyer.Silver < totalCost)
                throw new DomainException(400, M5ErrorCodes.InsufficientSilver, $"Need {totalCost} Silver to buy {listing.ItemId}.");
            buyer.Silver -= totalCost;
            seller.Silver += sellerNet;

            _db.CurrencyLedger.Add(new CurrencyLedgerEntry { PlayerId = buyer.Id, CurrencyType = CurrencyType.Silver, Delta = -totalCost, BalanceAfter = buyer.Silver, Reason = $"market_buy:{listing.ItemId}", IdempotencyKey = idempotencyKey + "_b", CreatedUtc = now });
            _db.CurrencyLedger.Add(new CurrencyLedgerEntry { PlayerId = seller.Id, CurrencyType = CurrencyType.Silver, Delta = sellerNet, BalanceAfter = seller.Silver, Reason = $"market_sell_net:{listing.ItemId}:tax_{taxAmount}", IdempotencyKey = idempotencyKey + "_s", CreatedUtc = now });
        }

        // Mark listing sold & grant buyer a Bind-on-Purchase item (1-trade rule; NEVER grants VIP XP!)
        listing.Status = MarketListingStatus.Sold;
        listing.SoldUtc = now;

        var buyerInv = await _db.PlayerInventoryItems.FirstOrDefaultAsync(i => i.PlayerId == buyer.Id && i.ItemId == listing.ItemId, ct);
        if (buyerInv == null)
        {
            _db.PlayerInventoryItems.Add(new PlayerInventoryItem
            {
                PlayerId = buyer.Id,
                ItemId = listing.ItemId,
                ItemType = InventoryItemType.Pill,
                Quantity = listing.Quantity,
                StarLevel = 1,
                IsBound = true // Strictly Bind-on-Purchase!
            });
        }
        else
        {
            buyerInv.Quantity += listing.Quantity;
            buyerInv.IsBound = true;
        }

        // Update rolling 7-day average price
        var avgRow = await _db.MarketPriceAverages.FirstOrDefaultAsync(a => a.ItemId == listing.ItemId, ct);
        if (avgRow == null)
        {
            _db.MarketPriceAverages.Add(new MarketPriceAverage
            {
                ItemId = listing.ItemId,
                Currency = listing.Currency,
                Rolling7DayAvgPrice = listing.UnitPrice,
                TradeSampleCount = 1,
                UpdatedUtc = now
            });
        }
        else
        {
            long newAvg = (long)Math.Round(((avgRow.Rolling7DayAvgPrice * Math.Min(avgRow.TradeSampleCount, 20)) + listing.UnitPrice) / (double)(Math.Min(avgRow.TradeSampleCount, 20) + 1));
            avgRow.Rolling7DayAvgPrice = Math.Max(1, newAvg);
            avgRow.TradeSampleCount++;
            avgRow.UpdatedUtc = now;
        }

        await _db.SaveChangesAsync(ct);
        if (tx != null) await tx.CommitAsync(ct);

        return new BuyLowestMarketResponse
        {
            MatchedListingId = listing.Id,
            ItemId = listing.ItemId,
            Currency = listing.Currency.ToString(),
            QuantityPurchased = listing.Quantity,
            TotalPaid = totalCost,
            SellerTaxDeducted = taxAmount,
            SellerTaxPercent = taxPct,
            BoundOnPurchase = true,
            VipXpGranted = 0 // VIP XP is strictly NEVER earned from Marketplace trades!
        };
    }

    private async Task<(MarketCurrencyKind currency, long avgPrice, long minAllowed, long maxAllowed)> GetItemPriceBandAsync(string itemId, CancellationToken ct)
    {
        var rcp = CraftingAndInvestigationCatalog.FindRecipeByOutput(itemId);
        MarketCurrencyKind currency = rcp?.TradeCurrency ?? MarketCurrencyKind.Silver;
        long seedAvg = rcp?.ReferenceMarketPrice ?? 1000;

        var row = await _db.MarketPriceAverages.AsNoTracking().FirstOrDefaultAsync(a => a.ItemId == itemId, ct);
        long avg = row?.Rolling7DayAvgPrice ?? seedAvg;
        if (row != null) currency = row.Currency;

        double band = CraftingAndInvestigationCatalog.GetPriceBandPercent(itemId);
        long minAllowed = Math.Max(1, (long)Math.Floor(avg * (1.0 - band)));
        long maxAllowed = Math.Max(minAllowed, (long)Math.Ceiling(avg * (1.0 + band)));
        return (currency, avg, minAllowed, maxAllowed);
    }

    // =========================================================================
    // 3. HEAVEN USURPING INVESTIGATION BOARD & CO-OP BOSSES
    // =========================================================================

    public async Task<List<InvestigationPillarStateDto>> GetInvestigationBoardAsync(Guid playerId, CancellationToken ct = default)
    {
        var unlocked = await _db.PlayerInvestigationClues.AsNoTracking()
            .Where(c => c.PlayerId == playerId)
            .ToDictionaryAsync(c => c.ClueId, StringComparer.OrdinalIgnoreCase, ct);

        return CraftingAndInvestigationCatalog.InvestigationPillars.Select(p =>
        {
            unlocked.TryGetValue(p.ClueId, out var state);
            bool orth = state?.OrthodoxHalfUnlocked ?? false;
            bool cult = state?.CultHalfUnlocked ?? false;
            return new InvestigationPillarStateDto
            {
                ClueId = p.ClueId,
                Title = p.Title,
                Revelation = (orth || cult) ? p.Revelation : "Uncover faction evidence to reveal this piece of the Vacant Thrones conspiracy.",
                OrthodoxHalfUnlocked = orth,
                OrthodoxEvidence = orth ? p.OrthodoxEvidence : "Locked — Orthodox Alliance evidence required.",
                CultHalfUnlocked = cult,
                CultEvidence = cult ? p.CultEvidence : "Locked — Heavenly Demon Cult evidence required."
            };
        }).ToList();
    }

    public async Task<InvestigationPillarStateDto> UnlockClueEvidenceAsync(Guid playerId, UnlockClueRequest req, CancellationToken ct = default)
    {
        var pillar = CraftingAndInvestigationCatalog.InvestigationPillars
            .FirstOrDefault(p => string.Equals(p.ClueId, req.ClueId, StringComparison.OrdinalIgnoreCase))
            ?? throw new DomainException(404, M5ErrorCodes.UnknownInvestigationClue, $"Unknown clueId: {req.ClueId}");

        var membership = await _db.PlayerOrgMemberships.AsNoTracking().FirstOrDefaultAsync(m => m.PlayerId == playerId, ct);
        var faction = membership?.Faction ?? FactionType.Orthodox;

        var state = await _db.PlayerInvestigationClues.FirstOrDefaultAsync(
            c => c.PlayerId == playerId && c.ClueId == pillar.ClueId, ct);
        if (state == null)
        {
            state = new PlayerInvestigationClue { PlayerId = playerId, ClueId = pillar.ClueId };
            _db.PlayerInvestigationClues.Add(state);
        }

        // Defectors keep previously unlocked half and unlock their new faction's half!
        if (faction == FactionType.Cult) state.CultHalfUnlocked = true;
        else state.OrthodoxHalfUnlocked = true;
        state.UpdatedUtc = UtcNow;

        await _db.SaveChangesAsync(ct);

        return new InvestigationPillarStateDto
        {
            ClueId = pillar.ClueId,
            Title = pillar.Title,
            Revelation = pillar.Revelation,
            OrthodoxHalfUnlocked = state.OrthodoxHalfUnlocked,
            OrthodoxEvidence = state.OrthodoxHalfUnlocked ? pillar.OrthodoxEvidence : "Locked — Orthodox Alliance evidence required.",
            CultHalfUnlocked = state.CultHalfUnlocked,
            CultEvidence = state.CultHalfUnlocked ? pillar.CultEvidence : "Locked — Heavenly Demon Cult evidence required."
        };
    }

    public async Task<CoopBossRaidDto> GetOrSpawnActiveCoopBossAsync(CancellationToken ct = default)
    {
        DateTime now = UtcNow;
        var raid = await _db.CoopBossRaids
            .Where(r => r.Status == CoopRaidStatus.Active && r.ExpiresUtc > now)
            .OrderByDescending(r => r.StartedUtc)
            .FirstOrDefaultAsync(ct);

        if (raid == null)
        {
            raid = new CoopBossRaid
            {
                BossId = "boss_hu_masked_executive",
                BossName = "Masked Executive of Heaven Usurping",
                MaxHp = 250_000.0,
                RemainingHp = 250_000.0,
                Status = CoopRaidStatus.Active,
                StartedUtc = now,
                ExpiresUtc = now.AddHours(6)
            };
            _db.CoopBossRaids.Add(raid);
            await _db.SaveChangesAsync(ct);
        }

        int participants = await _db.CoopBossContributions.CountAsync(c => c.RaidId == raid.Id, ct);
        return new CoopBossRaidDto
        {
            RaidId = raid.Id,
            BossId = raid.BossId,
            BossName = raid.BossName,
            MaxHp = raid.MaxHp,
            RemainingHp = raid.RemainingHp,
            Status = raid.Status.ToString(),
            ParticipantCount = participants
        };
    }

    public async Task<CoopBossContributeResponse> ContributeToCoopBossAsync(Guid playerId, CoopBossContributeRequest req, string idempotencyKey, CancellationToken ct = default)
    {
        if (req.DamageDealt <= 0)
            throw new DomainException(400, "INVALID_DAMAGE", "DamageDealt must be positive.");

        await using var tx = await BeginOptionalTransactionAsync(ct);
        var raid = await _db.CoopBossRaids.FirstOrDefaultAsync(r => r.Id == req.RaidId, ct)
            ?? throw new DomainException(404, M5ErrorCodes.CoopRaidNotActive, "Co-op boss raid not found.");

        DateTime now = UtcNow;
        if (raid.Status != CoopRaidStatus.Active || now > raid.ExpiresUtc)
            throw new DomainException(400, M5ErrorCodes.CoopRaidNotActive, "Co-op boss raid is no longer active.");

        var player = await _db.LockPlayerForUpdateAsync(playerId, ct)
            ?? throw new DomainException(404, "PLAYER_NOT_FOUND", "Player not found.");

        // Cap per-submission damage to prevent forged one-shots
        double maxHitPerSubmission = Math.Max(15_000.0, 25_000.0 * player.RealmIndex);
        double acceptedDmg = Math.Min(req.DamageDealt, maxHitPerSubmission);

        raid.RemainingHp = Math.Max(0.0, raid.RemainingHp - acceptedDmg);
        bool defeated = raid.RemainingHp <= 0.0;
        if (defeated) raid.Status = CoopRaidStatus.Defeated;

        var contrib = await _db.CoopBossContributions.FirstOrDefaultAsync(
            c => c.RaidId == raid.Id && c.PlayerId == player.Id, ct);
        if (contrib == null)
        {
            contrib = new CoopBossContribution { RaidId = raid.Id, PlayerId = player.Id, TotalDamage = acceptedDmg, UpdatedUtc = now };
            _db.CoopBossContributions.Add(contrib);
        }
        else
        {
            contrib.TotalDamage += acceptedDmg;
            contrib.UpdatedUtc = now;
        }

        // Guaranteed personal reward payout (Silver + Investigation Clue unlock!)
        long silverReward = defeated ? 4500L : 1200L;
        player.Silver += silverReward;
        _db.CurrencyLedger.Add(new CurrencyLedgerEntry
        {
            PlayerId = player.Id,
            CurrencyType = CurrencyType.Silver,
            Delta = silverReward,
            BalanceAfter = player.Silver,
            Reason = $"coop_boss:{raid.BossId}",
            IdempotencyKey = idempotencyKey,
            CreatedUtc = now
        });

        await _db.SaveChangesAsync(ct);
        if (tx != null) await tx.CommitAsync(ct);

        string unlockedClue = "clue_01_silent_catalyst";
        await UnlockClueEvidenceAsync(player.Id, new UnlockClueRequest { ClueId = unlockedClue, Source = "CoopBoss" }, ct);

        return new CoopBossContributeResponse
        {
            RaidId = raid.Id,
            RemainingBossHp = raid.RemainingHp,
            BossDefeated = defeated,
            SilverReward = silverReward,
            UnlockedClueId = unlockedClue
        };
    }

    private async Task<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction?> BeginOptionalTransactionAsync(CancellationToken ct)
    {
        if (_db.Database.IsRelational())
            return await _db.Database.BeginTransactionAsync(ct);
        return null;
    }
}
