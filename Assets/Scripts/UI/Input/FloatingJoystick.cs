using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace UI.Input
{
    /// <summary>Экранный джойстик, который захватывает одно нажатие до отпускания или сброса.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class FloatingJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform _background;
        [SerializeField] private RectTransform _handle;

        private int? _pointerId;
        private PointerEventData.InputButton _pointerButton;
        private Camera _pressCamera;
        private InputDevice _pointerDevice;

        /// <summary>Текущее направление в локальных осях джойстика с длиной от нуля до единицы.</summary>
        public Vector2 Direction { get; private set; }

        private void OnEnable()
        {
            ResetInput();
            InputSystem.onDeviceChange += OnDeviceChange;
        }

        /// <summary>Показывает джойстик в точке первого нажатия.</summary>
        public void OnPointerDown(PointerEventData eventData)
        {
            if (_pointerId.HasValue || !isActiveAndEnabled)
                return;

            var pressCamera = eventData.pressEventCamera;
            if (!RectTransformUtility.ScreenPointToWorldPointInRectangle(
                    (RectTransform)transform, eventData.position, pressCamera, out var worldPosition))
                return;

            _pointerId = eventData.pointerId;
            _pointerButton = eventData.button;
            _pressCamera = pressCamera;
            _pointerDevice = (eventData as ExtendedPointerEventData)?.device;
            _background.position = worldPosition;
            _background.gameObject.SetActive(true);
        }

        /// <summary>Перемещает ручку в пределах радиуса для указателя, захватившего джойстик.</summary>
        public void OnDrag(PointerEventData eventData)
        {
            if (!OwnsPointer(eventData) || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _background, eventData.position, _pressCamera, out var localPosition))
                return;

            var rect = _background.rect;
            var radius = Mathf.Min(rect.width, rect.height) * 0.5f;
            Direction = radius > 0f
                ? Vector2.ClampMagnitude((localPosition - rect.center) / radius, 1f)
                : Vector2.zero;
            _handle.anchoredPosition = Direction * radius;
        }

        /// <summary>Сбрасывает джойстик при отпускании захваченного указателя.</summary>
        public void OnPointerUp(PointerEventData eventData)
        {
            if (OwnsPointer(eventData))
                ResetInput();
        }

        private bool OwnsPointer(PointerEventData eventData) =>
            _pointerId == eventData.pointerId && _pointerButton == eventData.button;

        private void OnDisable()
        {
            InputSystem.onDeviceChange -= OnDeviceChange;
            ResetInput();
        }

        private void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (_pointerDevice == device
                && change is InputDeviceChange.Removed or InputDeviceChange.Disconnected or InputDeviceChange.Disabled)
                ResetInput();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
                ResetInput();
        }

        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused)
                ResetInput();
        }

        private void ResetInput()
        {
            _pointerId = null;
            _pointerButton = default;
            _pressCamera = null;
            _pointerDevice = null;
            Direction = Vector2.zero;
            if (_handle != null)
                _handle.anchoredPosition = Vector2.zero;
            if (_background != null)
                _background.gameObject.SetActive(false);
        }
    }
}
