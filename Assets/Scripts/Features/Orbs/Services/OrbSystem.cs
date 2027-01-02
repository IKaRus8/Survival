using System.Collections.Generic;
using System.Linq;
using Core.Events.Interfaces;
using Core.ResourceLoader.Interfaces;
using Cysharp.Threading.Tasks;
using Data.Models;
using Features.Orbs.Services;
using Logic.Interfaces.Providers.Level;
using Logic.Interfaces.Services;
using Logic.Services.Level.Enemy;
using UnityEngine;
using Zenject;

namespace Logic.Services.Level
{
    public class OrbSystem
    {
        private const int MaxAttempts = 10;
        
        private readonly OrbSpawnParameters[] _parameters;
        private readonly Queue<string> _spawnAttempts;
        private readonly System.Random _random;
        private readonly IOrbSpawner _orbSpawner;
        private readonly OrbLifetime _orbLifetime;

        public OrbSystem(
            IOrbSpawnConfigProvider configProvider,
            IEventBus events,
            IOrbSpawner orbSpawner,
            ILifetime lifetime,
            [InjectOptional] OrbLifetime orbLifetime = null)
        {
            _orbSpawner = orbSpawner;
            _orbLifetime = orbLifetime;
            _parameters = configProvider.Config.OrbSpawnParameters.OrderByDescending(parameter => parameter.Chance).ToArray();
            _spawnAttempts = new Queue<string>();
            _random = new System.Random();

            var subscriptionLifetime = orbLifetime?.SubscriptionLifetime ?? lifetime;
            if (subscriptionLifetime.IsOngoing)
                events.Subscribe<EnemyDied>(OnEnemyDead, subscriptionLifetime);
        }

        private void OnEnemyDead(EnemyDied enemy)
        {
            if (_orbLifetime?.IsActive == false)
                return;

            var orbId = ChooseOrb();
            
            RegisterSpawn(orbId);
            
            if (!string.IsNullOrEmpty(orbId))
            {
                Spawn(orbId, enemy.Position);
            }
        }

        private string ChooseOrb()
        {
            int remainingAttempts = MaxAttempts - _spawnAttempts.Count;
            if (remainingAttempts == 0)
                remainingAttempts = MaxAttempts;

            foreach (var parameter in _parameters)
            {
                int allowedCount = Mathf.RoundToInt(parameter.Chance * MaxAttempts);
                int currentCount = _spawnAttempts.Count(id => id == parameter.Id);
                int remainingAllowed = allowedCount - currentCount;

                float adjustedChance = (float)remainingAllowed / remainingAttempts;
                if (_random.NextDouble() < adjustedChance)
                {
                    return parameter.Id;
                }
            }

            return string.Empty;
        }

        private void RegisterSpawn(string id)
        {
            if (_spawnAttempts.Count >= MaxAttempts)
            {
                _spawnAttempts.Clear();
            }

            _spawnAttempts.Enqueue(id);
        }

        private void Spawn(string id, Vector3 position)
        {
            Debug.Log($"[OrbSystem] Selected orb: {id}");
            
            _orbSpawner.SpawnOrb(id, position).Forget();
        }
    }
}
