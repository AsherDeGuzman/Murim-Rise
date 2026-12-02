using System;
using System.Collections.Generic;
using MurimRise.Backend;
using MurimRise.Combat;
using MurimRise.Core;
using MurimRise.Data;
using MurimRise.UI;
using UnityEngine;

namespace MurimRise.Organizations
{
    /// <summary>
    /// Milestone M4 Organization Hub, 11 Entry Trials, Shared-Rig Visual Swapping,
    /// Sect Transfer (Severance Edict), and Cross-Faction Betrayal (2.5D Escape Gauntlet +
    /// Apostate Title + Paid Progress Protection + Week 3/4 Anti-Abuse Guardrail).
    /// </summary>
    public class OrganizationManager : MonoBehaviour
    {
        public static OrganizationManager Instance { get; private set; }

        [Header("Core References")]
        public CultivationManager cultivation;
        public MurimVerticalSliceState verticalState;
        public MurimBackendClient backend;
        public HeroController hero;
        public ArenaEncounterManager encounter;
        public FactionThemeManager themeManager;

        [Header("11 Organization Runtime Asset Bindings (Populated by M4 Scene Builder)")]
        public RuntimeAnimatorController defaultHeroController;
        public RuntimeAnimatorController[] orgAnimControllers = new RuntimeAnimatorController[11];
        public Material[] orgLitMaterials = new Material[11];
        public Sprite[] orgCrestSprites = new Sprite[11];
        public Sprite[] orgSkill1Icons = new Sprite[11];
        public Sprite[] orgSkill2Icons = new Sprite[11];

        [Header("M4 Ground Zone VFX & Audio")]
        public Sprite zoneVenomMistSprite;
        public Sprite zoneBaguaArraySprite;
        public Sprite zoneNetherCurseSprite;
        public AudioClip sfxThunderSlash;
        public AudioClip sfxVenomMist;
        public AudioClip sfxBaguaArray;
        public AudioClip sfxBetrayalAlarm;

        [Header("Live Organization & Betrayal State")]
        public OrganizationId currentOrg = OrganizationId.None;
        public string orgRankTitle = "Unaffiliated";
        public int clanMerit = 650;
        public int forbiddenLoreFragments = 3; // Collectable via drops / scouting
        public int villageRumorMissions = 3;
        public bool hasBrewedPoisonOrAntidote = false;
        public int insightStat = 30;

        [Header("Betrayal, Apostate & Anti-Abuse Guardrails")]
        [Range(1, 4)]
        public int currentSeasonWeek = 1; // Weeks 1-2 Betrayal Open; Weeks 3-4 LOCKED!
        public bool isUnderdogRivalFaction = true; // Grants 50% transfer discount!
        public bool isSittingFactionLeader = false;
        public bool isApostate = false;
        public int apostateDaysRemaining = 0;
        public int transferCooldownDays = 0;

        // Active Organization Trial Tracking
        public OrganizationId activeTrialOrg { get; private set; } = OrganizationId.None;
        public bool isEscapeGauntletActive { get; private set; }
        public FactionId pendingBetrayalTargetFaction { get; private set; } = FactionId.Unaffiliated;
        public string activeTrialObjectiveText { get; private set; } = string.Empty;

        // Specific Trial Progress Counters
        private int _trialParryCount;
        private int _trialEvadeCount;
        private bool _trialDroppedBelow30Hp;
        private bool _trialTookDamage;
        private float _trialSurvivalTimer;
        private int _zhugeNodesActivated;
        private readonly List<GameObject> _zhugePuzzleNodes = new List<GameObject>();

        public OrgKitDefinition CurrentKit => OrganizationCatalog.Get(currentOrg);
        public bool IsOrgTrialOrGauntletRunning => activeTrialOrg != OrganizationId.None || isEscapeGauntletActive;

        public event Action OnOrgStateChanged;
        public event Action<string> OnOrgLog;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            if (verticalState != null)
            {
                verticalState.OnFactionJoined += fac =>
                {
                    if (currentOrg == OrganizationId.None)
                        orgRankTitle = fac == FactionId.OrthodoxAlliance ? "Alliance Initiate" : "Cult Initiate";
                    OnOrgStateChanged?.Invoke();
                };
            }
        }

