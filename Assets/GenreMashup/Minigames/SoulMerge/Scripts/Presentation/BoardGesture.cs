using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace GenreMashup.SoulMerge
{
    public sealed class BoardGesture : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public Action<Direction> Swipe;
        private Vector2 _start;
        public void OnBeginDrag(PointerEventData data) => _start = data.pressPosition;
        public void OnDrag(PointerEventData data) { }
        public void OnEndDrag(PointerEventData data)
        {
            var delta = data.position - _start;
            if (delta.magnitude < Mathf.Max(24, Screen.height * .025f)) return;
            Swipe?.Invoke(Mathf.Abs(delta.x) > Mathf.Abs(delta.y)
                ? delta.x < 0 ? Direction.Left : Direction.Right
                : delta.y < 0 ? Direction.Down : Direction.Up);
        }
    }
}
