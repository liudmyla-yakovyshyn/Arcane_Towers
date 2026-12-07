using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ArcaneTowers.Audio;
using ArcaneTowers.Combat;
using ArcaneTowers.Core;
using ArcaneTowers.Data;
using ArcaneTowers.VFX;

namespace ArcaneTowers.Units
{
    /// <summary>
    /// Основний контролер 2.5D-юніта з підтримкою:
    /// - Заморозки (Крижаний Вихор)
    /// - Переродження Фенікса через Вогняне Яйце (Phoenix -> PhoenixEgg -> Reborn Phoenix)
    /// - Посмертного кам'яного вибуху Голема
    /// </summary>
    public class UnitController : MonoBehaviour, IDamageable, IHealable
    {
        private Team _team;
        private UnitData _data;
        private IBattleStateProvider _battleState;
        private UnitMovement _movement;
        private UnitCombat _combat;
        private HitFlash2D _hitFlash;
        private WorldHealthBar2D _healthBar;
        private Transform _visualRoot;
        private SpriteRenderer _bodyRenderer;

        private float _currentHealth;
        private float _freezeTimer;
        private float _hatchTimer;
        private bool _hatched;

        private static readonly List<IDamageable> DeathBlastBuffer = new List<IDamageable>(16);

        public Team Team => _team;
        public UnitData Data => _data;
        public Vector2 Position => transform.position;
        public float MaxHealth => _data != null ? _data.MaxHealth : 100f;
        public float CurrentHealth => _currentHealth;
        public bool IsAlive => _currentHealth > 0f;
        public bool IsFlying => _data != null && _data.IsFlying;
        public bool IsBuilding => _data != null && _data.IsBuilding;
        public bool IsFrozen => _freezeTimer > 0f;
        public float CollisionRadius => _data != null ? _data.CollisionRadius : 0.42f;
        public bool CanBeHealed => IsAlive && !IsBuilding;

        public void Initialize(
            Team team,
            UnitData data,
            IBattleStateProvider battleState,
            Sprite shadowSprite,
            Sprite projectileSprite)
        {
            _team = team;
            _data = data;
            _battleState = battleState;
            _currentHealth = data.MaxHealth;
            _hatchTimer = data.IsPassiveEgg ? data.HatchDelaySeconds : 0f;

            Rigidbody2D rb = gameObject.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;

            CircleCollider2D col = gameObject.AddComponent<CircleCollider2D>();
            col.radius = data.CollisionRadius;
            col.isTrigger = true;

            GameObject shadowObj = new GameObject("Shadow");
            shadowObj.transform.SetParent(transform, false);
            shadowObj.transform.localPosition = new Vector3(0f, data.IsFlying ? -0.62f : -0.38f, 0f);
            shadowObj.transform.localScale = Vector3.one * (data.VisualScale * 1.12f);
            SpriteRenderer shadowSr = shadowObj.AddComponent<SpriteRenderer>();
            shadowSr.sprite = shadowSprite;
            shadowSr.sortingLayerName = "Shadows";
            shadowSr.sortingOrder = 0;

            // Командне кільце під юнітом для візуального розрізнення сторін
            GameObject ringObj = new GameObject("TeamBaseRing");
            ringObj.transform.SetParent(shadowObj.transform, false);
            ringObj.transform.localPosition = Vector3.zero;
            ringObj.transform.localScale = new Vector3(1.18f, 1.18f, 1f);
            SpriteRenderer ringSr = ringObj.AddComponent<SpriteRenderer>();
            ringSr.sprite = shadowSprite;
            ringSr.color = team == Team.Blue
                ? new Color(0.18f, 0.68f, 1f, 0.42f)
                : new Color(1f, 0.24f, 0.28f, 0.44f);
            ringSr.sortingLayerName = "Shadows";
            ringSr.sortingOrder = -1;

            GameObject visualObj = new GameObject("Visual");
            visualObj.transform.SetParent(transform, false);
            visualObj.transform.localPosition = new Vector3(0f, data.IsFlying ? 0.42f : 0.16f, 0f);
            visualObj.transform.localScale = Vector3.one * data.VisualScale;
            _visualRoot = visualObj.transform;

            _bodyRenderer = visualObj.AddComponent<SpriteRenderer>();
            _bodyRenderer.sprite = data.GetBodySprite(team);
            _bodyRenderer.sortingLayerName = data.IsFlying ? "AirUnits" : "Gameplay";

            SortingOrderByY sorter = gameObject.AddComponent<SortingOrderByY>();
            sorter.Configure(new[] { _bodyRenderer }, new[] { 0 }, true);

            _hitFlash = gameObject.AddComponent<HitFlash2D>();
            _hitFlash.SetRenderers(new[] { _bodyRenderer });

            _movement = gameObject.AddComponent<UnitMovement>();
            _movement.Initialize(team, data, visualObj.transform, _bodyRenderer, shadowObj.transform);

            _combat = gameObject.AddComponent<UnitCombat>();
            _combat.Initialize(team, data, battleState, _movement, visualObj.transform, projectileSprite);

            float spriteHeight = _bodyRenderer.sprite != null ? _bodyRenderer.sprite.bounds.size.y * data.VisualScale : 1.2f;
            float barY = (data.IsFlying ? 0.42f : 0.16f) + spriteHeight * 0.54f + 0.14f;
            float barW = Mathf.Clamp(spriteHeight * 0.62f, 0.78f, 1.32f);
            _healthBar = WorldHealthBar2D.Create(transform, new Vector3(0f, barY, 0f), barW, 0.12f, team, !data.IsPassiveEgg);
            _healthBar.SetHealth(_currentHealth, MaxHealth);

            BattleRegistry.Instance?.RegisterUnit(this);
            StartCoroutine(PlaySpawnPopAnimation());
        }

