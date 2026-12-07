using System;
using System.Collections;
using UnityEngine;
using ArcaneTowers.Audio;
using ArcaneTowers.Combat;
using ArcaneTowers.Core;
using ArcaneTowers.VFX;

namespace ArcaneTowers.Towers
{
    /// <summary>
    /// Контролер 2.5D замкової башти (Вежа Принцеси / Королівська фортеця)
    /// з підтримкою сну й пробудження Короля, ефекту Крижаної Бурі (Freeze) та руйнування.
    /// </summary>
    public class TowerController : MonoBehaviour, IDamageable
    {
        [Header("Ідентифікація башти")]
        [SerializeField] private Team team;
        [SerializeField] private TowerKind kind;

        [Header("Бойові параметри")]
        [SerializeField] private float maxHealth = 1500f;
        [SerializeField] private float attackDamage = 65f;
        [SerializeField] private float attackInterval = 0.85f;
        [SerializeField] private float attackRange = 5.4f;
        [SerializeField] private float collisionRadius = 1.05f;

        [Header("Візуальні елементи")]
        [SerializeField] private SpriteRenderer bodyRenderer;
        [SerializeField] private Sprite intactSprite;
        [SerializeField] private Sprite rubbleSprite;
        [SerializeField] private Sprite projectileSprite;

        private HitFlash2D _hitFlash;
        private WorldHealthBar2D _healthBar;
        private IBattleStateProvider _battleState;

        private float _currentHealth;
        private float _attackCooldown;
        private float _sleepZzzTimer;
        private float _freezeTimer;
        private bool _isActive;
        private Vector3 _bodyBaseScale;
        private Coroutine _punchRoutine;

        public Team Team => team;
        public TowerKind Kind => kind;
        public Vector2 Position => transform.position;
        public float MaxHealth => maxHealth;
        public float CurrentHealth => _currentHealth;
        public bool IsAlive => _currentHealth > 0f;
        public bool IsFlying => false;
        public bool IsBuilding => true;
        public bool IsFrozen => _freezeTimer > 0f;
        public float CollisionRadius => collisionRadius;
        public bool IsActive => _isActive;

        public event Action<TowerController> OnTowerDestroyed;
        public event Action<TowerController> OnKingAwakened;

        public void Configure(
            Team towerTeam,
            TowerKind towerKind,
            float hp,
            float damage,
            float interval,
            float range,
            float colRadius,
            SpriteRenderer bodySr,
            Sprite intact,
            Sprite rubble,
            Sprite projSprite)
        {
            team = towerTeam;
            kind = towerKind;
            maxHealth = hp;
            attackDamage = damage;
            attackInterval = interval;
            attackRange = range;
            collisionRadius = colRadius;
            bodyRenderer = bodySr;
            intactSprite = intact;
            rubbleSprite = rubble;
            projectileSprite = projSprite;
        }

        private void Awake()
        {
            _hitFlash = GetComponent<HitFlash2D>();
            if (_hitFlash == null)
                _hitFlash = gameObject.AddComponent<HitFlash2D>();

            if (bodyRenderer != null)
                _bodyBaseScale = bodyRenderer.transform.localScale;
        }

        public void InitializeForBattle(IBattleStateProvider battleState)
        {
            StopAllCoroutines();
            _punchRoutine = null;
            _battleState = battleState;
            _currentHealth = maxHealth;
            _attackCooldown = 0.25f;
            _sleepZzzTimer = 0.9f;
            _freezeTimer = 0f;
            _isActive = kind != TowerKind.King;

            // Прибираємо залишкові крижані кристали з попереднього бою
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                if (child != null && child.name == "IceEncase")
                    Destroy(child.gameObject);
            }

            if (bodyRenderer != null)
            {
                if (intactSprite != null) bodyRenderer.sprite = intactSprite;
                bodyRenderer.color = Color.white;
                if (_bodyBaseScale != Vector3.zero) bodyRenderer.transform.localScale = _bodyBaseScale;
            }

            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.enabled = true;

            if (_healthBar == null)
            {
                float barY = kind == TowerKind.King ? 1.72f : 1.46f;
                float barW = kind == TowerKind.King ? 1.74f : 1.38f;
                _healthBar = WorldHealthBar2D.Create(transform, new Vector3(0f, barY, 0f), barW, 0.15f, team, false);
            }
            _healthBar.SetHealth(_currentHealth, maxHealth);

            BattleRegistry.Instance?.RegisterTower(this);
        }

        private void OnDestroy()
        {
            BattleRegistry.Instance?.UnregisterTower(this);
        }

        private void Update()
        {
            if (_battleState == null || !_battleState.IsBattleActive || !IsAlive)
                return;

            // Відлік заморозки від Крижаної Бурі
            if (_freezeTimer > 0f)
            {
                _freezeTimer -= Time.deltaTime;
                if (bodyRenderer != null)
                    bodyRenderer.color = _freezeTimer > 0f ? new Color(0.55f, 0.90f, 1f, 1f) : Color.white;
                return;
            }

            if (!_isActive)
            {
                _sleepZzzTimer -= Time.deltaTime;
                if (_sleepZzzTimer <= 0f)
                {
                    _sleepZzzTimer = 1.75f;
                    VFXManager.Instance?.SpawnFloatingNumber(Position + new Vector2(0.45f, 1.15f), "Zzz", new Color(0.78f, 0.92f, 1f, 0.9f), 0.78f);
                }
                return;
            }

            _attackCooldown -= Time.deltaTime;
            if (_attackCooldown > 0f)
                return;

            IDamageable target = TargetScanner.FindNearestTarget(Position, attackRange, team, TargetDomain.GroundAndAir);
            if (target != null)
            {
                FireAt(target);
                _attackCooldown = attackInterval;
            }
        }