        private void Update()
        {
            if (activeTrialOrg == OrganizationId.Zhuge && _zhugePuzzleNodes.Count > 0 && hero != null)
            {
                UpdateZhugeFormationPuzzle();
            }

            if ((activeTrialOrg == OrganizationId.Wudang || activeTrialOrg == OrganizationId.Shaolin || activeTrialOrg == OrganizationId.Nether) && _trialSurvivalTimer > 0f)
            {
                _trialSurvivalTimer -= Time.deltaTime;
                activeTrialObjectiveText = $"{OrganizationCatalog.Get(activeTrialOrg).displayName} Trial: Endure {Mathf.CeilToInt(_trialSurvivalTimer)}s!";
                if (_trialSurvivalTimer <= 0f)
                {
                    CompleteOrgEntryTrialVictory(activeTrialOrg);
                }
            }
        }

        // --- Swap Shared-Rig Visuals, Animations & VFX Immediately Upon Joining Any of the 11 Orgs! ---
        public void ApplyOrganizationVisualKit(OrganizationId orgId)
        {
            currentOrg = orgId;
            if (hero == null || hero.visualRig == null) return;

            int idx = (int)orgId - 1;
            if (idx >= 0 && idx < 11)
            {
                var kit = OrganizationCatalog.Get(orgId);
                if (orgAnimControllers[idx] != null && hero.visualRig.animator != null)
                {
                    hero.visualRig.animator.runtimeAnimatorController = orgAnimControllers[idx];
                    hero.visualRig.PlayState("Idle");
                }
                if (orgLitMaterials[idx] != null && hero.visualRig.litSpriteRenderers != null)
                {
                    foreach (var sr in hero.visualRig.litSpriteRenderers)
                        if (sr != null && sr != hero.visualRig.contactShadowRenderer && sr != hero.visualRig.qiAuraRingRenderer)
                            sr.sharedMaterial = orgLitMaterials[idx];
                }
                hero.visualRig.SetRealmAura(new Color(kit.vfxPrimary.r, kit.vfxPrimary.g, kit.vfxPrimary.b, 0.45f), true);
                orgRankTitle = kit.faction == FactionId.OrthodoxAlliance ? "Outer Disciple" : "Hall Initiate";
                hero.RefreshStatsFromCultivation(true);
            }
            else
            {
                if (defaultHeroController != null && hero.visualRig.animator != null)
                    hero.visualRig.animator.runtimeAnimatorController = defaultHeroController;
                orgRankTitle = "Unaffiliated";
            }

            OnOrgStateChanged?.Invoke();
        }

        public Sprite GetOrgCrest(OrganizationId id)
        {
            int idx = (int)id - 1;
            return (idx >= 0 && idx < orgCrestSprites.Length) ? orgCrestSprites[idx] : null;
        }

        public Sprite GetOrgSkillIcon(OrganizationId id, int slot)
        {
            int idx = (int)id - 1;
            if (idx < 0 || idx >= 11) return null;
            return slot == 1 ? orgSkill1Icons[idx] : orgSkill2Icons[idx];
        }

