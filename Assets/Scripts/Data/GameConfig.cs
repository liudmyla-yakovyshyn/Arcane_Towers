using System.Collections.Generic;
using UnityEngine;
using ArcaneTowers.Core;

namespace ArcaneTowers.Data
{
    [CreateAssetMenu(fileName = "GameConfig", menuName = "Arcane Towers/Game Config")]
    public class GameConfig : ScriptableObject
    {
        [Header("Середовище виконання")]
        [SerializeField] private AppEnvironmentMode environmentMode = AppEnvironmentMode.Production;

        [Header("Параметри матчу")]
        [SerializeField] private float matchDurationSeconds = 240f;
        [SerializeField] private float doubleElixirStartRemaining = 60f;
        [SerializeField] private float startingMana = 5f;
        [SerializeField] private float maxMana = 10f;
        [SerializeField] private float normalManaRegenPerSec = 0.5f;
        [SerializeField] private float doubleManaRegenPerSec = 1.0f;

        [Header("Параметри башт")]
        [SerializeField] private float princessTowerHp = 1500f;
        [SerializeField] private float princessTowerDamage = 65f;
        [SerializeField] private float princessTowerAttackInterval = 0.85f;
        [SerializeField] private float princessTowerRange = 5.4f;

        [SerializeField] private float kingTowerHp = 3000f;
        [SerializeField] private float kingTowerDamage = 105f;
        [SerializeField] private float kingTowerAttackInterval = 1.05f;
        [SerializeField] private float kingTowerRange = 5.8f;

        [Header("Фірмове освітлення арени (2D URP)")]
        [SerializeField] private Color arenaGlobalLightColor = new Color(0.95f, 0.94f, 1.0f, 1f);
        [SerializeField] private float arenaGlobalLightIntensity = 0.96f;

        [Header("Колода карт (9 карт)")]
        [SerializeField] private List<CardData> deckCards = new List<CardData>();

        public AppEnvironmentMode EnvironmentMode => environmentMode;
        public float MatchDurationSeconds => matchDurationSeconds;
        public float DoubleElixirStartRemaining => doubleElixirStartRemaining;
        public float StartingMana => startingMana;
        public float MaxMana => maxMana;
        public float NormalManaRegenPerSec => normalManaRegenPerSec;
        public float DoubleManaRegenPerSec => doubleManaRegenPerSec;

        public float PrincessTowerHp => princessTowerHp;
        public float PrincessTowerDamage => princessTowerDamage;
        public float PrincessTowerAttackInterval => princessTowerAttackInterval;
        public float PrincessTowerRange => princessTowerRange;

        public float KingTowerHp => kingTowerHp;
        public float KingTowerDamage => kingTowerDamage;
        public float KingTowerAttackInterval => kingTowerAttackInterval;
        public float KingTowerRange => kingTowerRange;

        public Color ArenaGlobalLightColor => arenaGlobalLightColor;
        public float ArenaGlobalLightIntensity => arenaGlobalLightIntensity;

        public IReadOnlyList<CardData> DeckCards => deckCards;

        public void SetDeckCards(List<CardData> cards)
        {
            deckCards = cards ?? new List<CardData>();
            OnValidate();
        }

        private void OnValidate()
        {
            matchDurationSeconds = Mathf.Clamp(matchDurationSeconds, 30f, 600f);
            doubleElixirStartRemaining = Mathf.Clamp(doubleElixirStartRemaining, 10f, matchDurationSeconds);
            maxMana = Mathf.Clamp(maxMana, 5f, 15f);
            startingMana = Mathf.Clamp(startingMana, 0f, maxMana);
            normalManaRegenPerSec = Mathf.Max(0.1f, normalManaRegenPerSec);
            doubleManaRegenPerSec = Mathf.Max(normalManaRegenPerSec, doubleManaRegenPerSec);
            princessTowerHp = Mathf.Max(200f, princessTowerHp);
            kingTowerHp = Mathf.Max(500f, kingTowerHp);
        }
    }
}