        public void ApplyFreeze(float duration)
        {
            if (_battleState == null || !_battleState.IsBattleActive || !IsAlive || duration <= 0f)
                return;

            if (kind == TowerKind.King && !_isActive)
                WakeUpKing();

            _freezeTimer = Mathf.Max(_freezeTimer, duration);
            if (bodyRenderer != null)
                bodyRenderer.color = new Color(0.55f, 0.90f, 1f, 1f);

            VFXManager.Instance?.AttachIceCrystal(transform, duration, kind == TowerKind.King ? 1.45f : 1.15f);
            VFXManager.Instance?.SpawnFloatingNumber(Position + Vector2.up * 1.15f, "ЗАМОРОЖЕНО!", new Color(0.55f, 0.95f, 1f), 0.95f);
        }

        public void WakeUpKing()
        {
            if (kind != TowerKind.King || _isActive || !IsAlive)
                return;

            _isActive = true;
            TriggerPunchScale(1.14f, 0.88f, 0.28f);

            Color teamColor = team == Team.Blue ? new Color(0.24f, 0.62f, 1f) : new Color(0.95f, 0.3f, 0.3f);
            VFXManager.Instance?.SpawnKingWakePulse(Position, teamColor);
            AudioManager.Instance?.PlaySfx(SfxType.KingWake, 0.88f);
            OnKingAwakened?.Invoke(this);
        }

        public void TakeDamage(float amount)
        {
            if (_battleState == null || !_battleState.IsBattleActive)
                return;

            if (!IsAlive || amount <= 0f)
                return;

            if (kind == TowerKind.King && !_isActive)
                WakeUpKing();

            _currentHealth = Mathf.Max(0f, _currentHealth - amount);
            _healthBar?.SetHealth(_currentHealth, maxHealth);
            _hitFlash?.TriggerFlash();
            TriggerPunchScale(1.06f, 0.94f, 0.14f);

            Color numCol = team == Team.Red ? new Color(1f, 0.88f, 0.36f) : new Color(1f, 0.42f, 0.42f);
            VFXManager.Instance?.SpawnFloatingNumber(Position + Vector2.up * 0.95f, $"-{Mathf.RoundToInt(amount)}", numCol, 1.02f);

            if (_currentHealth <= 0f)
                HandleDestruction();
        }

        private void FireAt(IDamageable target)
        {
            Vector2 topDeck = Position + new Vector2(0f, kind == TowerKind.King ? 0.72f : 0.82f);
            Vector2 dir = (target.Position - topDeck).normalized;
            Vector2 muzzle = topDeck + dir * 0.32f;

            TriggerPunchScale(1.05f, 0.95f, 0.13f);
            VFXManager.Instance?.SpawnMuzzleFlash(muzzle, dir, kind == TowerKind.King ? 0.82f : 0.48f, kind == TowerKind.King);

            float projSpeed = kind == TowerKind.King ? 10.8f : 12.8f;
            float projScale = kind == TowerKind.King ? 0.66f : 0.54f;
            float arc = kind == TowerKind.King ? 0.48f : 0.56f;
            Color sparkColor = kind == TowerKind.King ? new Color(1f, 0.72f, 0.25f) : new Color(0.95f, 0.95f, 1f);

            Projectile2D.Spawn(
                muzzle,
                target,
                team,
                attackDamage,
                projSpeed,
                0f,
                TargetDomain.GroundAndAir,
                projectileSprite,
                sparkColor,
                _battleState,
                projScale,
                arc);

            AudioManager.Instance?.PlaySfx(kind == TowerKind.King ? SfxType.CannonShot : SfxType.BowShot, 0.48f);
        }

        private void TriggerPunchScale(float sx, float sy, float duration)
        {
            if (bodyRenderer == null || !gameObject.activeInHierarchy) return;
            if (_punchRoutine != null) StopCoroutine(_punchRoutine);
            _punchRoutine = StartCoroutine(PunchScaleRoutine(sx, sy, duration));
        }

        private IEnumerator PunchScaleRoutine(float sx, float sy, float duration)
        {
            Vector3 target = new Vector3(_bodyBaseScale.x * sx, _bodyBaseScale.y * sy, 1f);
            bodyRenderer.transform.localScale = target;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                if (bodyRenderer == null) yield break;
                bodyRenderer.transform.localScale = Vector3.Lerp(target, _bodyBaseScale, t / duration);
                yield return null;
            }
            if (bodyRenderer != null) bodyRenderer.transform.localScale = _bodyBaseScale;
            _punchRoutine = null;
        }

        private void HandleDestruction()
        {
            _isActive = false;
            _freezeTimer = 0f;

            if (bodyRenderer != null && rubbleSprite != null)
            {
                bodyRenderer.sprite = rubbleSprite;
                bodyRenderer.color = Color.white;
                bodyRenderer.transform.localScale = _bodyBaseScale * 0.82f;
            }

            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.enabled = false;

            Color teamColor = team == Team.Blue ? new Color(0.24f, 0.62f, 1f) : new Color(0.95f, 0.3f, 0.3f);
            VFXManager.Instance?.SpawnTowerDestruction(Position, teamColor);
            AudioManager.Instance?.PlaySfx(SfxType.TowerDestroy, 0.95f);

            OnTowerDestroyed?.Invoke(this);
        }
    }
}
