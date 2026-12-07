using System;
using UnityEngine;

namespace ArcaneTowers.Core
{
    /// <summary>
    /// Система накопичення та витрат еліксиру (окремо для гравця та ШІ).
    /// </summary>
    public class ManaSystem : IManaProvider
    {
        public float CurrentMana { get; private set; }
        public float MaxMana { get; private set; }
        public bool IsDoubleElixir { get; private set; }

        private readonly float _startingMana;
        private readonly float _normalRegen;
        private readonly float _doubleRegen;

        public event Action<float, float> OnManaChanged;

        public ManaSystem(float startingMana, float maxMana, float normalRegen, float doubleRegen)
        {
            _startingMana = startingMana;
            MaxMana = maxMana;
            _normalRegen = normalRegen;
            _doubleRegen = doubleRegen;
            Reset();
        }

        public void Reset()
        {
            CurrentMana = Mathf.Clamp(_startingMana, 0f, MaxMana);
            IsDoubleElixir = false;
            OnManaChanged?.Invoke(CurrentMana, MaxMana);
        }

        public void SetDoubleElixir(bool enabled)
        {
            IsDoubleElixir = enabled;
        }

        public void Tick(float deltaTime)
        {
            if (CurrentMana >= MaxMana) return;

            float regenRate = IsDoubleElixir ? _doubleRegen : _normalRegen;
            CurrentMana = Mathf.Min(MaxMana, CurrentMana + regenRate * deltaTime);
            OnManaChanged?.Invoke(CurrentMana, MaxMana);
        }

        public bool HasEnoughMana(int cost)
        {
            return CurrentMana >= cost - 0.0001f;
        }

        public bool TrySpendMana(int cost)
        {
            if (!HasEnoughMana(cost))
                return false;

            CurrentMana = Mathf.Max(0f, CurrentMana - cost);
            OnManaChanged?.Invoke(CurrentMana, MaxMana);
            return true;
        }

        public void AddMana(float amount)
        {
            CurrentMana = Mathf.Clamp(CurrentMana + amount, 0f, MaxMana);
            OnManaChanged?.Invoke(CurrentMana, MaxMana);
        }
    }
}
