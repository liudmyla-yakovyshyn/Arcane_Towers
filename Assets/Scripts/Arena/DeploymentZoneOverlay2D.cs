using System.Collections.Generic;
using UnityEngine;
using ArcaneTowers.Core;
using ArcaneTowers.Data;

namespace ArcaneTowers.Arena
{
    /// <summary>
    /// Підсвітка доступних і заборонених зон висадки, прев'ю юнітів та траєкторії заклинань.
    /// </summary>
    public class DeploymentZoneOverlay2D : MonoBehaviour
    {
        [Header("Текстури тактичної сітки")]
        [SerializeField] private Sprite deployGridSprite;
        [SerializeField] private Sprite blockedStripeSprite;
        [SerializeField] private Sprite runeCircleSprite;

        private SpriteRenderer _ownZoneSr;
        private SpriteRenderer _leftPocketSr;
        private SpriteRenderer _rightPocketSr;
        private SpriteRenderer _enemyLeftBlockedSr;
        private SpriteRenderer _enemyRightBlockedSr;
        private SpriteRenderer _enemyBackBlockedSr;

        private LineRenderer _ownBorderLine;
        private LineRenderer _spellArcLine;

        private Transform _cursorRoot;
        private SpriteRenderer _runeRingSr;
        private readonly List<SpriteRenderer> _ghostRenderers = new List<SpriteRenderer>(4);

        private CardData _activeCard;
        private bool _isVisible;

        private static Material _lineMaterial;

        public void ConfigureSprites(Sprite grid, Sprite blocked, Sprite rune)
        {
            deployGridSprite = grid;
            blockedStripeSprite = blocked;
            runeCircleSprite = rune;
        }

        private void Awake()
        {
            BuildTacticalZones();
            HideAll();
        }

        private void Update()
        {
            if (!_isVisible) return;

            // Динамічно оновлюємо pocket-зони в реальному часі, якщо ворожа Вежа Принцеси впала під час вибору карти
            if (_activeCard != null && _activeCard.CardType == CardType.Troop && BattleRegistry.Instance != null)
            {
                bool leftOpen = BattleRegistry.Instance.IsTowerDestroyed(Team.Red, TowerKind.PrincessLeft);
                bool rightOpen = BattleRegistry.Instance.IsTowerDestroyed(Team.Red, TowerKind.PrincessRight);
                if (_leftPocketSr != null) _leftPocketSr.enabled = leftOpen;
                if (_rightPocketSr != null) _rightPocketSr.enabled = rightOpen;
                if (_enemyLeftBlockedSr != null) _enemyLeftBlockedSr.enabled = !leftOpen;
                if (_enemyRightBlockedSr != null) _enemyRightBlockedSr.enabled = !rightOpen;
            }

            float pulse = 0.78f + Mathf.Sin(Time.unscaledTime * 5.2f) * 0.22f;

            // Жива пульсація тактичної сітки
            SetAlpha(_ownZoneSr, 0.72f * pulse);
            SetAlpha(_leftPocketSr, 0.78f * pulse);
            SetAlpha(_rightPocketSr, 0.78f * pulse);

            if (_ownBorderLine != null && _ownBorderLine.enabled)
            {
                Color bc = new Color(0.35f, 1f, 0.66f, 0.85f * pulse);
                _ownBorderLine.startColor = bc;
                _ownBorderLine.endColor = bc;
            }

            if (_runeRingSr != null && _runeRingSr.enabled)
            {
                _runeRingSr.transform.Rotate(0f, 0f, 38f * Time.unscaledDeltaTime);
            }
        }

