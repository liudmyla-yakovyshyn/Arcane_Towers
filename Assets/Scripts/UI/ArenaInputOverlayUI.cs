using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ArcaneTowers.UI
{
    /// <summary>
    /// Прозора зона поверх арени у Canvas для обробки кліків і наведення через EventSystem.
    /// </summary>
    public class ArenaInputOverlayUI : MonoBehaviour, IPointerDownHandler, IPointerMoveHandler, IPointerUpHandler
    {
        public event Action<Vector2> OnArenaPointerDown;
        public event Action<Vector2> OnArenaPointerMove;
        public event Action<Vector2> OnArenaPointerUp;

        public void OnPointerDown(PointerEventData eventData)
        {
            OnArenaPointerDown?.Invoke(eventData.position);
        }

        public void OnPointerMove(PointerEventData eventData)
        {
            OnArenaPointerMove?.Invoke(eventData.position);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            OnArenaPointerUp?.Invoke(eventData.position);
        }
    }
}
