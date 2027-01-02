using Data.Models.Attack;
using UnityEngine;

namespace Logic.Unity.Projectiles
{
    public class Projectile : MonoBehaviour
    {
        private Vector3 _direction;
        private float _maxLifeTime;
        
        public float Damage { get; private set; }
        public float Speed { get; private set; }
        public Vector3 Position => transform.position;
        public string DestroyVfxId { get; private set; }

        private void OnDisable()
        {
            _direction = Vector3.zero;
            _maxLifeTime = 0f;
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
            _maxLifeTime = attackModel.ProjectileLifeTime;
            transform.position = startPosition;
            _direction = direction;
        }

        private void Update()
        {
            transform.position += _direction * (Speed * Time.deltaTime);
        }
    }
}