        private void BuildTacticalZones()
        {
            // Власна половина (Y від -9.1 до -1.15)
            _ownZoneSr = CreateTiledZone("OwnDeployGrid", new Vector2(0f, -5.12f), new Vector2(11.3f, 7.95f), deployGridSprite, new Color(0.32f, 1f, 0.65f, 0.75f), 10);

            // Відкриті pocket-зони на половині ворога (Y від 1.1 до 3.8)
            _leftPocketSr = CreateTiledZone("LeftPocketGrid", new Vector2(-2.82f, 2.45f), new Vector2(5.64f, 2.7f), deployGridSprite, new Color(0.32f, 1f, 0.65f, 0.8f), 10);
            _rightPocketSr = CreateTiledZone("RightPocketGrid", new Vector2(2.82f, 2.45f), new Vector2(5.64f, 2.7f), deployGridSprite, new Color(0.32f, 1f, 0.65f, 0.8f), 10);

            // 3 сектори заборонної штриховки ворога (лівий передній, правий передній та тил біля Короля)
            _enemyLeftBlockedSr = CreateTiledZone("EnemyLeftBlocked", new Vector2(-2.82f, 2.45f), new Vector2(5.64f, 2.7f), blockedStripeSprite, new Color(1f, 0.35f, 0.35f, 0.68f), 9);
            _enemyRightBlockedSr = CreateTiledZone("EnemyRightBlocked", new Vector2(2.82f, 2.45f), new Vector2(5.64f, 2.7f), blockedStripeSprite, new Color(1f, 0.35f, 0.35f, 0.68f), 9);
            _enemyBackBlockedSr = CreateTiledZone("EnemyBackBlocked", new Vector2(0f, 6.65f), new Vector2(11.3f, 5.7f), blockedStripeSprite, new Color(1f, 0.32f, 0.32f, 0.68f), 9);

            // Світлова рамка дозволеної зони
            _ownBorderLine = CreateLine("DeployPerimeter", 0.08f, true, "Overlay", 14);
            SetRectPerimeter(_ownBorderLine, new Rect(-5.65f, -9.1f, 11.3f, 7.95f));

            // Дуга польоту заклинання
            _spellArcLine = CreateLine("SpellArcTrajectory", 0.075f, false, "VFX", 28);

            // Приціл + Ghost-прев'ю юнітів
            GameObject cursorGo = new GameObject("TacticalCursorRoot");
            cursorGo.transform.SetParent(transform, false);
            _cursorRoot = cursorGo.transform;

            GameObject ringGo = new GameObject("RuneRing");
            ringGo.transform.SetParent(_cursorRoot, false);
            _runeRingSr = ringGo.AddComponent<SpriteRenderer>();
            _runeRingSr.sprite = runeCircleSprite;
            _runeRingSr.sortingLayerName = "Overlay";
            _runeRingSr.sortingOrder = 24;

            for (int i = 0; i < 4; i++)
            {
                GameObject ghostGo = new GameObject($"GhostUnit_{i}");
                ghostGo.transform.SetParent(_cursorRoot, false);
                SpriteRenderer gsr = ghostGo.AddComponent<SpriteRenderer>();
                gsr.sortingLayerName = "AirUnits";
                gsr.sortingOrder = 60 + i;
                gsr.enabled = false;
                _ghostRenderers.Add(gsr);
            }
        }

        private SpriteRenderer CreateTiledZone(string objName, Vector2 center, Vector2 size, Sprite sprite, Color color, int order)
        {
            GameObject go = new GameObject(objName);
            go.transform.SetParent(transform, false);
            go.transform.position = center;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingLayerName = "Overlay";
            sr.sortingOrder = order;

            if (sprite != null)
            {
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.size = size;
            }
            else
            {
                go.transform.localScale = new Vector3(size.x, size.y, 1f);
            }
            return sr;
        }

        private LineRenderer CreateLine(string objName, float width, bool loop, string sortingLayer, int order)
        {
            EnsureLineMaterial();
            GameObject go = new GameObject(objName);
            go.transform.SetParent(transform, false);

            LineRenderer lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.loop = loop;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.numCapVertices = 4;
            lr.numCornerVertices = 4;
            lr.sharedMaterial = _lineMaterial;
            lr.sortingLayerName = sortingLayer;
            lr.sortingOrder = order;
            lr.enabled = false;
            return lr;
        }

