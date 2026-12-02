using System.Collections.Generic;
using UnityEngine;

namespace MurimRise.Combat
{
    public enum GroundZoneKind
    {
        TangVenomMist = 0,     // 4s, 45% ATK/s + 20% Slow
        ZhugeEightTrigrams = 1,// 6s, +20% Hero ATK inside, -15% Enemy DEF
        NetherCorruption = 2   // 5s, 60% ATK/s + Curse/Qi drain
    }

    /// <summary>
    /// Persistent 2.5D arena ground zone for Tang Clan, Zhuge Clan, and Nether Demon Hall signature skills.
    /// </summary>
    public class GroundZoneEffect : MonoBehaviour
    {
        public GroundZoneKind kind;
        public float radius = 2.6f;
        public float duration = 5f;
        public float dpsDamage = 40f;
        public HeroController ownerHero;
        public ArenaEncounterManager encounter;

        private float _lifeRemaining;
        private float _tickTimer;

        public void Initialize(GroundZoneKind zoneKind, Vector3 groundPos, float rad, float dur, float dps, Sprite zoneSprite, HeroController hero, ArenaEncounterManager enc)
        {
            kind = zoneKind;
            radius = rad;
            duration = dur;
            _lifeRemaining = dur;
            dpsDamage = dps;
            ownerHero = hero;
            encounter = enc;

            transform.position = new Vector3(groundPos.x, 0.05f, groundPos.z);
            transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            transform.localScale = Vector3.one * (radius * 0.85f);

            var sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = zoneSprite;
            sr.sortingOrder = 3;
            sr.color = new Color(1f, 1f, 1f, 0.82f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _lifeRemaining -= dt;
            transform.Rotate(0f, 0f, 24f * dt, Space.Self);

            if (_lifeRemaining <= 0f)
            {
                if (ownerHero != null && kind == GroundZoneKind.ZhugeEightTrigrams)
                    ownerHero.SetInZhugeFormationBuff(false);
                Destroy(gameObject);
                return;
            }

            if (kind == GroundZoneKind.ZhugeEightTrigrams && ownerHero != null)
            {
                bool heroInside = Vector2.Distance(new Vector2(ownerHero.transform.position.x, ownerHero.transform.position.z), new Vector2(transform.position.x, transform.position.z)) <= radius;
                ownerHero.SetInZhugeFormationBuff(heroInside);
            }

            _tickTimer -= dt;
            if (_tickTimer <= 0f)
            {
                _tickTimer = 0.5f;
                ApplyZoneTick();
            }
        }

        private void ApplyZoneTick()
        {
            if (encounter == null) return;
            var enemies = new List<EnemyController>(encounter.ActiveEnemies);
            foreach (var e in enemies)
            {
                if (e == null || e.IsDead) continue;
                float d = Vector2.Distance(new Vector2(e.transform.position.x, e.transform.position.z), new Vector2(transform.position.x, transform.position.z));
                if (d > radius) continue;

                if (kind == GroundZoneKind.TangVenomMist)
                {
                    e.ApplySlow(0.20f, 1.0f);
                    e.TakeDamage(Mathf.Max(1, Mathf.RoundToInt(dpsDamage * 0.5f)), 2f, false);
                }
                else if (kind == GroundZoneKind.ZhugeEightTrigrams)
                {
                    e.ApplyDefenseShred(0.15f, 1.2f);
                }
                else if (kind == GroundZoneKind.NetherCorruption)
                {
                    e.ApplySoulRotCurse(6.0f);
                    e.TakeDamage(Mathf.Max(1, Mathf.RoundToInt(dpsDamage * 0.5f)), 3f, false);
                }
            }
        }
    }
}
