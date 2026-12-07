using System;
using System.Collections.Generic;
using ArcaneTowers.Data;

namespace ArcaneTowers.Core
{
    /// <summary>
    /// Спільний буфер колоди (рука з до 4 карт + черга) для гравця та ШІ.
    /// Безпечно працює з будь-яким розміром колоди (1..N, зокрема 4 карти, коли черга порожня).
    /// </summary>
    public class CardDeckBuffer
    {
        public const int HandSize = 4;

        private readonly CardData[] _hand = new CardData[HandSize];
        private readonly Queue<CardData> _cardQueue = new Queue<CardData>();
        private readonly List<CardData> _sourceDeck = new List<CardData>();

        public CardData NextCard => _cardQueue.Count > 0 ? _cardQueue.Peek() : null;
        public int ActiveHandCount { get; private set; }

        public event Action OnHandChanged;

        public void Initialize(IReadOnlyList<CardData> cards, bool shuffle = true)
        {
            _sourceDeck.Clear();
            _cardQueue.Clear();
            for (int i = 0; i < HandSize; i++) _hand[i] = null;

            if (cards != null)
            {
                for (int i = 0; i < cards.Count; i++)
                {
                    if (cards[i] != null)
                        _sourceDeck.Add(cards[i]);
                }
            }

            if (_sourceDeck.Count == 0)
            {
                ActiveHandCount = 0;
                OnHandChanged?.Invoke();
                return;
            }

            List<CardData> working = new List<CardData>(_sourceDeck);
            if (shuffle)
            {
                System.Random rng = new System.Random();
                for (int i = working.Count - 1; i > 0; i--)
                {
                    int j = rng.Next(i + 1);
                    (working[i], working[j]) = (working[j], working[i]);
                }
            }

            ActiveHandCount = Math.Min(HandSize, working.Count);
            for (int i = 0; i < working.Count; i++)
            {
                if (i < HandSize)
                    _hand[i] = working[i];
                else
                    _cardQueue.Enqueue(working[i]);
            }

            OnHandChanged?.Invoke();
        }

        public CardData GetCardInSlot(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= HandSize)
                return null;
            return _hand[slotIndex];
        }

        /// <summary>
        /// Виконує ротацію після розіграшу карти. Якщо черга порожня (наприклад, колода з 4 карт),
        /// карта безпечно повертається у свій слот без InvalidOperationException.
        /// </summary>
        public CardData CycleSlot(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= HandSize)
                return null;

            CardData played = _hand[slotIndex];
            if (played == null)
                return null;

            if (_cardQueue.Count == 0)
            {
                // Безпечна ротація для колоди розміром <= 4
                _hand[slotIndex] = played;
            }
            else
            {
                CardData replacement = _cardQueue.Dequeue();
                _hand[slotIndex] = replacement;
                _cardQueue.Enqueue(played);
            }

            OnHandChanged?.Invoke();
            return played;
        }
    }
}
