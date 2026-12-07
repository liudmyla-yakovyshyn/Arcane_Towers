using System.Collections.Generic;
using UnityEngine;
using ArcaneTowers.Core;
using ArcaneTowers.VFX;

namespace ArcaneTowers.Combat
{
    /// <summary>
    /// 2D-снаряд із балістичною 2.5D-дугою польоту та світловим шлейфом TrailRenderer.
    /// Суворо перевіряє стан бою перед завданням шкоди (заморозка після GameOver).
    /// </summary>
    public class Projectile2D : MonoBehaviour
    {
        private Team _ownerTeam;
        private IDamageable _target;
        private Vector2 _startPos;
        private Vector2 _lastTargetPos;
        private float _damage;
        private float _speed;
        private float _splashRadius;
        private float _arcHeight;
        private float _travelProgress;
        private float _totalDistance;
        private TargetDomain _targetDomain;
        private Color _impactColor;
        private IBattleStateProvider _battleState;

        private static Material _trailMat;
        private static readonly List<IDamageable> SplashBuffer = new List<IDamageable>(16);

        public static void Spawn(
            Vector2 startPos,
            IDamageable target,
            Team ownerTeam,
            float damage,
            float speed,
            float splashRadius,
            TargetDomain domain,
            Sprite sprite,
            Color impactColor,
            IBattleStateProvider battleState,
            float scale = 0.65f,
            float arcHeight = 0.45f)
        {
            if (target == null || battleState == null || !battleState.IsBattleActive)
                return;

            GameObject go = new GameObject("Projectile2D");
            go.transform.position = startPos;
            go.transform.localScale = Vector3.one * scale;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerName = "Projectiles";
            sr.sortingOrder = 15;

            AttachTrail(go, impactColor, scale * 0.28f);

            Projectile2D proj = go.AddComponent<Projectile2D>();
            proj._ownerTeam = ownerTeam;
            proj._target = target;
            proj._startPos = startPos;
            proj._lastTargetPos = target.Position;
            proj._damage = damage;
            proj._speed = Mathf.Max(3f, speed);
            proj._splashRadius = splashRadius;
            proj._arcHeight = arcHeight;
            proj._totalDistance = Mathf.Max(0.4f, Vector2.Distance(startPos, proj._lastTargetPos));
            proj._targetDomain = domain;
            proj._impactColor = impactColor;
            proj._battleState = battleState;
            BattleRegistry.Instance?.RegisterProjectile(proj);
        }

        private void OnDestroy()
        {
            BattleRegistry.Instance?.UnregisterProjectile(this);
        }

        private static void AttachTrail(GameObject go, Color color, float width)
        {
            if (_trailMat == null)
            {
                Shader sh = Shader.Find("Sprites/Default");
                if (sh != null) _trailMat = new Material(sh);
            }

            TrailRenderer tr = go.AddComponent<TrailRenderer>();
            tr.time = 0.18f;
            tr.minVertexDistance = 0.06f;
            tr.startWidth = width;
            tr.endWidth = 0f;
            tr.sortingLayerName = "Projectiles";
            tr.sortingOrder = 12;
            if (_trailMat != null) tr.sharedMaterial = _trailMat;

            Color startCol = new Color(color.r, color.g, color.b, 0.78f);
            Color endCol = new Color(color.r, color.g, color.b, 0f);
            tr.startColor = startCol;
            tr.endColor = endCol;
        }

        private void Update()
        {
            if (_battleState == null || !_battleState.IsBattleActive)
            {
                Destroy(gameObject);
                return;
            }

            if (_target != null && _target.IsAlive)
            {
                _lastTargetPos = _target.Position;
                _totalDistance = Mathf.Max(0.4f, Vector2.Distance(_startPos, _lastTargetPos));
            }

            Vector2 prevPos = transform.position;
            _travelProgress += (_speed / _totalDistance) * Time.deltaTime;

            if (_travelProgress >= 1f)
            {
                OnImpact();
                return;
            }

            Vector2 flatPos = Vector2.Lerp(_startPos, _lastTargetPos, _travelProgress);
            float parabola = Mathf.Sin(_travelProgress * Mathf.PI) * _arcHeight;
            Vector2 nextPos = new Vector2(flatPos.x, flatPos.y + parabola);

            Vector2 delta = nextPos - prevPos;
            if (delta.sqrMagnitude > 0.00001f)
            {
                float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg - 90f;
                transform.rotation = Quaternion.Euler(0f, 0f, angle);
            }

            transform.position = nextPos;
        }

        private void OnImpact()
        {
            if (_battleState == null || !_battleState.IsBattleActive)
            {
                Destroy(gameObject);
                return;
            }

            if (_splashRadius > 0.05f)
            {
                TargetScanner.FindTargetsInRadius(_lastTargetPos, _splashRadius, _ownerTeam, _targetDomain, SplashBuffer);
                for (int i = 0; i < SplashBuffer.Count; i++)
                {
                    if (!_battleState.IsBattleActive) break;
                    SplashBuffer[i]?.TakeDamage(_damage);
                }
                VFXManager.Instance?.SpawnHitSpark(_lastTargetPos, _impactColor, _splashRadius * 0.85f);
            }
            else if (_target != null && _target.IsAlive)
            {
                _target.TakeDamage(_damage);
                VFXManager.Instance?.SpawnHitSpark(_lastTargetPos, _impactColor, 0.62f);
            }

            Destroy(gameObject);
        }
    }
}
