using System.Collections;
using UnityEngine;
using ArcaneTowers.Arena;
using ArcaneTowers.Audio;
using ArcaneTowers.Combat;
using ArcaneTowers.Core;
using ArcaneTowers.Data;
using ArcaneTowers.VFX;

namespace ArcaneTowers.Units
{
    /// <summary>
    /// Бойовий модуль юніта з трифазною анімацією атаки та підтримкою критичного удару
    /// після розгону (Charge x2 у Штурмового Вершника).
    /// </summary>
    public class UnitCombat : MonoBehaviour
    {
        private Team _team;
        private UnitData _data;
        private IBattleStateProvider _battleState;
        private UnitMovement _movement;
        private Transform _visualRoot;
        private Sprite _projectileSprite;

        private IDamageable _currentTarget;
        private float _attackCooldown;
        private float _retargetTimer;
        private Vector3 _visualBasePos;
        private Vector3 _visualBaseScale;

        public IDamageable CurrentTarget => _currentTarget;

        public void Initialize(
            Team team,
            UnitData data,
            IBattleStateProvider battleState,
            UnitMovement movement,
            Transform visualRoot,
            Sprite projectileSprite)
        {
            _team = team;
            _data = data;
            _battleState = battleState;
            _movement = movement;
            _visualRoot = visualRoot;
            _projectileSprite = projectileSprite;
            if (_visualRoot != null)
            {
                _visualBasePos = _visualRoot.localPosition;
                _visualBaseScale = Vector3.one * data.VisualScale;
            }
        }

        public bool TickCombat(float deltaTime)
        {
            if (_battleState == null || !_battleState.IsBattleActive || _data == null)
                return false;

            _attackCooldown -= deltaTime;
            _retargetTimer -= deltaTime;

            if (_currentTarget == null || !_currentTarget.IsAlive || _retargetTimer <= 0f)
            {
                _currentTarget = TargetScanner.FindNearestTarget(transform.position, _data.DetectionRadius, _team, _data.TargetDomain);
                _retargetTimer = 0.22f;
            }

            if (_currentTarget == null)
                return false;

            Vector2 toTarget = _currentTarget.Position - (Vector2)transform.position;
            _movement?.FaceDirection(toTarget.x);

            float dist = toTarget.magnitude - _currentTarget.CollisionRadius;
            if (dist <= _data.AttackRange)
            {
                bool wasCharging = _movement != null && _movement.IsCharging;
                if (wasCharging)
                    _attackCooldown = 0f; // Миттєвий удар списом із наскоку!

                if (_attackCooldown <= 0f)
                {
                    if (wasCharging) _movement.ConsumeCharge();
                    StartCoroutine(ExecuteAttackSequence(_currentTarget, wasCharging));
                    _attackCooldown = _data.AttackInterval;
                }
                return true;
            }

            return false;
        }

