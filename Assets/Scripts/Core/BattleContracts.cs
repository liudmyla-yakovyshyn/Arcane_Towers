using System;
using UnityEngine;

namespace ArcaneTowers.Core
{
    /// <summary>
    /// Контракт будь-якої цілі, яка може отримувати шкоду або ефект заморозки (юніти, споруди, башти).
    /// </summary>
    public interface IDamageable
    {
        Team Team { get; }
        Vector2 Position { get; }
        float MaxHealth { get; }
        float CurrentHealth { get; }
        bool IsAlive { get; }
        bool IsFlying { get; }
        bool IsBuilding { get; }
        bool IsFrozen { get; }
        float CollisionRadius { get; }

        void TakeDamage(float amount);
        void ApplyFreeze(float duration);
    }

    /// <summary>
    /// Контракт сутностей, які можна лікувати заклинанням Лікування (тільки юніти, не споруди й не башти).
    /// </summary>
    public interface IHealable
    {
        Team Team { get; }
        bool IsAlive { get; }
        bool CanBeHealed { get; }
        void Heal(float amount);
    }

    /// <summary>
    /// Контракт постачальника енергії (еліксиру) для гравця та ШІ.
    /// </summary>
    public interface IManaProvider
    {
        float CurrentMana { get; }
        float MaxMana { get; }
        bool IsDoubleElixir { get; }
        event Action<float, float> OnManaChanged;

        bool HasEnoughMana(int cost);
        bool TrySpendMana(int cost);
    }

    /// <summary>
    /// Контракт стану бою для безпечної заморозки шкоди й рахунку після GameOver.
    /// </summary>
    public interface IBattleStateProvider
    {
        bool IsBattleActive { get; }
        bool IsPaused { get; }
        bool IsDoubleElixir { get; }
        float RemainingTime { get; }
        AppEnvironmentMode EnvironmentMode { get; }
    }
}
