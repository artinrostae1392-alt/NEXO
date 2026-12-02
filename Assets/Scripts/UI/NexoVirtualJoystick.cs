using UnityEngine;
using UnityEngine.EventSystems;
using System;

namespace Nexo.UI
{
    public sealed class NexoVirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform background;
        [SerializeField] private RectTransform handle;
        [SerializeField, Range(0.2f, 1f)] private float handleRange = 0.65f;
        public Action<Vector2> Changed;
        private Vector2 value;

        public void Configure(RectTransform baseRect, RectTransform knob) { background = baseRect; handle = knob; }
        public void OnPointerDown(PointerEventData eventData) => UpdateValue(eventData);
        public void OnDrag(PointerEventData eventData) => UpdateValue(eventData);
        public void OnPointerUp(PointerEventData eventData)
        {
            value = Vector2.zero;
            if (handle != null) handle.anchoredPosition = Vector2.zero;
            Changed?.Invoke(value);
        }

        private void UpdateValue(PointerEventData eventData)
        {
            if (background == null || handle == null) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(background, eventData.position, eventData.pressEventCamera, out Vector2 local)) return;
            Vector2 half = background.rect.size * 0.5f;
            float radius = Mathf.Min(half.x, half.y) * handleRange;
            value = Vector2.ClampMagnitude(new Vector2(local.x / Mathf.Max(1f, radius), local.y / Mathf.Max(1f, radius)), 1f);
            handle.anchoredPosition = value * radius;
            Changed?.Invoke(value);
        }
    }
}