        // --- LAUNCH ANY OF THE 11 THEMATIC ENTRY TRIALS ---
        public bool TryStartOrganizationEntryTrial(OrganizationId targetOrg)
        {
            var kit = OrganizationCatalog.Get(targetOrg);
            if (kit == null || verticalState == null || encounter == null) return false;

            if (verticalState.currentFaction != kit.faction)
            {
                string needed = kit.faction == FactionId.OrthodoxAlliance ? "Orthodox Alliance (Jeongpa)" : "Heavenly Demon Cult (Ma-Gyo)";
                OnOrgLog?.Invoke($"Must belong to {needed} before attempting {kit.displayName}'s trial!");
                return false;
            }
            if (currentOrg != OrganizationId.None)
            {
                OnOrgLog?.Invoke("Already a member of an organization! Use Sect Transfer (Severance Edict) first.");
                return false;
            }
            if (IsOrgTrialOrGauntletRunning || encounter.IsTrialActive)
            {
                OnOrgLog?.Invoke("Finish the active trial first!");
                return false;
            }

            // Special instant craft/collect checks per Master Plan
            if (targetOrg == OrganizationId.Tang && !hasBrewedPoisonOrAntidote)
            {
                if (verticalState.herbDewLotus >= 2)
                {
                    verticalState.herbDewLotus -= 2;
                    hasBrewedPoisonOrAntidote = true;
                    OnOrgLog?.Invoke("Brewed Basic Antidote / Poison Vial via Alchemy for Tang Clan entry!");
                }
                else
                {
                    OnOrgLog?.Invoke("Tang Clan requires brewing a Basic Antidote/Poison Vial (2 Dew Lotus).");
                    return false;
                }
            }

            activeTrialOrg = targetOrg;
            _trialParryCount = 0;
            _trialEvadeCount = 0;
            _trialDroppedBelow30Hp = false;
            _trialTookDamage = false;
            _trialSurvivalTimer = 0f;

            if (targetOrg == OrganizationId.Zhuge)
            {
                StartZhugeFormationArrayPuzzle();
                return true;
            }

            float timeLimit = 60f;
            float hpMult = 1.65f;
            if (targetOrg == OrganizationId.MountHua) { timeLimit = 45f; hpMult = 1.45f; activeTrialObjectiveText = "Mount Hua Speed Trial: Defeat foe before incense burns out (45s)!"; }
            else if (targetOrg == OrganizationId.Namgung) { activeTrialObjectiveText = "Namgung Sword Intent Duel: Land 3 Timed Parries (0/3) OR defeat master!"; }
            else if (targetOrg == OrganizationId.Wudang) { _trialSurvivalTimer = 25f; hpMult = 2.6f; activeTrialObjectiveText = "Wudang Counter-Stance: Endure 25s!"; }
            else if (targetOrg == OrganizationId.Shaolin) { _trialSurvivalTimer = 30f; hpMult = 2.8f; activeTrialObjectiveText = "Shaolin Iron-Staff Monk: Endure 30s!"; }
            else if (targetOrg == OrganizationId.Blood) { activeTrialObjectiveText = "Blood Demon Hall: Drop below 30% HP then win duel!"; }
            else if (targetOrg == OrganizationId.Shadow) { activeTrialObjectiveText = "Shadow Demon Hall: Manually evade 5 telegraphed strikes (0/5) without taking damage!"; }
            else if (targetOrg == OrganizationId.Asura) { activeTrialObjectiveText = "Asura Demon Hall: Break enemy Guard Gauge in brute-force duel!"; }
            else if (targetOrg == OrganizationId.Nether) { _trialSurvivalTimer = 30f; hpMult = 2.4f; activeTrialObjectiveText = "Nether Demon Hall: Survive 30s Qi Deviation Trial!"; }
            else { activeTrialObjectiveText = $"{kit.displayName} Initiation Duel: Defeat the Sect Examiner!"; }

            encounter.StartCustomOrgOrGauntletDuel(kit.displayName + " Examiner", timeLimit, hpMult, 1.05f, OnOrgTrialDuelEnded);
            OnOrgLog?.Invoke(activeTrialObjectiveText);
            OnOrgStateChanged?.Invoke();
            return true;
        }

        // --- Zhuge Clan Interactive 2.5D Formation Array Positioning Puzzle! ---
        private void StartZhugeFormationArrayPuzzle()
        {
            ClearZhugeNodes();
            _zhugeNodesActivated = 0;
            activeTrialObjectiveText = "Zhuge Formation Puzzle: Drag Floating Joystick onto illuminated Bagua Nodes (0/4)!";
            Vector3[] coords = { new Vector3(-3.2f, 0f, 1.8f), new Vector3(3.2f, 0f, 1.8f), new Vector3(3.2f, 0f, -1.8f), new Vector3(-3.2f, 0f, -1.8f) };
            for (int i = 0; i < coords.Length; i++)
            {
                var node = new GameObject($"ZhugeBaguaNode_{i}");
                node.transform.position = new Vector3(coords[i].x, 0.06f, coords[i].z);
                node.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                node.transform.localScale = Vector3.one * 0.65f;
                var sr = node.AddComponent<SpriteRenderer>();
                sr.sprite = zoneBaguaArraySprite;
                sr.sortingOrder = 5;
                sr.color = (i == 0) ? new Color(0.45f, 1f, 0.92f, 1f) : new Color(0.45f, 0.55f, 0.55f, 0.4f);
                _zhugePuzzleNodes.Add(node);
            }
            MurimVfxAndAudioManager.Instance?.PlaySfx(sfxBaguaArray, 0.9f);
            OnOrgLog?.Invoke(activeTrialObjectiveText);
            OnOrgStateChanged?.Invoke();
        }

