using System;
using System.Collections.Generic;
using MurimRise.Core;
using MurimRise.M2.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace MurimRise.M5.Economy
{
    public enum LocalCraftingStation
    {
        AlchemyFurnace,
        BlacksmithForge,
        FormationWorkshop
    }

    [Serializable]
    public sealed class LocalMarketEntry
    {
        public string itemId;
        public long unitPrice;
        public long rolling7DayAvg;
        public double priceBandPercent;
        public bool isBoundOnPurchase;
    }

    /// <summary>
    /// M5 Unity UI Toolkit Presenter for the 3 Streamlined Crafting Stations
    /// (Alchemy Furnace, Blacksmith Forge, Formation Workshop) and the Anonymous Anti-RMT Martial Exchange.
    /// </summary>
    public class CraftingAndExchangePresenter : MonoBehaviour
    {
        public CultivationManager cultivation;
        public FactionThemeKind playerFaction = FactionThemeKind.Orthodox;
        public string activeOrgId = "tang";

        public LocalCraftingStation ActiveStation { get; private set; } = LocalCraftingStation.AlchemyFurnace;
        public readonly List<LocalMarketEntry> ActiveListings = new List<LocalMarketEntry>();
        public readonly HashSet<string> BoundOnPurchaseItems = new HashSet<string>();

        public event Action<string> OnStatusMessage;

        public double GetActiveOrgSynergyBonus(LocalCraftingStation station)
        {
            string org = (activeOrgId ?? string.Empty).ToLowerInvariant();
            if (station == LocalCraftingStation.AlchemyFurnace && (org == "tang" || org == "blood_demon" || org == "nether_demon"))
                return org == "tang" ? 0.10 : 0.08;
            if (station == LocalCraftingStation.BlacksmithForge && (org == "asura_demon" || org == "shaolin" || org == "namgung"))
                return org == "asura_demon" ? 0.10 : 0.08;
            if (station == LocalCraftingStation.FormationWorkshop && org == "zhuge")
                return 0.12;
            return 0.0;
        }

        public bool IsPriceWithinAntiRmtBand(long unitPrice, long rolling7DayAvg, double bandPercent)
        {
            long minPrice = Math.Max(1L, (long)Math.Floor(rolling7DayAvg * (1.0 - bandPercent)));
            long maxPrice = Math.Max(minPrice, (long)Math.Ceiling(rolling7DayAvg * (1.0 + bandPercent)));
            return unitPrice >= minPrice && unitPrice <= maxPrice;
        }

        public bool CanSellOnExchange(string itemId, long unitPrice, long rolling7DayAvg, double bandPercent, out string error)
        {
            if (cultivation != null && cultivation.realmIndex < 1)
            {
                error = "Selling requires Third-Rate Warrior + Faction Entry Trial.";
                return false;
            }
            if (playerFaction == FactionThemeKind.Unaffiliated)
            {
                error = "Must complete Faction Entry Trial before selling.";
                return false;
            }
            if (itemId.StartsWith("manual_") || itemId.StartsWith("relic_") || itemId.StartsWith("wpn_mythic_"))
            {
                error = "Gacha Manuals, Mythic Weapons & Relics are permanently account-bound.";
                return false;
            }
            if (BoundOnPurchaseItems.Contains(itemId))
            {
                error = "Item is Bind-on-Purchase (1-trade rule) and cannot be resold.";
                return false;
            }
            if (!IsPriceWithinAntiRmtBand(unitPrice, rolling7DayAvg, bandPercent))
            {
                error = "Price falls outside Anti-RMT dynamic band.";
                return false;
            }
            error = string.Empty;
            return true;
        }

        public bool TryBuyLowestListing(string itemId, out LocalMarketEntry matched, out double taxPercent)
        {
            matched = null;
            taxPercent = cultivation != null ? CultivationMath.GetMarketplaceTaxPercent(cultivation.vipTier) : 10.0;

            LocalMarketEntry best = null;
            for (int i = 0; i < ActiveListings.Count; i++)
            {
                var l = ActiveListings[i];
                if (l.itemId != itemId) continue;
                if (best == null || l.unitPrice < best.unitPrice)
                    best = l;
            }

            if (best == null) return false;
            if (cultivation != null && cultivation.silver < best.unitPrice) return false;

            if (cultivation != null) cultivation.silver -= best.unitPrice;
            ActiveListings.Remove(best);
            BoundOnPurchaseItems.Add(best.itemId);
            best.isBoundOnPurchase = true;
            matched = best;
            OnStatusMessage?.Invoke($"Bought lowest anonymous {best.itemId} for {best.unitPrice} Silver (Bound-on-Purchase, 0 VIP XP).");
            return true;
        }

        public void Bind(VisualElement root, Action onClose)
        {
            if (root == null) return;
            var craftView = root.Q<VisualElement>("CraftingStationView");
            var exchView = root.Q<VisualElement>("MartialExchangeView");
            var lblSummary = root.Q<Label>("CraftingStationSummaryLabel");
            var lblSynergy = root.Q<Label>("CraftingSynergyLabel");
            var lblTax = root.Q<Label>("ExchangeTaxAndGateLabel");

            void SelectStation(LocalCraftingStation st, string desc)
            {
                ActiveStation = st;
                craftView?.RemoveFromClassList("hidden");
                exchView?.AddToClassList("hidden");
                if (lblSummary != null) lblSummary.text = desc;
                if (lblSynergy != null) lblSynergy.text = $"Org Synergy: +{GetActiveOrgSynergyBonus(st) * 100.0:0}% | VIP {cultivation?.vipTier ?? 0}";
            }

            var bAlch = root.Q<Button>("BtnStationAlchemy");
            var bForge = root.Q<Button>("BtnStationBlacksmith");
            var bForm = root.Q<Button>("BtnStationFormation");
            var bExch = root.Q<Button>("BtnTabExchange");
            var bClose = root.Q<Button>("BtnCloseCraftingExchange");

            if (bAlch != null) bAlch.clicked += () => SelectStation(LocalCraftingStation.AlchemyFurnace, "Alchemy Furnace — Breakthrough Pills, Calming Pills, Poisons & Antidotes");
            if (bForge != null) bForge.clicked += () => SelectStation(LocalCraftingStation.BlacksmithForge, "Blacksmith Forge — Armor, Accessories, Affix Rerolls & Refinement Stones");
            if (bForm != null) bForm.clicked += () => SelectStation(LocalCraftingStation.FormationWorkshop, "Formation Workshop — Personal Qi Arrays, 2.5D Traps & Supply Line War Kits");
            if (bExch != null) bExch.clicked += () =>
            {
                craftView?.AddToClassList("hidden");
                exchView?.RemoveFromClassList("hidden");
                double tax = cultivation != null ? CultivationMath.GetMarketplaceTaxPercent(cultivation.vipTier) : 10.0;
                if (lblTax != null) lblTax.text = $"Selling Gate: Third-Rate + Faction Trial | Current VIP Tax: {tax:0.#}%";
            };
            if (bClose != null) bClose.clicked += () => onClose?.Invoke();

            SelectStation(LocalCraftingStation.AlchemyFurnace, "Alchemy Furnace — Breakthrough Pills, Calming Pills, Poisons & Antidotes");
        }
    }
}
