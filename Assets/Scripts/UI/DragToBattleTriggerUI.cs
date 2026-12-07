using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ArcaneTowers.UI
{
    /// <summary>
    /// Дозволяє розпочати бій не лише кліком по кнопці, а й перетягуванням Бойового Медальйона
    /// вгору прямо на поле Арени (Drag-to-Battle)!
    /// </summary>
    public class DragToBattleTriggerUI : MonoBehaviour,
        IBeginDragHandler,
        IDragHandler,
        IEndDragHandler
    {
        public event Action OnLaunchBattle;

        private RectTransform _rt;
        private Vector2 _startAnchoredPos;
        private bool _dragging;

        private void Awake()
        {
            _rt = GetComponent<RectTransform>();
            if (_rt != null)
                _startAnchoredPos = _rt.anchoredPosition;
        }

        private void OnEnable()
        {
            if (_rt == null) _rt = GetComponent<RectTransform>();
            _dragging = false;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_rt == null) return;
            _startAnchoredPos = _rt.anchoredPosition;
            _dragging = true;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_dragging || _rt == null) return;
            _rt.anchoredPosition += eventData.delta;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!_dragging || _rt == null) return;
            _dragging = false;

            float draggedUp = _rt.anchoredPosition.y - _startAnchoredPos.y;
            _rt.anchoredPosition = _startAnchoredPos;

            if (draggedUp >= 65f)
            {
                OnLaunchBattle?.Invoke();
            }
        }
    }
}
