using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Data.Interfaces.Constants;
using Data.Interfaces.Models;
using Data.Interfaces.Models.Attack;
using DG.Tweening;
using Logic.Interfaces.Unity.Player;
using Logic.Services.Level.Attack;
using Utilities;
using UnityEngine;

namespace Logic.Unity.Player
{
    public class Hero : MonoBehaviour, IHero
    {
        private const float RotateDuration = 0.2f;
        
        private static readonly int _attack = Animator.StringToHash("attack");
        private static readonly int _move = Animator.StringToHash("move");
        private static readonly int _die = Animator.StringToHash("die");

        [SerializeField, RequiredReference]
        private Transform _weaponShootPoint;
        [SerializeField, RequiredReference]
        private Animator _animator;
        
        private float _currentHealth;
        private bool _deathReported;
        private Transform _transform;
        private AttackProcessView _attackProcessView;
        private Tween _currentRotationTween;
        private CancellationToken _destroyCancellationToken;

        public string Id => Model?.Id ?? Constants.Hero.Id.SimpleHero;
        public float Speed => Model.Speed;
        public float Health => _currentHealth;
        public Transform Transform => _transform;
        public Vector3 Position => _transform.position;
        public Transform WeaponShootPoint => _weaponShootPoint;
        public IHeroModel Model { get; private set; }
        public IAttackModel HeroAttackModel { get; private set; }
        public bool IsDead => _currentHealth <= 0f;

        /// <inheritdoc/>
        public event Action LethalDamageTaken;

        private void Awake()
        {
            _transform = transform;
            _destroyCancellationToken = destroyCancellationToken;
        }

        private void OnDestroy()
        {
            _currentRotationTween?.Kill();
        }

        public void Initialize(IHeroModel model, IAttackModel attackModel)
        {
            Model = model;
            HeroAttackModel = attackModel;

            _currentHealth = Model.Health;
            _deathReported = false;
            
            _attackProcessView = new AttackProcessView(attackModel.AttackDelay);
        }

        public void Move(Vector3 direction)
        {
            if (direction == Vector3.zero)
            {
                _animator.SetBool(_move, false);
                
                return;
            }
            
            _animator.SetBool(_move, true);
            
            var newPosition = transform.position + (direction * Speed * Time.deltaTime);
            
            MoveTo(newPosition);
        }

        public void Rotate(Vector3 direction)
        {
            if (direction == Vector3.zero)
            {
                return;
            }
            
            // Останавливаем текущую анимацию вращения, если она есть
            _currentRotationTween?.Kill();

            // Нормализуем направление, чтобы избежать проблем с масштабами вектора
            //direction.y = 0; // Игнорируем вертикальный компонент
            direction.Normalize();

            // Вычисляем целевой угол поворота
            var rotationAngle = Vector3.SignedAngle(Vector3.forward, direction, Vector3.up);
            var targetRotation = Quaternion.Euler(0f, rotationAngle, 0f);
    
            // Запускаем плавный поворот
            _currentRotationTween = _transform.DORotateQuaternion(targetRotation, RotateDuration);
        }

        public virtual async UniTask AttackPrepare()
        {
            _destroyCancellationToken.ThrowIfCancellationRequested();
            _animator.SetTrigger(_attack);
    
            // Задержка перед запуском снаряда
            await UniTask.Delay(200, cancellationToken: _destroyCancellationToken);
        }

        public virtual async UniTask Attack()
        {
            // Задержка для завершения атаки
            await UniTask.Delay(HeroAttackModel.AttackDelay, cancellationToken: _destroyCancellationToken);
            _destroyCancellationToken.ThrowIfCancellationRequested();
            
            _animator.ResetTrigger(_attack);
        }

        public async UniTask Die()
        {
            _currentHealth = 0;
            
            _animator.ResetTrigger(_attack);
            _animator.SetTrigger(_die);
            
            await UniTask.Delay(Constants.Hero.DeathAnimationMilliseconds);
        }

        public void TakeDamage(float damage)
        {
            var wasAlive = _currentHealth > 0f;
            _currentHealth -= damage;
            if (!_deathReported && wasAlive && IsDead)
            {
                _deathReported = true;
                LethalDamageTaken?.Invoke();
            }
        }

        public void Heal(float healAmount)
        {
            var newHealth = _currentHealth + healAmount;

            _currentHealth = Mathf.Min(newHealth, Model.Health);
        }

        public void CancelAttack()
        {
            _attackProcessView.CancelAttack();
        }

        private void MoveTo(Vector3 newPosition)
        {
            _transform.position = newPosition;
        }
    }
}