        private IEnumerator ExecuteAttackSequence(IDamageable target, bool isChargeCrit)
        {
            if (_battleState == null || !_battleState.IsBattleActive || target == null || !target.IsAlive)
                yield break;

            Vector2 dir = (target.Position - (Vector2)transform.position).normalized;
            if (_movement != null) _movement.SuppressIdleScale = true;

            if (_visualRoot != null && !isChargeCrit)
            {
                float windup = 0.08f;
                float t = 0f;
                while (t < windup)
                {
                    t += Time.deltaTime;
                    float k = t / windup;
                    if (_visualRoot == null) yield break;
                    _visualRoot.localPosition = Vector3.Lerp(_visualBasePos, _visualBasePos - (Vector3)(dir * 0.11f), k);
                    _visualRoot.localScale = Vector3.Lerp(_visualBaseScale, new Vector3(_visualBaseScale.x * 1.12f, _visualBaseScale.y * 0.88f, 1f), k);
                    yield return null;
                }
            }

            if (_battleState == null || !_battleState.IsBattleActive || target == null || !target.IsAlive)
            {
                ResetVisualPose();
                yield break;
            }

            float finalDamage = _data.AttackDamage * (isChargeCrit ? _data.ChargeDamageMultiplier : 1f);

            if (_data.ProjectileKind == ProjectileKind.None)
            {
                target.TakeDamage(finalDamage);

                if (isChargeCrit)
                {
                    AdaptiveArenaCamera2D.Instance?.TriggerShake(0.20f, 0.24f);
                    VFXManager.Instance?.SpawnFloatingNumber(target.Position + Vector2.up * 0.9f, "КРИТ x2!", new Color(1f, 0.86f, 0.20f), 1.15f);
                    VFXManager.Instance?.SpawnMeleeSlash(transform.position, dir, new Color(1f, 0.90f, 0.30f, 1f), 1.35f);
                }
                else
                {
                    Color slashColor = _team == Team.Blue
                        ? new Color(0.75f, 0.92f, 1f, 0.92f)
                        : new Color(1f, 0.78f, 0.65f, 0.92f);
                    VFXManager.Instance?.SpawnMeleeSlash(transform.position, dir, slashColor, _data.Archetype == UnitArchetype.Golem ? 1.25f : 0.92f);
                }

                VFXManager.Instance?.SpawnHitSpark(target.Position, new Color(1f, 0.92f, 0.55f), isChargeCrit ? 0.95f : 0.55f);
                AudioManager.Instance?.PlaySfx(SfxType.SwordHit, isChargeCrit ? 0.78f : 0.50f);

                if (_data.Archetype == UnitArchetype.Golem)
                    AdaptiveArenaCamera2D.Instance?.TriggerShake(0.11f, 0.16f);

                if (_visualRoot != null)
                {
                    _visualRoot.localPosition = _visualBasePos + (Vector3)(dir * (isChargeCrit ? 0.38f : 0.26f));
                    _visualRoot.localScale = new Vector3(_visualBaseScale.x * 0.86f, _visualBaseScale.y * 1.18f, 1f);
                }
            }
            else
            {
                Color impactColor = _data.ProjectileKind switch
                {
                    ProjectileKind.ArcaneOrb => new Color(0.55f, 0.96f, 0.88f),
                    ProjectileKind.Plasma => new Color(0.42f, 0.94f, 1f),
                    _ => new Color(1f, 0.96f, 0.82f)
                };

                float arc = _data.ProjectileKind == ProjectileKind.Arrow ? 0.48f : 0.15f;
                Vector2 muzzlePos = (Vector2)transform.position + dir * 0.44f;

                Projectile2D.Spawn(
                    muzzlePos,
                    target,
                    _team,
                    finalDamage,
                    _data.ProjectileSpeed,
                    _data.SplashRadius,
                    _data.TargetDomain,
                    _projectileSprite,
                    impactColor,
                    _battleState,
                    _data.SplashRadius > 0f ? 0.68f : 0.54f,
                    arc);

                VFXManager.Instance?.SpawnMuzzleFlash(muzzlePos, dir, 0.48f, false);
                if (_visualRoot != null)
                    _visualRoot.localPosition = _visualBasePos - (Vector3)(dir * 0.15f);

                SfxType sfx = _data.ProjectileKind == ProjectileKind.Arrow ? SfxType.BowShot : SfxType.ArcaneShot;
                AudioManager.Instance?.PlaySfx(sfx, 0.45f);
            }

            float recTime = 0.15f;
            float rt = 0f;
            Vector3 startPos = _visualRoot != null ? _visualRoot.localPosition : Vector3.zero;
            Vector3 startScale = _visualRoot != null ? _visualRoot.localScale : Vector3.one;

            while (rt < recTime)
            {
                rt += Time.deltaTime;
                float k = rt / recTime;
                if (_visualRoot != null)
                {
                    _visualRoot.localPosition = Vector3.Lerp(startPos, _visualBasePos, k);
                    _visualRoot.localScale = Vector3.Lerp(startScale, _visualBaseScale, k);
                }
                yield return null;
            }

            ResetVisualPose();
        }

        private void ResetVisualPose()
        {
            if (_visualRoot != null)
            {
                _visualRoot.localPosition = _visualBasePos;
                _visualRoot.localScale = _visualBaseScale;
            }
            if (_movement != null)
                _movement.SuppressIdleScale = false;
        }
    }
}
