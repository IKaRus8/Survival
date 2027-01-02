using Logic.Interfaces.Unity;
using Logic.Interfaces.Unity.Enemy;
using Logic.Interfaces.Unity.Player;
using Logic.Interfaces.Unity.Projectiles;

namespace Features.Combat.Interfaces
{
    /// <summary>Применяет урон и лечение к актуальным участникам боя текущей сцены.</summary>
    public interface ICombat
    {
        /// <summary>Применяет урон от снаряда после снятия его выдачи с учёта, внутри обработки контакта.</summary>
        /// <returns>Принято ли попадание для живой регистрации врага.</returns>
        bool TryHit(IProjectile shot, IEnemy target);

        /// <summary>Проверяет активацию атакующего врага и цель и применяет урон одной операцией.</summary>
        /// <returns>Принят ли удар по текущему герою или защищаемому объекту этой сцены.</returns>
        bool TryApplyDamage(IEnemy source, long sourceActivation, IDamageable target, float damage);

        /// <summary>Лечит текущего живого героя этой сцены.</summary>
        /// <returns>Принят ли запрос лечения.</returns>
        bool TryHeal(IHero target, float amount);
    }
}
