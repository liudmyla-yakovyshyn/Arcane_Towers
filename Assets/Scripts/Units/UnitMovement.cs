using UnityEngine;
using ArcaneTowers.Audio;
using ArcaneTowers.Core;
using ArcaneTowers.Data;
using ArcaneTowers.VFX;

namespace ArcaneTowers.Units
{
    /// <summary>
    /// Рух 2.5D-юніта з автоматичним розворотом у бік цілі, обходом річки через мости,
    /// механікою розгону Штурмового Вершника (Charge x2) та соковитою Squash & Stretch анімацією.
    /// </summary>
    public class UnitMovement : MonoBehaviour
    {
        private Team _team;
        private UnitData _data;
        private Vector2[] _waypoints;
        private int _waypointIndex;
        private Transform _visualRoot;
        private SpriteRenderer _bodyRenderer;
        private Transform _shadowTransform;
        private Vector3 _visualBasePos;
        private Vector3 _visualBaseScale;
        private Vector3 _shadowBaseScale;

        private float _animTime;
        private float _dustTimer;
        private float _continuousMoveTime;
        private float _chargeSparkTimer;

        public bool IsCharging { get; private set; }
        public bool SuppressIdleScale { get; set; }

        public void Initialize(Team team, UnitData data, Transform visualRoot, SpriteRenderer bodyRenderer, Transform shadowTransform)
        {
            _team = team;
            _data = data;
            _visualRoot = visualRoot;
            _bodyRenderer = bodyRenderer;
            _shadowTransform = shadowTransform;

            if (_visualRoot != null)
            {
                _visualBasePos = _visualRoot.localPosition;
                _visualBaseScale = Vector3.one * data.VisualScale;
            }
            if (_shadowTransform != null)
                _shadowBaseScale = _shadowTransform.localScale;

            Lane lane = ArenaLayout.GetNearestLane(transform.position.x);
            _waypoints = ArenaLayout.BuildLaneWaypoints(team, lane);
            _waypointIndex = FindStartingWaypointIndex(transform.position);
            _animTime = Random.Range(0f, 3f);

            // На старті Червоні дивляться трохи ліворуч/вниз для симетрії
            if (_bodyRenderer != null && team == Team.Red)
                _bodyRenderer.flipX = true;
        }

        public void ConsumeCharge()
        {
            IsCharging = false;
            _continuousMoveTime = 0f;
        }

        public void FaceDirection(float dx)
        {
            if (_bodyRenderer == null || Mathf.Abs(dx) < 0.12f) return;
            _bodyRenderer.flipX = dx < 0f;
        }

        public void MoveTowardsTarget(IDamageable target, float deltaTime)
        {
            if (_data == null || _data.IsBuilding || _data.MoveSpeed <= 0f)
                return;

            Vector2 current = transform.position;
            Vector2 destination = (target != null && target.IsAlive)
                ? target.Position
                : GetCurrentLaneDestination(current);

            if (!_data.IsFlying && NeedsBridgeCrossing(current, destination))
            {
                Lane bridgeLane = ArenaLayout.GetNearestLane(current.x);
                float bridgeEntryY = current.y < 0f ? -0.95f : 0.95f;
                Vector2 bridgeCenter = ArenaLayout.GetBridgePoint(bridgeLane, 0f);
                if (Mathf.Abs(current.x - bridgeCenter.x) > ArenaLayout.BridgeHalfWidth * 0.72f)
                    destination = new Vector2(bridgeCenter.x, bridgeEntryY);
                else
                    destination = new Vector2(bridgeCenter.x, current.y < 0f ? 1.15f : -1.15f);
            }

            Vector2 toDest = destination - current;
            if (toDest.sqrMagnitude < 0.002f)
                return;

            // Механіка розгону (Штурмовий Вершник)
            if (_data.CanCharge)
            {
                _continuousMoveTime += deltaTime;
                if (!IsCharging && _continuousMoveTime >= _data.ChargeTriggerSeconds)
                {
                    IsCharging = true;
                    AudioManager.Instance?.PlaySfx(SfxType.ChargeRush, 0.65f);
                    VFXManager.Instance?.SpawnFloatingNumber(current + Vector2.up * 0.75f, "ШТУРМ x2!", new Color(1f, 0.86f, 0.24f), 0.95f);
                }
            }

            float currentSpeed = _data.MoveSpeed * (IsCharging ? _data.ChargeSpeedMultiplier : 1f);
            Vector2 dir = toDest.normalized;
            FaceDirection(dir.x);

            Vector2 nextPos = current + dir * (currentSpeed * deltaTime);
            nextPos = ArenaLayout.ClampToArena(nextPos);

            if (!_data.IsFlying && ArenaLayout.IsInRiver(nextPos))
            {
                float nearestBridgeX = ArenaLayout.GetLaneX(ArenaLayout.GetNearestLane(current.x));
                nextPos.x = Mathf.MoveTowards(current.x, nearestBridgeX, currentSpeed * deltaTime);
                nextPos.y = current.y;
            }

            transform.position = nextPos;
            UpdateMoveAnimation(dir, deltaTime);
        }

