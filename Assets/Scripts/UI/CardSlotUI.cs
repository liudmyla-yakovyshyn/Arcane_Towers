using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ArcaneTowers.Data;

namespace ArcaneTowers.UI
{
    /// <summary>
    /// UI-слот карти з плавною пружинною анімацією вибору, pop-анімацією при зміні карти
    /// та підтримкою кліку й Drag & Drop через EventSystem.
    /// </summary>
    public class CardSlotUI : MonoBehaviour,
        IPointerDownHandler,
        IBeginDragHandler,
        IDragHandler,
        IEndDragHandler,
        IPointerClickHandler
    {
        [SerializeField] private int slotIndex;
        [SerializeField] private Image frameImage;
        [SerializeField] private Image iconImage;
        [SerializeField] private Image cooldownOverlay;
        [SerializeField] private Image selectionGlow;
        [SerializeField] private Text costText;
        [SerializeField] private Text nameText;

        private CardData _currentCard;
        private bool _canAfford;
        private bool _isSelected;
        private bool _isDragging;
        private float _popTimer;

        public int SlotIndex => slotIndex;
        public CardData CurrentCard => _currentCard;

        public event Action<int> OnSlotSelected;
        public event Action<int, Vector2> OnSlotDragStarted;
        public event Action<int, Vector2> OnSlotDragging;
        public event Action<int, Vector2> OnSlotDragEnded;

        public void Configure(
            int index,
            Image frame,
            Image icon,
            Image overlay,
            Image glow,
            Text cost,
            Text title)
        {
            slotIndex = index;
            frameImage = frame;
            iconImage = icon;
            cooldownOverlay = overlay;
            selectionGlow = glow;
            costText = cost;
            nameText = title;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            float targetScale = (_isSelected && _currentCard != null) ? 1.11f : 1.0f;
            if (_popTimer > 0f)
            {
                _popTimer -= dt;
                float k = 1f - Mathf.Clamp01(_popTimer / 0.22f);
                float popBoost = Mathf.Sin(k * Mathf.PI) * 0.14f;
                targetScale += popBoost;
            }

            transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * targetScale, dt * 14f);

            float targetZRot = (_isSelected && _currentCard != null)
                ? Mathf.Sin(Time.unscaledTime * 5.5f) * 2.2f
                : 0f;
            transform.localRotation = Quaternion.Lerp(transform.localRotation, Quaternion.Euler(0f, 0f, targetZRot), dt * 12f);

            if (selectionGlow != null && selectionGlow.enabled)
            {
                float alpha = 0.72f + Mathf.Sin(Time.unscaledTime * 7f) * 0.25f;
                selectionGlow.color = new Color(1f, 0.86f, 0.24f, alpha);
            }
        }

        public void BindCard(CardData card)
        {
            bool changed = _currentCard != card;
            _currentCard = card;

            if (card == null)
            {
                if (iconImage != null) iconImage.enabled = false;
                if (costText != null) costText.text = "";
                if (nameText != null) nameText.text = "";
                SetSelected(false);
                return;
            }

            if (changed)
                _popTimer = 0.22f;

            if (iconImage != null)
            {
                iconImage.enabled = true;
                iconImage.sprite = card.Icon;
            }

            if (costText != null)
                costText.text = card.ManaCost.ToString();

            if (nameText != null)
                nameText.text = card.CardName;
        }

        public void UpdateAffordability(float currentMana)
        {
            if (_currentCard == null)
            {
                _canAfford = false;
                if (cooldownOverlay != null) cooldownOverlay.fillAmount = 1f;
                return;
            }

            _canAfford = currentMana >= _currentCard.ManaCost - 0.0001f;
            if (cooldownOverlay != null)
            {
                float missingRatio = _canAfford ? 0f : Mathf.Clamp01(1f - (currentMana / _currentCard.ManaCost));
                cooldownOverlay.fillAmount = missingRatio;
                cooldownOverlay.enabled = !_canAfford;
            }

            if (iconImage != null)
                iconImage.color = _canAfford ? Color.white : new Color(0.52f, 0.54f, 0.62f, 1f);

            if (frameImage != null)
            {
                frameImage.color = _canAfford
                    ? Color.white
                    : new Color(0.56f, 0.60f, 0.70f, 0.96f);
            }
        }

        public void SetSelected(bool selected)
        {
            _isSelected = selected && _currentCard != null;
            if (selectionGlow != null)
                selectionGlow.enabled = _isSelected;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_isDragging || _currentCard == null)
                return;

            OnSlotSelected?.Invoke(slotIndex);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_currentCard == null)
                return;

            _isDragging = true;
            OnSlotDragStarted?.Invoke(slotIndex, eventData.position);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_isDragging || _currentCard == null)
                return;

            OnSlotDragging?.Invoke(slotIndex, eventData.position);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!_isDragging)
                return;

            _isDragging = false;
            OnSlotDragEnded?.Invoke(slotIndex, eventData.position);
        }
    }
}