        private IEnumerator PlaySpawnPopAnimation()
        {
            if (_visualRoot == null || _data == null) yield break;
            if (_movement != null) _movement.SuppressIdleScale = true;

            float s = _data.VisualScale;
            float duration = 0.28f;
            float t = 0f;

            while (t < duration)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / duration);
                if (_visualRoot == null) yield break;

                Vector3 sc;
                if (k < 0.45f)
                {
                    float u = k / 0.45f;
                    sc = Vector3.Lerp(new Vector3(0.2f * s, 0.2f * s, 1f), new Vector3(0.84f * s, 1.26f * s, 1f), u);
                }
                else if (k < 0.78f)
                {
                    float u = (k - 0.45f) / 0.33f;
                    sc = Vector3.Lerp(new Vector3(0.84f * s, 1.26f * s, 1f), new Vector3(1.12f * s, 0.90f * s, 1f), u);
                }
                else
                {
                    float u = (k - 0.78f) / 0.22f;
                    sc = Vector3.Lerp(new Vector3(1.12f * s, 0.90f * s, 1f), new Vector3(s, s, 1f), u);
                }

                _visualRoot.localScale = sc;
                yield return null;
            }

            if (_visualRoot != null) _visualRoot.localScale = Vector3.one * s;
            if (_movement != null) _movement.SuppressIdleScale = false;
        }

        private void OnDestroy()
        {
            BattleRegistry.Instance?.UnregisterUnit(this);
        }

        private void Update()
        {
            if (_battleState == null || !_battleState.IsBattleActive || !IsAlive)
                return;

            if (_freezeTimer > 0f)
            {
                _freezeTimer -= Time.deltaTime;
                if (_bodyRenderer != null)
                    _bodyRenderer.color = _freezeTimer > 0f ? new Color(0.55f, 0.92f, 1f, 1f) : Color.white;
                return;
            }

            // Якщо це Вогняне Яйце Фенікса — воно тремтить і вилуплюється у живого Фенікса!
            if (_data != null && _data.IsPassiveEgg)
            {
                _hatchTimer -= Time.deltaTime;
                if (_visualRoot != null)
                {
                    float wobble = Mathf.Sin(Time.time * 22f) * 7.5f;
                    float pulse = _data.VisualScale * (1f + Mathf.Sin(Time.time * 12f) * 0.06f);
                    _visualRoot.localRotation = Quaternion.Euler(0f, 0f, wobble);
                    _visualRoot.localScale = Vector3.one * pulse;
                }

                if (_hatchTimer <= 0f && !_hatched)
                {
                    HatchPhoenixRebirth();
                }
                return;
            }

            bool isAttacking = _combat.TickCombat(Time.deltaTime);
            if (!isAttacking)
                _movement.MoveTowardsTarget(_combat.CurrentTarget, Time.deltaTime);
            else
                _movement.UpdateIdleAnimation(Time.deltaTime);
        }

        private void HatchPhoenixRebirth()
        {
            _hatched = true;
            _currentHealth = 0f;

            if (_battleState != null && _battleState.IsBattleActive && _data.HatchRebornUnit != null && BattleSpawnService.Instance != null)
            {
                VFXManager.Instance?.SpawnFireballExplosion(Position, 1.4f);
                VFXManager.Instance?.SpawnFloatingNumber(Position + Vector2.up * 0.95f, "ВІДРОДЖЕННЯ!", new Color(1f, 0.84f, 0.22f), 1.15f);
                AudioManager.Instance?.PlaySfx(SfxType.FireballBoom, 0.65f);
                BattleSpawnService.Instance.SpawnSummonedUnit(_team, _data.HatchRebornUnit, Position, _battleState);
            }

            Destroy(gameObject);
        }

        public void ApplyFreeze(float duration)
        {
            if (_battleState == null || !_battleState.IsBattleActive || !IsAlive || duration <= 0f)
                return;

            _freezeTimer = Mathf.Max(_freezeTimer, duration);
            _movement?.ConsumeCharge();
            if (_bodyRenderer != null)
                _bodyRenderer.color = new Color(0.55f, 0.92f, 1f, 1f);

            VFXManager.Instance?.AttachIceCrystal(transform, duration, _data != null ? _data.VisualScale * 1.15f : 0.85f);
        }

        public void TakeDamage(float amount)
        {
            if (_battleState == null || !_battleState.IsBattleActive)
                return;

            if (!IsAlive || amount <= 0f)
                return;

            _currentHealth = Mathf.Max(0f, _currentHealth - amount);
            _healthBar?.SetHealth(_currentHealth, MaxHealth);
            _hitFlash?.TriggerFlash();

            Color numCol = _team == Team.Red ? new Color(1f, 0.92f, 0.42f) : new Color(1f, 0.45f, 0.42f);
            VFXManager.Instance?.SpawnFloatingNumber(Position + Vector2.up * 0.55f, $"-{Mathf.RoundToInt(amount)}", numCol, 0.88f);

            if (_currentHealth <= 0f)
                Die();
        }

        public void Heal(float amount)
        {
            if (_battleState == null || !_battleState.IsBattleActive)
                return;

            if (!CanBeHealed || amount <= 0f)
                return;

            float before = _currentHealth;
            _currentHealth = Mathf.Min(MaxHealth, _currentHealth + amount);
            float actual = _currentHealth - before;
            _healthBar?.SetHealth(_currentHealth, MaxHealth);

            if (actual > 0.5f)
            {
                VFXManager.Instance?.SpawnHitSpark(Position + Vector2.up * 0.25f, new Color(0.45f, 1f, 0.58f), 0.45f);
                VFXManager.Instance?.SpawnFloatingNumber(Position + Vector2.up * 0.62f, $"+{Mathf.RoundToInt(actual)}", new Color(0.42f, 1f, 0.56f), 0.92f);
            }
        }

        private void Die()
        {
            _currentHealth = 0f;

            if (_battleState != null && _battleState.IsBattleActive && _data != null)
            {
                // Перша смерть Фенікса -> залишає Вогняне Яйце відродження!
                if (_data.DeathSpawnUnit != null && BattleSpawnService.Instance != null)
                {
                    Vector2 eggPos = Position;
                    if (ArenaLayout.IsInRiver(eggPos))
                        eggPos.y = _team == Team.Blue ? -1.18f : 1.18f;
                    eggPos = ArenaLayout.ClampToArena(eggPos);

                    VFXManager.Instance?.SpawnFloatingNumber(eggPos + Vector2.up * 0.75f, "ВОГНЯНЕ ЯЙЦЕ!", new Color(1f, 0.76f, 0.24f), 1.0f);
                    BattleSpawnService.Instance.SpawnSummonedUnit(_team, _data.DeathSpawnUnit, eggPos, _battleState);
                }

                // Посмертний кам'яний вибух Голема
                if (_data.DeathExplosionDamage > 0f)
                {
                    VFXManager.Instance?.SpawnGolemDeathBurst(Position, _data.DeathExplosionRadius);
                    TargetScanner.FindTargetsInRadius(Position, _data.DeathExplosionRadius, _team, TargetDomain.GroundOnly, DeathBlastBuffer);
                    for (int i = 0; i < DeathBlastBuffer.Count; i++)
                    {
                        if (!_battleState.IsBattleActive) break;
                        DeathBlastBuffer[i]?.TakeDamage(_data.DeathExplosionDamage);
                    }
                }
            }

            Color deathColor = _team == Team.Blue ? new Color(0.35f, 0.76f, 1f) : new Color(1f, 0.42f, 0.36f);
            VFXManager.Instance?.SpawnHitSpark(Position, deathColor, 0.85f);
            VFXManager.Instance?.SpawnDustPuff(Position, 0.65f);
            Destroy(gameObject);
        }
    }
}