        public void UpdateIdleAnimation(float deltaTime)
        {
            _continuousMoveTime = 0f;
            if (_visualRoot == null || _data == null) return;
            _animTime += deltaTime;

            if (_data.IsFlying)
            {
                float hover = Mathf.Sin(_animTime * 4.2f) * 0.11f;
                _visualRoot.localPosition = _visualBasePos + new Vector3(0f, hover, 0f);
                _visualRoot.localRotation = Quaternion.Lerp(_visualRoot.localRotation, Quaternion.identity, deltaTime * 8f);
                if (_shadowTransform != null)
                    _shadowTransform.localScale = _shadowBaseScale * (1f - hover * 0.85f);
            }
            else
            {
                _visualRoot.localPosition = Vector3.Lerp(_visualRoot.localPosition, _visualBasePos, deltaTime * 10f);
                _visualRoot.localRotation = Quaternion.Lerp(_visualRoot.localRotation, Quaternion.identity, deltaTime * 10f);

                if (!SuppressIdleScale)
                {
                    float breath = Mathf.Sin(_animTime * 3.4f) * 0.032f;
                    Vector3 targetScale = new Vector3(_visualBaseScale.x * (1f - breath * 0.6f), _visualBaseScale.y * (1f + breath), 1f);
                    _visualRoot.localScale = Vector3.Lerp(_visualRoot.localScale, targetScale, deltaTime * 10f);
                }
            }
        }

        private void UpdateMoveAnimation(Vector2 dir, float deltaTime)
        {
            if (_visualRoot == null) return;
            _animTime += deltaTime * (IsCharging ? 1.65f : 1f);

            if (_data.IsFlying)
            {
                float hover = Mathf.Sin(_animTime * 5.6f) * 0.12f;
                _visualRoot.localPosition = _visualBasePos + new Vector3(0f, hover, 0f);
                _visualRoot.localRotation = Quaternion.Euler(0f, 0f, -dir.x * 8f);
                if (_shadowTransform != null)
                    _shadowTransform.localScale = _shadowBaseScale * (1f - hover * 0.9f);
                return;
            }

            float stepSpeed = _data.Archetype == UnitArchetype.Golem ? 6.4f : 10.5f;
            float wave = Mathf.Sin(_animTime * stepSpeed);
            float hop = Mathf.Abs(wave) * (_data.Archetype == UnitArchetype.Golem ? 0.06f : (IsCharging ? 0.15f : 0.11f));
            float tilt = wave * (_data.Archetype == UnitArchetype.Golem ? 4.0f : 6.5f);

            _visualRoot.localPosition = _visualBasePos + new Vector3(0f, hop, 0f);
            _visualRoot.localRotation = Quaternion.Euler(0f, 0f, tilt - dir.x * (IsCharging ? 9f : 3.5f));

            if (!SuppressIdleScale)
            {
                float stretch = Mathf.Abs(wave) * 0.075f - 0.035f;
                _visualRoot.localScale = new Vector3(
                    _visualBaseScale.x * (1f - stretch * 0.75f),
                    _visualBaseScale.y * (1f + stretch),
                    1f);
            }

            if (_shadowTransform != null)
                _shadowTransform.localScale = _shadowBaseScale * (1f - hop * 0.9f);

            if (IsCharging)
            {
                _chargeSparkTimer -= deltaTime;
                if (_chargeSparkTimer <= 0f)
                {
                    _chargeSparkTimer = 0.12f;
                    VFXManager.Instance?.SpawnChargeSpark((Vector2)transform.position - dir * 0.25f);
                }
            }

            _dustTimer -= deltaTime;
            if (_dustTimer <= 0f)
            {
                _dustTimer = IsCharging ? 0.18f : (_data.Archetype == UnitArchetype.Golem ? 0.48f : 0.36f);
                float dustScale = _data.Archetype == UnitArchetype.Golem ? 0.55f : 0.34f;
                VFXManager.Instance?.SpawnDustPuff((Vector2)transform.position + new Vector2(0f, -0.24f), dustScale);
            }
        }

        private Vector2 GetCurrentLaneDestination(Vector2 current)
        {
            if (_waypoints == null || _waypoints.Length == 0)
                return _team == Team.Blue ? ArenaLayout.RedKingPos : ArenaLayout.BlueKingPos;

            while (_waypointIndex < _waypoints.Length - 1)
            {
                Vector2 wp = _waypoints[_waypointIndex];
                if (Vector2.Distance(current, wp) <= 0.75f)
                {
                    _waypointIndex++;
                    continue;
                }

                bool passed = _team == Team.Blue ? current.y > wp.y + 0.35f : current.y < wp.y - 0.35f;
                if (passed)
                {
                    _waypointIndex++;
                    continue;
                }
                break;
            }

            return _waypoints[_waypointIndex];
        }

        private int FindStartingWaypointIndex(Vector2 pos)
        {
            if (_waypoints == null) return 0;
            for (int i = 0; i < _waypoints.Length - 1; i++)
            {
                bool ahead = _team == Team.Blue ? _waypoints[i].y > pos.y : _waypoints[i].y < pos.y;
                if (ahead) return i;
            }
            return _waypoints.Length - 1;
        }

        private static bool NeedsBridgeCrossing(Vector2 from, Vector2 to)
        {
            bool oppositeSides = (from.y < -ArenaLayout.RiverHalfHeight * 0.5f && to.y > ArenaLayout.RiverHalfHeight * 0.5f) ||
                                 (from.y > ArenaLayout.RiverHalfHeight * 0.5f && to.y < -ArenaLayout.RiverHalfHeight * 0.5f);
            if (!oppositeSides) return false;

            bool onLeftBridge = Mathf.Abs(from.x - ArenaLayout.LeftLaneX) <= ArenaLayout.BridgeHalfWidth * 0.75f;
            bool onRightBridge = Mathf.Abs(from.x - ArenaLayout.RightLaneX) <= ArenaLayout.BridgeHalfWidth * 0.75f;
            return !onLeftBridge && !onRightBridge;
        }
    }
}
