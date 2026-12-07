using UnityEngine;
using ArcaneTowers.Core;

namespace ArcaneTowers.Data
{
    [CreateAssetMenu(fileName = "CardData", menuName = "Arcane Towers/Card Data")]
    public class CardData : ScriptableObject
    {
        [Header("Основна інформація")]
        [SerializeField] private string cardId = "warrior";
        [SerializeField] private string cardName = "Воїн";
        [SerializeField, TextArea(2, 4)] private string description = "Універсальна наземна одиниця ближнього бою.";
        [SerializeField] private CardType cardType = CardType.Troop;
        [SerializeField] private int manaCost = 3;
        [SerializeField] private Sprite icon;
        [SerializeField] private Color accentColor = new Color(0.24f, 0.56f, 0.94f);

        [Header("Для військ")]
        [SerializeField] private UnitData unitData;
        [SerializeField] private int spawnCount = 1;
        [SerializeField] private float spawnSpread = 0.65f;

        [Header("Для заклинань")]
        [SerializeField] private SpellEffectKind spellKind = SpellEffectKind.DamageMeteor;
        [SerializeField] private float spellRadius = 2.3f;
        [SerializeField] private float spellDamage = 280f;
        [SerializeField] private float spellHealPerTick = 58f;
        [SerializeField] private float spellDuration = 3.0f;
        [SerializeField] private int spellTicks = 5;

        public string CardId => cardId;
        public string CardName => cardName;
        public string Description => description;
        public CardType CardType => cardType;
        public int ManaCost => manaCost;
        public Sprite Icon => icon;
        public Color AccentColor => accentColor;
        public UnitData UnitData => unitData;
        public int SpawnCount => spawnCount;
        public float SpawnSpread => spawnSpread;

        public SpellEffectKind SpellKind => spellKind;
        public bool IsHealingSpell => cardType == CardType.Spell && spellKind == SpellEffectKind.HealAura;
        public bool IsFreezeSpell => cardType == CardType.Spell && spellKind == SpellEffectKind.FreezeStorm;
        public float SpellRadius => spellRadius;
        public float SpellDamage => spellDamage;
        public float SpellHealPerTick => spellHealPerTick;
        public float SpellDuration => spellDuration;
        public int SpellTicks => spellTicks;

        public void SetEditorValues(
            string id, string title, string desc, CardType type, int cost,
            Sprite cardIcon, Color accent, UnitData unit, int count, float spread,
            SpellEffectKind sKind, float radius, float dmg, float healTick, float duration, int ticks)
        {
            cardId = id;
            cardName = title;
            description = desc;
            cardType = type;
            manaCost = cost;
            icon = cardIcon;
            accentColor = accent;
            unitData = unit;
            spawnCount = count;
            spawnSpread = spread;
            spellKind = sKind;
            spellRadius = radius;
            spellDamage = dmg;
            spellHealPerTick = healTick;
            spellDuration = duration;
            spellTicks = ticks;
            OnValidate();
        }

        private void OnValidate()
        {
            manaCost = Mathf.Clamp(manaCost, 1, 10);
            spawnCount = Mathf.Clamp(spawnCount, 1, 6);
            spawnSpread = Mathf.Clamp(spawnSpread, 0.2f, 2.0f);
            spellRadius = Mathf.Clamp(spellRadius, 0.8f, 5.0f);
            spellDamage = Mathf.Max(0f, spellDamage);
            spellHealPerTick = Mathf.Max(0f, spellHealPerTick);
            spellDuration = Mathf.Max(0.2f, spellDuration);
            spellTicks = Mathf.Clamp(spellTicks, 1, 20);
        }
    }
}
