using System.Collections.Generic;
using System.Linq;
using Core.Events.Interfaces;
using Core.ResourceLoader.Interfaces;
using Cysharp.Threading.Tasks;
using Data.Models;
using Logic.Interfaces.Providers.Level;
using Logic.Interfaces.Services;
using Logic.Services.Level.Enemy;
using UnityEngine;
using Utilities.Extensions;

namespace Logic.Services.Level
{
    public class OrbSystem
    {
        private const int MaxAttempts = 10;
        
        private readonly OrbSpawnConfig _config;
        private readonly Queue<string> _spawnAttempts;
        private readonly System.Random _random;
        private readonly IOrbSpawner _orbSpawner;

        public OrbSystem(
            IOrbSpawnConfigProvider configProvider,
            IEventBus events,
            IOrbSpawner orbSpawner,
            ILifetime lifetime)
        {
            _orbSpawner = orbSpawner;
            _config = configProvider.Config;
            _spawnAttempts = new Queue<string>();
            _random = new System.Random();

            events.Subscribe<EnemyDied>(OnEnemyDead, lifetime);
        }

        private void OnEnemyDead(EnemyDied enemy)
        {
            var orbId = ChooseOrb();
            
            RegisterSpawn(orbId);
            
            if (!orbId.IsNullOrEmpty())
            {
                Spawn(orbId, enemy.Position);
            }
        }

        private string ChooseOrb()
        {
            // Подсчитываем текущее количество успешных спавнов
            var spawnCounts = _config.OrbSpawnParameters
                .ToDictionary(p => p.Id, p => _spawnAttempts.Count(id => id == p.Id));

            foreach (var param in _config.OrbSpawnParameters.OrderByDescending(p => p.Chance))
            {
                int allowedCount = Mathf.RoundToInt(param.Chance * MaxAttempts);
                int currentCount = spawnCounts[param.Id];
                int remainingAllowed = allowedCount - currentCount;

                int remainingAttempts = MaxAttempts - _spawnAttempts.Count;
                if (remainingAttempts <= 0) remainingAttempts = MaxAttempts;

                float adjustedChance = (float)remainingAllowed / remainingAttempts;
                if (_random.NextDouble() < adjustedChance)
                {
                    return param.Id;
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
            Debug.Log($"[OrbSystem] Spawned orb: {id}");
            
            _orbSpawner.SpawnOrb(id, position).Forget();
        }
    }
}
