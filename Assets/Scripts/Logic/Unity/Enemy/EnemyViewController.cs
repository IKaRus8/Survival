using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Logic.Interfaces.Unity.Enemy;
using Utilities;
using UnityEngine;

namespace Logic.Unity.Enemy
{
    public class EnemyViewController : MonoBehaviour, IEnemyViewController
    {
        private static readonly int _color05 = Shader.PropertyToID("Color_C5D962E7");

        [SerializeField, RequiredReference]
        private SkinnedMeshRenderer _meshRenderer;

        private Color _defaultColor;
        private Sequence _blinkSequence;

        private void Awake()
        {
            _defaultColor = _meshRenderer.material.GetColor(_color05);
        }

        public void Blink(Color blinkColor)
        {
            if (_blinkSequence.IsActive())
            {
                return;
            }
            
            _blinkSequence = DOTween.Sequence();
            
            _blinkSequence
                .Append(_meshRenderer.material.DOColor(blinkColor, _color05, 0.2f))
                .Append(_meshRenderer.material.DOColor(_defaultColor, _color05, 0.1f))
                .Play();
        }

        public UniTask PostAttack(float duration, CancellationToken token) => _blinkSequence.IsActive()
            ? UniTask.CompletedTask
            : UniTask.WaitForSeconds(duration, cancellationToken: token);

        private void OnDestroy()
        {
            _blinkSequence?.Kill();
        }
    }
}