        private void UpdateZhugeFormationPuzzle()
        {
            if (_zhugeNodesActivated >= _zhugePuzzleNodes.Count) return;
            var target = _zhugePuzzleNodes[_zhugeNodesActivated];
            if (target == null) return;
            target.transform.Rotate(0f, 0f, 45f * Time.deltaTime, Space.Self);

            float dist = Vector2.Distance(new Vector2(hero.transform.position.x, hero.transform.position.z), new Vector2(target.transform.position.x, target.transform.position.z));
            if (dist <= 1.25f)
            {
                target.GetComponent<SpriteRenderer>().color = new Color(1f, 0.85f, 0.32f, 1f);
                _zhugeNodesActivated++;
                MurimVfxAndAudioManager.Instance?.PlaySfx(sfxBaguaArray, 0.85f);
                MurimVfxAndAudioManager.Instance?.SpawnFloatingText(target.transform.position, $"NODE {_zhugeNodesActivated}/4 ALIGNED!", new Color(0.42f, 0.96f, 0.88f), 28);

                if (_zhugeNodesActivated < _zhugePuzzleNodes.Count)
                {
                    _zhugePuzzleNodes[_zhugeNodesActivated].GetComponent<SpriteRenderer>().color = new Color(0.45f, 1f, 0.92f, 1f);
                    activeTrialObjectiveText = $"Zhuge Formation Puzzle: Align Bagua Nodes ({_zhugeNodesActivated}/4)!";
                }
                else
                {
                    ClearZhugeNodes();
                    CompleteOrgEntryTrialVictory(OrganizationId.Zhuge);
                }
            }
        }

        private void ClearZhugeNodes()
        {
            foreach (var n in _zhugePuzzleNodes) if (n != null) Destroy(n);
            _zhugePuzzleNodes.Clear();
        }

        // Combat Hooks from HeroController & EnemyController during Org Entry Trials
        public void NotifyTrialParry()
        {
            if (activeTrialOrg != OrganizationId.Namgung) return;
            _trialParryCount++;
            activeTrialObjectiveText = $"Namgung Sword Intent: Timed Parries {_trialParryCount}/3!";
            if (_trialParryCount >= 3) CompleteOrgEntryTrialVictory(OrganizationId.Namgung);
        }

        public void NotifyTrialManualEvade()
        {
            if (activeTrialOrg != OrganizationId.Shadow || _trialTookDamage) return;
            _trialEvadeCount++;
            activeTrialObjectiveText = $"Shadow Demon Hall: Untouched Evades {_trialEvadeCount}/5!";
            if (_trialEvadeCount >= 5) CompleteOrgEntryTrialVictory(OrganizationId.Shadow);
        }

        public void NotifyTrialHeroDamaged(float currentHpRatio)
        {
            if (activeTrialOrg == OrganizationId.Shadow) _trialTookDamage = true;
            if (activeTrialOrg == OrganizationId.Blood && currentHpRatio <= 0.30f) _trialDroppedBelow30Hp = true;
        }

        public void NotifyTrialBossGuardBroken()
        {
            if (activeTrialOrg != OrganizationId.Asura) return;
            CompleteOrgEntryTrialVictory(OrganizationId.Asura);
        }

