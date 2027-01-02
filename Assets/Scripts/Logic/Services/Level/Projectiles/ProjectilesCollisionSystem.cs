using System;
using Features.Combat.Interfaces;
using Logic.Interfaces.Providers.Level;
using Logic.Interfaces.Providers.Level.Projectiles;
using Logic.Interfaces.Services.Level;
using Logic.RuntimeData.Rectangles;
using R3;
using Utilities.Extensions;

namespace Logic.Services.Level.Projectiles
{
    /// <summary>Проверяет время жизни и боевые контакты выданных снарядов каждый кадр.</summary>
    public class ProjectilesCollisionSystem : IDisposable
    {
        private readonly IRectanglesProvider _rectanglesProvider;
        private readonly ICombat _combat;
        private readonly IVfxService _vfxService;
        private readonly IProjectilesProvider _projectilesProvider;
        private readonly IDisposable _updateDisposable;

        /// <summary>Подписывает проверку снарядов на обновление сцены.</summary>
        public ProjectilesCollisionSystem(
            IRectanglesProvider rectanglesProvider,
            ICombat combat,
            IVfxService vfxService,
            IProjectilesProvider projectilesProvider)
        {
            _rectanglesProvider = rectanglesProvider;
            _combat = combat;
            _vfxService = vfxService;
            _projectilesProvider = projectilesProvider;
            
            _updateDisposable = Observable.EveryUpdate().Subscribe(Check);
        }

        private void Check(Unit _)
        {
            foreach (var projectile in _projectilesProvider.ActiveProjectiles)
            {
                if (projectile.IsExpired)
                {
                    _projectilesProvider.TryFinish(projectile, null);
                    continue;
                }

                var projectilesRectangle = new ProjectileRectangle(projectile);
                
                var nearestEnemies = _rectanglesProvider.GetNearestEnemyRectangles(projectilesRectangle);

                foreach (var enemyRectangle in nearestEnemies)
                {
                    if (!projectilesRectangle.IsIntersection(enemyRectangle))
                    {
                        continue;
                    }

                    _projectilesProvider.TryFinish(projectile, hit =>
                    {
                        var vfxId = hit.DestroyVfxId;
                        var position = hit.Position;
                        if (_combat.TryHit(hit, enemyRectangle.EnemyLink))
                        {
                            _vfxService.ShowVfx(vfxId, position);
                        }
                    });
                    break;
                }
            }
        }

        /// <summary>Завершает покадровую проверку при выгрузке сцены.</summary>
        public void Dispose()
        {
            _updateDisposable?.Dispose();
        }
    }
}
