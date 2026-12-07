using UnityEngine;
using ArcaneTowers.Audio;
using ArcaneTowers.Data;
using ArcaneTowers.Spells;
using ArcaneTowers.Units;
using ArcaneTowers.VFX;

namespace ArcaneTowers.Core
{
    /// <summary>
    /// Сервіс виклику військ, прикликаних духів та заклинань для гравця та ШІ.
    /// </summary>
    public class BattleSpawnService : MonoBehaviour
    {
        public static BattleSpawnService Instance { get; private set; }

        [Header("Спрайти для юнітів та снарядів")]
        [SerializeField] private Sprite unitShadowSprite;
        [SerializeField] private Sprite arrowSprite;
        [SerializeField] private Sprite cannonballSprite;
        [SerializeField] private Sprite plasmaSprite;
        [SerializeField] private Sprite arcaneOrbSprite;

        [Header("Виконавець заклинань")]
        [SerializeField] private SpellExecutor spellExecutor;

        private Transform _unitsParent;

        public void Configure(
            Sprite shadow,
            Sprite arrow,
            Sprite cannonball,
            Sprite plasma,
            Sprite arcaneOrb,
            SpellExecutor executor)
        {
            unitShadowSprite = shadow;
            arrowSprite = arrow;
            cannonballSprite = cannonball;
            plasmaSprite = plasma;
            arcaneOrbSprite = arcaneOrb;
            spellExecutor = executor;
        }

        private void Awake()
        {
            Instance = this;
            GameObject parentObj = GameObject.Find("SpawnedUnits");
            if (parentObj == null) parentObj = new GameObject("SpawnedUnits");
            _unitsParent = parentObj.transform;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public bool TryPlayCard(
            Team team,
            int slotIndex,
            Vector2 worldPos,
            CardDeckBuffer deck,
            IManaProvider mana,
            IBattleStateProvider battleState)
        {
            if (battleState == null || !battleState.IsBattleActive)
                return false;

            if (deck == null || mana == null)
                return false;

            CardData card = deck.GetCardInSlot(slotIndex);
            if (card == null)
                return false;

            if (!mana.HasEnoughMana(card.ManaCost))
                return false;

            if (!DeploymentValidator.CanDeploy(team, card, worldPos, BattleRegistry.Instance))
                return false;

            if (!mana.TrySpendMana(card.ManaCost))
                return false;

            deck.CycleSlot(slotIndex);
            ExecuteCardEffect(team, card, worldPos, battleState);
            return true;
        }

        /// <summary>
        /// Використовується Архімагом-Прикликачем для періодичного прикликання духів у бою.
        /// </summary>
        public void SpawnSummonedUnit(Team team, UnitData summonData, Vector2 pos, IBattleStateProvider battleState)
        {
            if (summonData == null || battleState == null || !battleState.IsBattleActive)
                return;

            Vector2 clamped = ArenaLayout.ClampToArena(pos);
            if (!summonData.IsFlying && ArenaLayout.IsInRiver(clamped))
                clamped.y = team == Team.Blue ? -1.15f : 1.15f;

            SpawnUnit(team, summonData, clamped, battleState);
        }

        private void ExecuteCardEffect(Team team, CardData card, Vector2 worldPos, IBattleStateProvider battleState)
        {
            Color teamColor = team == Team.Blue
                ? new Color(0.28f, 0.72f, 1f, 0.85f)
                : new Color(1f, 0.36f, 0.34f, 0.85f);

            if (card.CardType == CardType.Spell)
            {
                spellExecutor?.CastSpell(team, card, worldPos, battleState);
                return;
            }

            if (card.UnitData == null)
                return;

            int count = Mathf.Max(1, card.SpawnCount);
            float spread = card.SpawnSpread;

            for (int i = 0; i < count; i++)
            {
                Vector2 offset = Vector2.zero;
                if (count > 1)
                {
                    float xShift = (i - (count - 1) * 0.5f) * spread;
                    offset = new Vector2(xShift, (i % 2 == 0 ? 0.12f : -0.12f));
                }

                Vector2 spawnPos = ArenaLayout.ClampToArena(worldPos + offset);
                if (!card.UnitData.IsFlying && ArenaLayout.IsInRiver(spawnPos))
                    spawnPos = worldPos;

                SpawnUnit(team, card.UnitData, spawnPos, battleState);
            }

            VFXManager.Instance?.SpawnDeployRing(worldPos, teamColor);
            AudioManager.Instance?.PlaySfx(SfxType.CardDeploy, team == Team.Blue ? 0.75f : 0.45f);
        }

        private void SpawnUnit(Team team, UnitData data, Vector2 pos, IBattleStateProvider battleState)
        {
            GameObject unitObj = new GameObject($"{team}_{data.Archetype}");
            if (_unitsParent != null) unitObj.transform.SetParent(_unitsParent, true);
            unitObj.transform.position = pos;

            Sprite projSprite = data.ProjectileKind switch
            {
                ProjectileKind.Arrow => arrowSprite,
                ProjectileKind.Cannonball => cannonballSprite,
                ProjectileKind.Plasma => plasmaSprite,
                ProjectileKind.ArcaneOrb => arcaneOrbSprite,
                _ => null
            };

            UnitController controller = unitObj.AddComponent<UnitController>();
            controller.Initialize(team, data, battleState, unitShadowSprite, projSprite);
        }
    }
}
