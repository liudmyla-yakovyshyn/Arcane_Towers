using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ArcaneTowers.Audio;
using ArcaneTowers.Combat;
using ArcaneTowers.Core;
using ArcaneTowers.Data;
using ArcaneTowers.VFX;

namespace ArcaneTowers.Spells
{
    /// <summary>
    /// Виконавець 3 типів заклинань із безпечним скасуванням усіх активних корутин і метеорів
    /// при завершенні або перезапуску матчу.
    /// </summary>
    public class SpellExecutor : MonoBehaviour
    {
        public static SpellExecutor Instance { get; private set; }

        [SerializeField] private Sprite fireballProjectileSprite;

        private readonly List<IDamageable> _damageTargets = new List<IDamageable>(24);
        private readonly List<IHealable> _healTargets = new List<IHealable>(24);
        private readonly List<GameObject> _activeSpellObjects = new List<GameObject>(8);

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void SetSprites(Sprite fireballSprite)
        {
            fireballProjectileSprite = fireballSprite;
        }

        /// <summary>
        /// Повністю зупиняє всі активні заклинання (метеори в польоті, аури лікування) при GameOver або Restart.
        /// </summary>
        public void CancelAllSpells()
        {
            StopAllCoroutines();
            for (int i = _activeSpellObjects.Count - 1; i >= 0; i--)
            {
                if (_activeSpellObjects[i] != null)
                    Destroy(_activeSpellObjects[i]);
            }
            _activeSpellObjects.Clear();
        }

        public void CastSpell(Team casterTeam, CardData card, Vector2 targetPos, IBattleStateProvider battleState)
        {
            if (card == null || battleState == null || !battleState.IsBattleActive)
                return;

            switch (card.SpellKind)
            {
                case SpellEffectKind.HealAura:
                    StartCoroutine(ExecuteHealSpell(casterTeam, card, targetPos, battleState));
                    break;
                case SpellEffectKind.FreezeStorm:
                    ExecuteFreezeSpell(casterTeam, card, targetPos, battleState);
                    break;
                default:
                    StartCoroutine(ExecuteFireballSpell(casterTeam, card, targetPos, battleState));
                    break;
            }
        }

        private void ExecuteFreezeSpell(Team casterTeam, CardData card, Vector2 targetPos, IBattleStateProvider battleState)
        {
            if (!battleState.IsBattleActive) return;

            AudioManager.Instance?.PlaySfx(SfxType.FreezeBlast, 0.9f);
            VFXManager.Instance?.SpawnFreezeStorm(targetPos, card.SpellRadius, card.SpellDuration);

            TargetScanner.FindTargetsInRadius(targetPos, card.SpellRadius, casterTeam, TargetDomain.GroundAndAir, _damageTargets);
            for (int i = 0; i < _damageTargets.Count; i++)
            {
                if (!battleState.IsBattleActive) break;
                IDamageable tgt = _damageTargets[i];
                if (tgt == null || !tgt.IsAlive) continue;

                if (card.SpellDamage > 0f)
                    tgt.TakeDamage(card.SpellDamage);

                if (tgt.IsAlive)
                    tgt.ApplyFreeze(card.SpellDuration);
            }
        }

        private IEnumerator ExecuteFireballSpell(Team casterTeam, CardData card, Vector2 targetPos, IBattleStateProvider battleState)
        {
            Vector2 startPos = ArenaLayout.GetTowerPosition(casterTeam, TowerKind.King);
            GameObject meteor = new GameObject("FireballMeteor");
            meteor.transform.position = startPos;
            meteor.transform.localScale = Vector3.one * 0.95f;
            _activeSpellObjects.Add(meteor);

            SpriteRenderer sr = meteor.AddComponent<SpriteRenderer>();
            sr.sprite = fireballProjectileSprite;
            sr.sortingLayerName = "Projectiles";
            sr.sortingOrder = 30;

            float travelDuration = 0.56f;
            float elapsed = 0f;
            while (elapsed < travelDuration)
            {
                if (!battleState.IsBattleActive || meteor == null)
                {
                    if (meteor != null)
                    {
                        _activeSpellObjects.Remove(meteor);
                        Destroy(meteor);
                    }
                    yield break;
                }

                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / travelDuration);
                Vector2 flatPos = Vector2.Lerp(startPos, targetPos, t);
                float arcHeight = Mathf.Sin(t * Mathf.PI) * 1.65f;
                meteor.transform.position = new Vector3(flatPos.x, flatPos.y + arcHeight, 0f);
                meteor.transform.localScale = Vector3.one * (0.95f + Mathf.Sin(t * Mathf.PI) * 0.45f);
                meteor.transform.Rotate(0f, 0f, 360f * Time.deltaTime);
                yield return null;
            }

            if (meteor != null)
            {
                _activeSpellObjects.Remove(meteor);
                Destroy(meteor);
            }

            if (!battleState.IsBattleActive)
                yield break;

            VFXManager.Instance?.SpawnFireballExplosion(targetPos, card.SpellRadius);
            AudioManager.Instance?.PlaySfx(SfxType.FireballBoom, 0.9f);

            TargetScanner.FindTargetsInRadius(targetPos, card.SpellRadius, casterTeam, TargetDomain.GroundAndAir, _damageTargets);
            for (int i = 0; i < _damageTargets.Count; i++)
            {
                if (!battleState.IsBattleActive) break;
                _damageTargets[i]?.TakeDamage(card.SpellDamage);
            }
        }

        private IEnumerator ExecuteHealSpell(Team casterTeam, CardData card, Vector2 targetPos, IBattleStateProvider battleState)
        {
            AudioManager.Instance?.PlaySfx(SfxType.HealChime, 0.85f);
            VFXManager.Instance?.SpawnHealAura(targetPos, card.SpellRadius, card.SpellDuration);

            int ticks = Mathf.Max(1, card.SpellTicks);
            float interval = card.SpellDuration / ticks;

            for (int tick = 0; tick < ticks; tick++)
            {
                if (!battleState.IsBattleActive)
                    yield break;

                TargetScanner.FindHealableAlliesInRadius(targetPos, card.SpellRadius, casterTeam, _healTargets);
                for (int i = 0; i < _healTargets.Count; i++)
                {
                    if (!battleState.IsBattleActive) break;
                    _healTargets[i]?.Heal(card.SpellHealPerTick);
                }

                yield return new WaitForSeconds(interval);
            }
        }
    }
}