        private static void SetRectPerimeter(LineRenderer lr, Rect r)
        {
            lr.positionCount = 4;
            lr.SetPosition(0, new Vector3(r.xMin, r.yMin, 0f));
            lr.SetPosition(1, new Vector3(r.xMin, r.yMax, 0f));
            lr.SetPosition(2, new Vector3(r.xMax, r.yMax, 0f));
            lr.SetPosition(3, new Vector3(r.xMax, r.yMin, 0f));
        }

        public void ShowForCard(CardData card)
        {
            _activeCard = card;
            if (card == null)
            {
                HideAll();
                return;
            }

            _isVisible = true;

            if (card.CardType == CardType.Spell)
            {
                _ownZoneSr.enabled = false;
                _leftPocketSr.enabled = false;
                _rightPocketSr.enabled = false;
                _enemyLeftBlockedSr.enabled = false;
                _enemyRightBlockedSr.enabled = false;
                _enemyBackBlockedSr.enabled = false;
                _ownBorderLine.enabled = false;
                return;
            }

            _ownZoneSr.enabled = true;
            _ownBorderLine.enabled = true;
            _enemyBackBlockedSr.enabled = true;

            bool leftOpen = false;
            bool rightOpen = false;

            if (card.CardType != CardType.Building && BattleRegistry.Instance != null)
            {
                leftOpen = BattleRegistry.Instance.IsTowerDestroyed(Team.Red, TowerKind.PrincessLeft);
                rightOpen = BattleRegistry.Instance.IsTowerDestroyed(Team.Red, TowerKind.PrincessRight);
            }

            _leftPocketSr.enabled = leftOpen;
            _rightPocketSr.enabled = rightOpen;
            _enemyLeftBlockedSr.enabled = !leftOpen;
            _enemyRightBlockedSr.enabled = !rightOpen;
            _spellArcLine.enabled = false;
        }

        public void UpdateCursorPreview(CardData card, Vector2 worldPos, bool isValid)
        {
            if (card == null || _cursorRoot == null)
                return;

            _cursorRoot.gameObject.SetActive(true);
            _cursorRoot.position = worldPos;

            if (card.CardType == CardType.Spell)
            {
                // Рунічне кільце радіуса заклинання + дуга польоту від Королівської вежі
                _runeRingSr.enabled = true;
                float ringScale = (card.SpellRadius * 2f) / 2.4f;
                _runeRingSr.transform.localScale = Vector3.one * ringScale;

                Color spellCol = card.SpellKind switch
                {
                    SpellEffectKind.HealAura => new Color(0.32f, 1f, 0.58f, 0.85f),
                    SpellEffectKind.FreezeStorm => new Color(0.42f, 0.94f, 1f, 0.88f),
                    _ => new Color(1f, 0.48f, 0.16f, 0.88f)
                };
                _runeRingSr.color = spellCol;

                HideGhosts();
                UpdateSpellArc(ArenaLayout.BlueKingPos, worldPos, spellCol);
            }
            else
            {
                _spellArcLine.enabled = false;
                _runeRingSr.enabled = true;

                // Показуємо радіус атаки (для стрільців/гармати) або компактне тактичне кільце висадки
                float range = (card.UnitData != null && card.UnitData.AttackRange > 1.5f)
                    ? card.UnitData.AttackRange
                    : 1.15f;
                _runeRingSr.transform.localScale = Vector3.one * ((range * 2f) / 2.4f);

                Color tint = isValid
                    ? new Color(0.32f, 1f, 0.64f, 0.78f)
                    : new Color(1f, 0.25f, 0.28f, 0.85f);
                _runeRingSr.color = tint;

                UpdateUnitGhosts(card, isValid);
            }
        }

