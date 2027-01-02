using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Core.ResourceLoader.Interfaces;
using Cysharp.Threading.Tasks;
using Logic.Interfaces.Services.Level;
using Logic.Interfaces.Unity;
using Logic.Unity.Grid;
using UnityEngine;
using Utilities.Extensions;
using Zenject;

namespace Logic.Services.Level.Survival.Grid
{
    public class GridSystem : IGridSystem, IInitializable, IDisposable
    {
        private const string GridPlaneKey = "grid_plane";
        private const float Offset = 5f;
        private const int GridSize = 10;
        private const int HalfGridSize = GridSize / 2;
        private const float ViewDistance = HalfGridSize * Offset;

        private readonly LevelPrefabCache _prefabs;
        private readonly ILevelSceneObjectContainer _sceneObjects;
        private readonly IInstantiator _instantiator;
        private readonly CancellationToken _sceneCancellation;
        private readonly List<IGridElement> _grid = new();

        private Vector3 _centerPosition;
        private Vector3 _requestedCenter;
        private bool _building;
        private bool _disposed;

        public IReadOnlyCollection<IGridElement> Grid => _grid;

        public GridSystem(
            LevelPrefabCache prefabs,
            ILevelSceneObjectContainer sceneObjects,
            IInstantiator instantiator,
            ILifetime sceneLifetime)
        {
            _prefabs = prefabs;
            _sceneObjects = sceneObjects;
            _instantiator = instantiator;
            _sceneCancellation = sceneLifetime.CancellationToken;
        }

        void IInitializable.Initialize() => EnsureGrid();

        public IGridElement GetRandomGridPlaneWithOutHero()
        {
            EnsureGrid();
            return _prefabs.IsCurrent ? _grid.Shake().FirstOrDefault(g => g.Position != _centerPosition) : null;
        }

        public void ReplaceGridAround(Vector3 position)
        {
            _requestedCenter = position;
            EnsureGrid();
        }

        private void EnsureGrid()
        {
            if (!_disposed && !_building && _prefabs.IsCurrent &&
                (_grid.Count == 0 || _centerPosition != _requestedCenter))
            {
                BuildGrid().Forget();
            }
        }

        private async UniTask BuildGrid()
        {
            _building = true;
            try
            {
                var prefab = await _prefabs.LoadAsync(GridPlaneKey, _sceneCancellation);
                var parent = _sceneObjects.GridParent;
                _prefabs.EnsureCanInstantiate(parent, _sceneCancellation);

                do
                {
                    _centerPosition = _requestedCenter;
                    await FillGridAround(prefab, parent);
                }
                while (!_disposed && _prefabs.IsCurrent && _centerPosition != _requestedCenter);
            }
            finally
            {
                _building = false;
            }
        }

        private async UniTask FillGridAround(GameObject prefab, Transform parent)
        {
            for (var x = 0; x < GridSize; x++)
            {
                for (var z = 0; z < GridSize; z++)
                {
                    if (_disposed)
                    {
                        return;
                    }

                    _prefabs.EnsureCanInstantiate(parent, _sceneCancellation);
                    var position = _centerPosition + new Vector3((x - HalfGridSize) * Offset, 0f, (z - HalfGridSize) * Offset);
                    if (_grid.Any(candidate => candidate.Position == position))
                    {
                        continue;
                    }

                    var element = _grid.FirstOrDefault(candidate =>
                        Vector3.Distance(_centerPosition, candidate.Position) > ViewDistance);
                    if (element != null)
                    {
                        element.SetPosition(position);
                        continue;
                    }

                    var tile = _instantiator.InstantiatePrefabForComponent<GridElement>(
                        prefab, position, prefab.transform.rotation, parent);
                    tile.SetPosition(position);
                    _grid.Add(tile);
                    await UniTask.Yield(PlayerLoopTiming.Update, _sceneCancellation);
                }
            }
        }

        public IEnumerator<IGridElement> GetEnumerator() => _grid.GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public void Dispose()
        {
            _disposed = true;
        }
    }
}
