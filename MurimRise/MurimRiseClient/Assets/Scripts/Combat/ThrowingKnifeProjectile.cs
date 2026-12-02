using UnityEngine;

namespace MurimRise.Combat
{
    /// <summary>
    /// Ranged jade-venom throwing knife projectile launched by the Shadow-Poison Bandit Knife-Thrower.
    /// Can be manually dodged with the Floating Joystick / Dash (Perfect Dodge!) or deflected with Timed Parry!
    /// </summary>
    public class ThrowingKnifeProjectile : MonoBehaviour
    {
        private EnemyController _owner;
        private HeroController _target;
        private Vector3 _velocity;
        private float _damage;
        private float _lifetime = 2.6f;

        public void Launch(EnemyController owner, HeroController target, Vector3 startPos, Vector3 dir, float speed, float damage, Sprite knifeSprite)
        {
            _owner = owner;
            _target = target;
            _damage = damage;
            transform.position = startPos + Vector3.up * 0.95f;
            _velocity = new Vector3(dir.x, 0f, dir.z).normalized * speed;

            float angle = Mathf.Atan2(dir.z, dir.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(22f, 0f, angle * 0.25f);
            transform.localScale = new Vector3(dir.x >= 0f ? 0.65f : -0.65f, 0.65f, 1f);

            var sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = knifeSprite;
            sr.sortingOrder = 28;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _lifetime -= dt;
            if (_lifetime <= 0f) { Destroy(gameObject); return; }

            transform.position += _velocity * dt;

            if (_target != null)
            {
                Vector3 a = new Vector3(transform.position.x, 0f, transform.position.z);
                Vector3 b = new Vector3(_target.transform.position.x, 0f, _target.transform.position.z);
                if (Vector3.Distance(a, b) <= 0.72f)
                {
                    _target.ReceiveIncomingAttack(_owner, _damage, false);
                    Destroy(gameObject);
                }
            }
        }
    }
}