        private void UpdateUnitGhosts(CardData card, bool isValid)
        {
            if (card.UnitData == null)
            {
                HideGhosts();
                return;
            }

            Sprite unitSprite = card.UnitData.GetBodySprite(Team.Blue);
            int count = Mathf.Clamp(card.SpawnCount, 1, _ghostRenderers.Count);
            float spread = card.SpawnSpread;
            float scale = card.UnitData.VisualScale;

            Color ghostCol = isValid
                ? new Color(0.75f, 1f, 0.88f, 0.72f)
                : new Color(1f, 0.35f, 0.35f, 0.68f);

            for (int i = 0; i < _ghostRenderers.Count; i++)
            {
                SpriteRenderer gsr = _ghostRenderers[i];
                if (i >= count || unitSprite == null)
                {
                    gsr.enabled = false;
                    continue;
                }

                gsr.enabled = true;
                gsr.sprite = unitSprite;
                gsr.color = ghostCol;

                Vector2 offset = Vector2.zero;
                if (count > 1)
                {
                    float xShift = (i - (count - 1) * 0.5f) * spread;
                    offset = new Vector2(xShift, (i % 2 == 0 ? 0.12f : -0.12f));
                }

                float bob = Mathf.Sin(Time.unscaledTime * 6f + i) * 0.06f;
                gsr.transform.localPosition = new Vector3(offset.x, offset.y + bob, 0f);
                gsr.transform.localScale = Vector3.one * scale;
            }
        }

        private void UpdateSpellArc(Vector2 from, Vector2 to, Color color)
        {
            if (_spellArcLine == null) return;
            _spellArcLine.enabled = true;
            const int pts = 18;
            _spellArcLine.positionCount = pts;

            Color startCol = new Color(color.r, color.g, color.b, 0.20f);
            Color endCol = new Color(color.r, color.g, color.b, 0.85f);
            _spellArcLine.startColor = startCol;
            _spellArcLine.endColor = endCol;

            for (int i = 0; i < pts; i++)
            {
                float t = i / (float)(pts - 1);
                Vector2 flat = Vector2.Lerp(from, to, t);
                float arc = Mathf.Sin(t * Mathf.PI) * 1.55f;
                _spellArcLine.SetPosition(i, new Vector3(flat.x, flat.y + arc, 0f));
            }
        }

        private void HideGhosts()
        {
            for (int i = 0; i < _ghostRenderers.Count; i++)
            {
                if (_ghostRenderers[i] != null)
                    _ghostRenderers[i].enabled = false;
            }
        }

        public void HideAll()
        {
            _isVisible = false;
            _activeCard = null;

            if (_ownZoneSr != null) _ownZoneSr.enabled = false;
            if (_leftPocketSr != null) _leftPocketSr.enabled = false;
            if (_rightPocketSr != null) _rightPocketSr.enabled = false;
            if (_enemyLeftBlockedSr != null) _enemyLeftBlockedSr.enabled = false;
            if (_enemyRightBlockedSr != null) _enemyRightBlockedSr.enabled = false;
            if (_enemyBackBlockedSr != null) _enemyBackBlockedSr.enabled = false;
            if (_ownBorderLine != null) _ownBorderLine.enabled = false;
            if (_spellArcLine != null) _spellArcLine.enabled = false;
            if (_runeRingSr != null) _runeRingSr.enabled = false;

            HideGhosts();
            if (_cursorRoot != null)
                _cursorRoot.gameObject.SetActive(false);
        }

        private static void SetAlpha(SpriteRenderer sr, float alpha)
        {
            if (sr == null || !sr.enabled) return;
            Color c = sr.color;
            c.a = alpha;
            sr.color = c;
        }

        private static void EnsureLineMaterial()
        {
            if (_lineMaterial != null) return;
            Shader sh = Shader.Find("Sprites/Default");
            if (sh != null)
                _lineMaterial = new Material(sh);
        }
    }
}
