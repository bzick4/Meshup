using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace GenreMashup.SnakeSurvivor
{
    public sealed class SurvivorSwipe : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public Action<SnakeDirection> Steer;
        private Vector2 _origin;

        public void OnBeginDrag(PointerEventData data) => _origin = data.pressPosition;
        public void OnDrag(PointerEventData data) { }
        public void OnEndDrag(PointerEventData data)
        {
            var delta = data.position - _origin;
            if (delta.magnitude < Mathf.Max(20, Screen.height * .025f)) return;
            Steer?.Invoke(Mathf.Abs(delta.x) >= Mathf.Abs(delta.y)
                ? delta.x > 0 ? SnakeDirection.Right : SnakeDirection.Left
                : delta.y > 0 ? SnakeDirection.Up : SnakeDirection.Down);
        }
    }
}
