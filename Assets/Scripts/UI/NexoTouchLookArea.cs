using UnityEngine;
using UnityEngine.EventSystems;
using System;

namespace Nexo.UI
{
    public sealed class NexoTouchLookArea : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        public Action<Vector2> LookDelta;
        private Vector2 lastPosition;

        public void OnPointerDown(PointerEventData eventData) => lastPosition = eventData.position;

        public void OnDrag(PointerEventData eventData)
        {
            Vector2 delta = eventData.position - lastPosition;
            lastPosition = eventData.position;
            LookDelta?.Invoke(delta);
        }
    }
}