        private void OnOrgTrialDuelEnded(bool won)
        {
            if (activeTrialOrg == OrganizationId.None) return;
            var org = activeTrialOrg;
            if (won)
            {
                if (org == OrganizationId.Blood && !_trialDroppedBelow30Hp)
                {
                    OnOrgLog?.Invoke("Blood Demon Hall Trial: You won, but never dropped below 30% HP! (In prototype, Blood Hall accepts fierce victory too — welcoming initiate!)");
                }
                CompleteOrgEntryTrialVictory(org);
            }
            else
            {
                activeTrialOrg = OrganizationId.None;
                activeTrialObjectiveText = string.Empty;
                OnOrgLog?.Invoke($"{OrganizationCatalog.Get(org).displayName} entry trial failed. Strengthen your build and retry!");
                OnOrgStateChanged?.Invoke();
            }
        }

        private void CompleteOrgEntryTrialVictory(OrganizationId org)
        {
            activeTrialOrg = OrganizationId.None;
            activeTrialObjectiveText = string.Empty;
            _trialSurvivalTimer = 0f;
            encounter?.AbortCustomTrialCleanly();

            ApplyOrganizationVisualKit(org);
            var kit = OrganizationCatalog.Get(org);
            MurimVfxAndAudioManager.Instance?.PlaySfx(MurimVfxAndAudioManager.Instance.sfxFactionSworn, 0.95f);
            MurimVfxAndAudioManager.Instance?.SpawnBreakthroughBurst(hero.transform.position, kit.vfxPrimary);
            OnOrgLog?.Invoke($"INITIATION PASSED! Joined {kit.displayName} — Passive [{kit.passiveName}] & Skills [{kit.skill1Name}, {kit.skill2Name}] unlocked!");
            OnOrgStateChanged?.Invoke();
        }

        // --- SECT TRANSFER (SAME FACTION — SEVERANCE EDICT) ---
        public bool TrySectTransferRelease()
        {
            if (currentOrg == OrganizationId.None) { OnOrgLog?.Invoke("You are not currently in an organization."); return false; }
            if (transferCooldownDays > 0) { OnOrgLog?.Invoke($"Sect Transfer on cooldown ({transferCooldownDays}d remaining)."); return false; }

            if (clanMerit >= 5000) clanMerit -= 5000;
            else if (cultivation != null && cultivation.boundJade >= 800) cultivation.boundJade -= 800;
            else { OnOrgLog?.Invoke("Severance Edict requires 5,000 Clan Merit or 800 Jade."); return false; }

            string oldName = CurrentKit != null ? CurrentKit.displayName : "former sect";
            ApplyOrganizationVisualKit(OrganizationId.None);
            transferCooldownDays = 10; // 7-14 day Master Plan range
            OnOrgLog?.Invoke($"Formal Severance Edict granted by {oldName}. Realm, Gear, VIP & Gacha Manuals 100% preserved! Choose a new sect trial.");
            OnOrgStateChanged?.Invoke();
            return true;
        }

        // --- FACTION BETRAYAL (CROSS-FACTION — 2.5D ESCAPE GAUNTLET + ANTI-ABUSE GUARDRAILS!) ---
        public bool TryInitiateFactionBetrayal()
        {
            if (verticalState == null || verticalState.currentFaction == FactionId.Unaffiliated)
            {
                OnOrgLog?.Invoke("Swear into a Faction first before betraying!");
                return false;
            }
            // Anti-Abuse Guardrail 1: Locked during War Week (Week 3) & Resolution Week (Week 4)!
            if (currentSeasonWeek >= 3)
            {
                OnOrgLog?.Invoke($"BETRAYAL BLOCKED: Cross-faction betrayal is LOCKED during Season Week {currentSeasonWeek} (War/Resolution Week)!");
                return false;
            }
            // Anti-Abuse Guardrail 2: Sitting Leaders must abdicate first!
            if (isSittingFactionLeader)
            {
                OnOrgLog?.Invoke("BETRAYAL BLOCKED: Sitting Alliance Leader / Clan Master / Demon Lord must abdicate first!");
                return false;
            }
            if (transferCooldownDays > 0)
            {
                OnOrgLog?.Invoke($"Faction Betrayal on cooldown ({transferCooldownDays}d remaining).");
                return false;
            }

            // Anti-Abuse Guardrail 3: Underdog faction discount (50% off Apostate's Blood Oath!)
            long cost = isUnderdogRivalFaction ? 1200 : 2400;
            if (cultivation == null || (cultivation.boundJade + (backend != null ? backend.marketJade : 0)) < cost)
            {
                OnOrgLog?.Invoke($"Apostate's Blood Oath requires {cost} Jade{(isUnderdogRivalFaction ? " (50% Underdog Discount)" : "")}.");
                return false;
            }

            long fromBound = Math.Min(cultivation.boundJade, cost);
            cultivation.boundJade -= fromBound;
            if (backend != null && cost - fromBound > 0) backend.marketJade -= (cost - fromBound);

            pendingBetrayalTargetFaction = verticalState.currentFaction == FactionId.OrthodoxAlliance
                ? FactionId.HeavenlyDemonCult
                : FactionId.OrthodoxAlliance;

            isEscapeGauntletActive = true;
            activeTrialObjectiveText = "ESCAPE GAUNTLET: Defeat your former sect's Enforcers to defect!";

            MurimVfxAndAudioManager.Instance?.PlaySfx(sfxBetrayalAlarm, 0.95f);
            encounter.StartCustomOrgOrGauntletDuel("Former Sect Enforcer Captain", 90f, 1.85f, 1.10f, OnEscapeGauntletEnded);
            OnOrgLog?.Invoke("BETRAYAL DECLARED! Fight through the 2.5D Escape Gauntlet against former sect Enforcers!");
            OnOrgStateChanged?.Invoke();
            return true;
        }

