using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace MurimRise.M7.LiveOps
{
    [Serializable]
    public sealed class LocalMasteryNodeState
    {
        public string nodeId;
        public string organizationId;
        public int tier; // 2 = Tier-2 Secret Art, 3 = Tier-3 Apex Art
        public string displayName;
        public string description;
        public int requiredRealmIndex;
        public int currentRank;
        public int maxRank;
        public long baseSilverCost;
        public long baseRefiningDustCost;
        public bool isSuspended;
    }

    [Serializable]
    public sealed class LocalLiveOpsPassState
    {
        public string eventKey = "mini_pass_black_wind_01";
        public string title = "Black Wind Expedition Pass";
        public int totalTiers = 10;
        public long pointsPerTier = 100;
        public long currentPoints = 0;
        public bool hasPremiumTrack = false;
        public double remainingHours = 335.0;
        public List<int> claimedTiers = new List<int>();
    }

    /// <summary>
    /// M7 Pass 4 Unity UI Toolkit Presenter & Local State Driver:
    /// - Drives LiveOpsEventHub.uxml (1-2 week Mini Event Pass progress, Free vs. Premium claim tracks, DTC Webshop bonus banner).
    /// - Drives MasteryTreePanel.uxml (Tier-2 Secret Art & Tier-3 Apex Art unlocks, active loadout equipping,
    ///   and non-destructive rank suspension when transferring/betraying organizations!).
    /// </summary>
    public class LiveOpsAndMasteryPresenter : MonoBehaviour
    {
        [Header("Active Player State")]
        public string activeOrganizationId = "namgung";
        public int playerRealmIndex = 5;
        public long playerSilver = 50_000;
        public long playerJade = 0;
        public long playerRefiningDust = 80;
        public string equippedSecretArtNodeId = string.Empty;

        [Header("LiveOps Mini Event Pass")]
        public LocalLiveOpsPassState activePass = new LocalLiveOpsPassState();

        [Header("Mastery Nodes (Active + Suspended Former Orgs)")]
        public List<LocalMasteryNodeState> masteryNodes = new List<LocalMasteryNodeState>();

        public event Action<string> OnStatusMessage;

        private VisualElement _liveOpsRoot;
        private VisualElement _masteryRoot;

        public void InitializeDefaultMasteryCatalog(string orgId = "namgung")
        {
            activeOrganizationId = orgId;
            if (masteryNodes.Count > 0) return;

            AddOrgPair("namgung", "namgung_t2_sky_cleaver", "Sky-Cleaving Sword Intent",
                "Piercing lightning wave (+25% vs Exposed).",
                "namgung_t3_emperor_domain", "Emperor's Thunder Domain",
                "Full-arena sword storm + guaranteed crit.");
            AddOrgPair("mount_hua", "mount_hua_t2_seven_blossoms", "Seven Plum Blossom Illusion",
                "7-hit phantom rush; resets Skill 1 CD.",
                "mount_hua_t3_spring_eclipse", "Twenty-Four Petals Eclipse",
                "12-hit crimson-plum cyclone + 4s haste.");
            AddOrgPair("blood_demon", "blood_demon_t2_crimson_surge", "Blood River Cataclysm",
                "35% lifesteal + heavy Bleed explosion.",
                "blood_demon_t3_asura_heart", "Crimson Demon Sovereign",
                "Death-defying 4s frenzy + 40% ATK.");
            AddOrgPair("shadow_demon", "shadow_demon_t2_night_veil", "Abyssal Phantom Mirror",
                "3s stealth + twin shadow clones.",
                "shadow_demon_t3_void_sever", "Eclipse Void Severance",
                "Guaranteed Crit execute (+40% <35% HP).");
        }

        private void AddOrgPair(string orgId, string t2Id, string t2Name, string t2Desc, string t3Id, string t3Name, string t3Desc)
        {
            masteryNodes.Add(new LocalMasteryNodeState
            {
                nodeId = t2Id,
                organizationId = orgId,
                tier = 2,
                displayName = t2Name,
                description = t2Desc,
                requiredRealmIndex = 4,
                currentRank = 0,
                maxRank = 5,
                baseSilverCost = 5_000,
                baseRefiningDustCost = 10,
                isSuspended = !string.Equals(orgId, activeOrganizationId, StringComparison.OrdinalIgnoreCase)
            });
            masteryNodes.Add(new LocalMasteryNodeState
            {
                nodeId = t3Id,
                organizationId = orgId,
                tier = 3,
                displayName = t3Name,
                description = t3Desc,
                requiredRealmIndex = 7,
                currentRank = 0,
                maxRank = 3,
                baseSilverCost = 18_000,
                baseRefiningDustCost = 35,
                isSuspended = !string.Equals(orgId, activeOrganizationId, StringComparison.OrdinalIgnoreCase)
            });
        }

        // --- LIVEOPS MINI EVENT PASS LOGIC ---

        public void AddEventPoints(long points)
        {
            if (points <= 0) return;
            activePass.currentPoints += points;
            RefreshLiveOpsUi();
        }

        public void UnlockPremiumPassTrack()
        {
            activePass.hasPremiumTrack = true;
            OnStatusMessage?.Invoke("Premium Expedition Track unlocked! Future tier claims grant +300% Bonus Jade.");
            RefreshLiveOpsUi();
        }

        public bool TryClaimPassTier(int tier, out long jadeGranted, out long silverGranted)
        {
            jadeGranted = 0;
            silverGranted = 0;

            if (tier < 1 || tier > activePass.totalTiers) return false;
            if (activePass.claimedTiers.Contains(tier)) return false;

            long reqPts = tier * activePass.pointsPerTier;
            if (activePass.currentPoints < reqPts)
            {
                OnStatusMessage?.Invoke($"Need {reqPts} Event Points to claim Tier {tier}.");
                return false;
            }

            silverGranted = 1500L * tier;
            long freeJade = 30L * tier;
            long premJade = activePass.hasPremiumTrack ? 90L * tier : 0L;
            jadeGranted = freeJade + premJade;

            playerSilver += silverGranted;
            playerJade += jadeGranted;
            activePass.claimedTiers.Add(tier);

            OnStatusMessage?.Invoke($"Claimed Pass Tier {tier}: +{silverGranted} Silver, +{jadeGranted} Jade!");
            RefreshLiveOpsUi();
            return true;
        }

        public int GetNextClaimableTier()
        {
            int maxUnlocked = (int)Math.Min(activePass.totalTiers, activePass.currentPoints / Math.Max(1, activePass.pointsPerTier));
            for (int t = 1; t <= maxUnlocked; t++)
            {
                if (!activePass.claimedTiers.Contains(t))
                    return t;
            }
            return -1;
        }

        // --- EXPANDED ORGANIZATION MASTERY TREE LOGIC ---

        public bool TryUnlockOrUpgradeMastery(string nodeId, out string error)
        {
            error = string.Empty;
            var node = masteryNodes.FirstOrDefault(n => n.nodeId == nodeId);
            if (node == null)
            {
                error = "Unknown mastery node.";
                return false;
            }
            if (!string.Equals(node.organizationId, activeOrganizationId, StringComparison.OrdinalIgnoreCase))
            {
                error = $"Must belong to {node.organizationId} to train {node.displayName}.";
                return false;
            }
            if (playerRealmIndex < node.requiredRealmIndex)
            {
                error = $"Requires Realm {node.requiredRealmIndex}+ to unlock {node.displayName}.";
                return false;
            }
            if (node.currentRank >= node.maxRank)
            {
                error = $"{node.displayName} is already at Max Rank.";
                return false;
            }

            int nextRank = node.currentRank + 1;
            long silverCost = node.baseSilverCost * nextRank;
            long dustCost = node.baseRefiningDustCost * nextRank;
            if (playerSilver < silverCost || playerRefiningDust < dustCost)
            {
                error = $"Requires {silverCost} Silver and {dustCost} Refining Dust.";
                return false;
            }

            playerSilver -= silverCost;
            playerRefiningDust -= dustCost;
            node.currentRank = nextRank;
            node.isSuspended = false;

            OnStatusMessage?.Invoke($"Mastery Upgraded: {node.displayName} is now Rank {node.currentRank}/{node.maxRank}!");
            RefreshMasteryUi();
            return true;
        }

        public bool TryEquipSecretArt(string nodeId)
        {
            var node = masteryNodes.FirstOrDefault(n => n.nodeId == nodeId);
            if (node == null || node.currentRank <= 0 || node.isSuspended)
                return false;
            if (!string.Equals(node.organizationId, activeOrganizationId, StringComparison.OrdinalIgnoreCase))
                return false;

            equippedSecretArtNodeId = node.nodeId;
            OnStatusMessage?.Invoke($"Equipped Secret Art: {node.displayName} (Rank {node.currentRank})!");
            RefreshMasteryUi();
            return true;
        }

        /// <summary>
        /// M7 Pass 2 / Pass 4 Guardrail: Transferring or betraying organizations SUSPENDS prior org mastery
        /// nodes without deleting rank progress; rejoining immediately restores active access!
        /// </summary>
        public void OnOrganizationChanged(string newOrgId)
        {
            activeOrganizationId = newOrgId;
            foreach (var node in masteryNodes)
            {
                node.isSuspended = !string.Equals(node.organizationId, newOrgId, StringComparison.OrdinalIgnoreCase);
            }

            var currentEquipped = masteryNodes.FirstOrDefault(n => n.nodeId == equippedSecretArtNodeId);
            if (currentEquipped != null && currentEquipped.isSuspended)
            {
                equippedSecretArtNodeId = string.Empty;
            }

            RefreshMasteryUi();
        }

        // --- UI TOOLKIT BINDING ---

        public void BindLiveOpsHub(VisualElement root)
        {
            _liveOpsRoot = root;
            if (_liveOpsRoot == null) return;

            var btnClaim = _liveOpsRoot.Q<Button>("BtnClaimNextTier");
            if (btnClaim != null)
            {
                btnClaim.clicked += () =>
                {
                    int next = GetNextClaimableTier();
                    if (next > 0) TryClaimPassTier(next, out _, out _);
                };
            }

            var btnPrem = _liveOpsRoot.Q<Button>("BtnUnlockPremiumTrack");
            if (btnPrem != null) btnPrem.clicked += UnlockPremiumPassTrack;

            var btnClose = _liveOpsRoot.Q<Button>("BtnCloseLiveOpsHub");
            if (btnClose != null) btnClose.clicked += () => _liveOpsRoot.AddToClassList("hidden");

            RefreshLiveOpsUi();
        }

        public void BindMasteryTree(VisualElement root)
        {
            _masteryRoot = root;
            if (_masteryRoot == null) return;
            InitializeDefaultMasteryCatalog(activeOrganizationId);

            var btnT2 = _masteryRoot.Q<Button>("BtnUnlockTier2");
            if (btnT2 != null) btnT2.clicked += () =>
            {
                var t2 = GetActiveOrgNode(2);
                if (t2 != null) TryUnlockOrUpgradeMastery(t2.nodeId, out _);
            };
            var btnEquipT2 = _masteryRoot.Q<Button>("BtnEquipTier2");
            if (btnEquipT2 != null) btnEquipT2.clicked += () =>
            {
                var t2 = GetActiveOrgNode(2);
                if (t2 != null) TryEquipSecretArt(t2.nodeId);
            };

            var btnT3 = _masteryRoot.Q<Button>("BtnUnlockTier3");
            if (btnT3 != null) btnT3.clicked += () =>
            {
                var t3 = GetActiveOrgNode(3);
                if (t3 != null) TryUnlockOrUpgradeMastery(t3.nodeId, out _);
            };
            var btnEquipT3 = _masteryRoot.Q<Button>("BtnEquipTier3");
            if (btnEquipT3 != null) btnEquipT3.clicked += () =>
            {
                var t3 = GetActiveOrgNode(3);
                if (t3 != null) TryEquipSecretArt(t3.nodeId);
            };

            var btnClose = _masteryRoot.Q<Button>("BtnCloseMasteryTree");
            if (btnClose != null) btnClose.clicked += () => _masteryRoot.AddToClassList("hidden");

            RefreshMasteryUi();
        }

        private LocalMasteryNodeState GetActiveOrgNode(int tier)
            => masteryNodes.FirstOrDefault(n => string.Equals(n.organizationId, activeOrganizationId, StringComparison.OrdinalIgnoreCase) && n.tier == tier);

        public void RefreshLiveOpsUi()
        {
            if (_liveOpsRoot == null) return;

            var title = _liveOpsRoot.Q<Label>("LiveOpsTitleLabel");
            if (title != null) title.text = $"{activePass.title.ToUpperInvariant()} (MINI EVENT)";

            var timer = _liveOpsRoot.Q<Label>("LiveOpsCountdownLabel");
            if (timer != null)
            {
                int days = (int)(activePass.remainingHours / 24.0);
                int hrs = (int)(activePass.remainingHours % 24.0);
                timer.text = $"Time Remaining: {days}d {hrs}h • Zero-Patch LiveOps Schedule";
            }

            long maxPts = activePass.totalTiers * activePass.pointsPerTier;
            int unlockedTier = (int)Math.Min(activePass.totalTiers, activePass.currentPoints / Math.Max(1, activePass.pointsPerTier));
            var ptsLbl = _liveOpsRoot.Q<Label>("LiveOpsPointsLabel");
            if (ptsLbl != null) ptsLbl.text = $"Event Points: {activePass.currentPoints:N0} / {maxPts:N0} • Current Tier: {unlockedTier} / {activePass.totalTiers}";

            var fill = _liveOpsRoot.Q<VisualElement>("LiveOpsPointsFill");
            if (fill != null)
            {
                float pct = Mathf.Clamp01((float)activePass.currentPoints / Math.Max(1f, maxPts)) * 100f;
                fill.style.width = Length.Percent(pct);
            }

            var premLbl = _liveOpsRoot.Q<Label>("PremiumTrackLabel");
            if (premLbl != null)
                premLbl.text = activePass.hasPremiumTrack
                    ? "PREMIUM TRACK ($4.99): UNLOCKED (+300% Bonus Jade Active)"
                    : "PREMIUM TRACK ($4.99): LOCKED (+300% Bonus Jade & Exclusive Cosmetics)";
        }

        public void RefreshMasteryUi()
        {
            if (_masteryRoot == null) return;

            var hdr = _masteryRoot.Q<Label>("MasteryHeaderLabel");
            if (hdr != null) hdr.text = $"MARTIAL MASTERY TREE • {activeOrganizationId.ToUpperInvariant()}";

            var res = _masteryRoot.Q<Label>("MasteryResourceLabel");
            if (res != null) res.text = $"Realm: {playerRealmIndex} | Silver: {playerSilver:N0} | Refining Dust: {playerRefiningDust:N0}";

            var loadout = _masteryRoot.Q<Label>("ActiveLoadoutLabel");
            if (loadout != null)
            {
                var eq = masteryNodes.FirstOrDefault(n => n.nodeId == equippedSecretArtNodeId);
                loadout.text = eq != null
                    ? $"Equipped Secret Art: {eq.displayName} [Rank {eq.currentRank}]"
                    : "Equipped Secret Art: [None — Tier-1 Launch Kit Active]";
            }

            var t2 = GetActiveOrgNode(2);
            if (t2 != null)
            {
                var t2Title = _masteryRoot.Q<Label>("Tier2TitleLabel");
                if (t2Title != null) t2Title.text = $"TIER 2 SECRET ART (REALM {t2.requiredRealmIndex}+): {t2.displayName} [Rank {t2.currentRank} / {t2.maxRank}]";
                var t2Desc = _masteryRoot.Q<Label>("Tier2DescLabel");
                if (t2Desc != null) t2Desc.text = t2.description;
            }

            var t3 = GetActiveOrgNode(3);
            if (t3 != null)
            {
                var t3Title = _masteryRoot.Q<Label>("Tier3TitleLabel");
                if (t3Title != null) t3Title.text = $"TIER 3 APEX ART (REALM {t3.requiredRealmIndex}+): {t3.displayName} [Rank {t3.currentRank} / {t3.maxRank}]";
                var t3Desc = _masteryRoot.Q<Label>("Tier3DescLabel");
                if (t3Desc != null) t3Desc.text = t3.description;
            }

            var suspended = masteryNodes.Where(n => n.isSuspended && n.currentRank > 0).ToList();
            var suspLbl = _masteryRoot.Q<Label>("SuspendedMasteriesLabel");
            if (suspLbl != null)
            {
                suspLbl.text = suspended.Count == 0
                    ? "Former Organization Masteries (Suspended, Never Deleted): None"
                    : "Suspended Former Masteries: " + string.Join(", ", suspended.Select(s => $"{s.displayName} (R{s.currentRank})"));
            }
        }
    }
}
