using Data.Models.Attack;
using UnityEngine;

namespace Logic.Unity.Projectiles
{
    public class Projectile : MonoBehaviour
    {
        private Vector3 _direction;
        private double _expiresAt;
        
        public float Damage { get; private set; }
        public float Speed { get; private set; }
        public Vector3 Position => transform.position;
        public string DestroyVfxId { get; private set; }
        internal bool IsExpired => Time.timeAsDouble >= _expiresAt;

        private void OnDisable()
        {
            _direction = Vector3.zero;
            _expiresAt = 0d;
            Damage = 0f;
            Speed = 0f;
            DestroyVfxId = null;
        }

        internal void Initialize(
            RangeAttackModel attackModel,
            Vector3 startPosition,
            Vector3 direction)
        {
            Damage = attackModel.Damage;
            Speed = attackModel.ProjectileSpeed;
            DestroyVfxId = attackModel.DestroyVfx;
            _expiresAt = Time.timeAsDouble + attackModel.ProjectileLifeTime;
            transform.position = startPosition;
            _direction = direction;
        }

        private void Update()
        {
            if (!IsExpired)
            {
                transform.position += _direction * (Speed * Time.deltaTime);
            }
        }
    }
}