        private void OnEscapeGauntletEnded(bool won)
        {
            isEscapeGauntletActive = false;
            activeTrialObjectiveText = string.Empty;

            if (won)
            {
                // Paid Progress Protection: Realm, Qi, Meridians, Gear, VIP, Gacha Manuals 100% PRESERVED!
                // Only Org Rank resets & old starter skills lock until new org trial passed.
                ApplyOrganizationVisualKit(OrganizationId.None);
                verticalState.currentFaction = pendingBetrayalTargetFaction;
                isApostate = true;
                apostateDaysRemaining = 5; // 3-7 day Oathbreaker Bounty!
                transferCooldownDays = 30; // 30-day Betrayal cooldown!

                // Unlock rival half of Heaven Usurping Investigation Board while keeping old clues!
                if (verticalState.investigationClues.Count > 2) verticalState.investigationClues[2].unlocked = true;

                // IMMEDIATE Faction-Reactive UI Theme flip (Jade & Gold <-> Obsidian & Crimson)!
                themeManager?.ApplyFactionTheme(pendingBetrayalTargetFaction);
                hero?.RefreshStatsFromCultivation(true);
                MurimVfxAndAudioManager.Instance?.PlaySfx(MurimVfxAndAudioManager.Instance.sfxFactionSworn, 1.0f);

                string targetName = pendingBetrayalTargetFaction == FactionId.OrthodoxAlliance ? "Orthodox Alliance (Jeongpa)" : "Heavenly Demon Cult (Ma-Gyo)";
                OnOrgLog?.Invoke($"ESCAPE GAUNTLET CLEARED! Defected to {targetName}! [APOSTATE] title active (5d). All Realm/VIP/Gacha progress 100% protected!");
            }
            else
            {
                OnOrgLog?.Invoke("Escape Gauntlet failed — former sect Enforcers drove you back!");
            }

            pendingBetrayalTargetFaction = FactionId.Unaffiliated;
            OnOrgStateChanged?.Invoke();
        }

        public void SpawnZoneVfx(GroundZoneKind kind, Vector3 pos, float radius, float dur, float dps)
        {
            Sprite sp = kind == GroundZoneKind.TangVenomMist ? zoneVenomMistSprite
                : (kind == GroundZoneKind.ZhugeEightTrigrams ? zoneBaguaArraySprite : zoneNetherCurseSprite);
            AudioClip clip = kind == GroundZoneKind.TangVenomMist ? sfxVenomMist : sfxBaguaArray;
            MurimVfxAndAudioManager.Instance?.PlaySfx(clip, 0.85f);

            var go = new GameObject("GroundZone_" + kind);
            var z = go.AddComponent<GroundZoneEffect>();
            z.Initialize(kind, pos, radius, dur, dps, sp, hero, encounter);
        }
    }
}
