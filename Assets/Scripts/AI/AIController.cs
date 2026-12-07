using UnityEngine;
using ArcaneTowers.Core;
using ArcaneTowers.Data;
using ArcaneTowers.Towers;
using ArcaneTowers.Units;

namespace ArcaneTowers.AI
{
    /// <summary>
    /// Комп'ютерний противник із 3 рівнями складності (Звичайний / Тактичний / Майстер).
    /// Грає за тими самими правилами: власний ManaSystem, власна колода CardDeckBuffer і DeploymentValidator.
    /// </summary>
    public class AIController : MonoBehaviour
    {
        private AIDifficulty _difficulty = AIDifficulty.Tactical;
        private CardDeckBuffer _deck;
        private IManaProvider _mana;
        private BattleSpawnService _spawnService;
        private IBattleStateProvider _battleState;
        private float _decisionTimer;

        public void InitializeAI(
            AIDifficulty difficulty,
            CardDeckBuffer deck,
            IManaProvider mana,
            BattleSpawnService spawner,
            IBattleStateProvider battleState)
        {
            _difficulty = difficulty;
            _deck = deck;
            _mana = mana;
            _spawnService = spawner;
            _battleState = battleState;
            _decisionTimer = 1.6f;
        }

        private void Update()
        {
            if (_battleState == null || !_battleState.IsBattleActive)
                return;

            if (_deck == null || _mana == null || _spawnService == null)
                return;

            _decisionTimer -= Time.deltaTime;
            if (_decisionTimer > 0f)
                return;

            EvaluateAndAct();
            _decisionTimer = GetNextDecisionInterval();
        }

        private float GetNextDecisionInterval()
        {
            float baseInterval = _difficulty switch
            {
                AIDifficulty.Normal => Random.Range(2.4f, 3.6f),
                AIDifficulty.Tactical => Random.Range(1.4f, 2.3f),
                AIDifficulty.Master => Random.Range(0.95f, 1.55f),
                _ => 2.0f
            };
            return _battleState.IsDoubleElixir ? baseInterval * 0.72f : baseInterval;
        }

        private void EvaluateAndAct()
        {
            int bestSlot = -1;
            Vector2 bestPos = Vector2.zero;
            float bestScore = float.MinValue;

            // Оцінка загроз на власній половині (Y > 0 для Червоних)
            FindThreats(out int leftThreats, out int rightThreats, out Vector2 clusterPos, out int clusterCount);
            FindWoundedAllies(out Vector2 woundedPos, out int woundedCount);
            Lane attackLane = ChoosePreferredAttackLane();

            for (int slot = 0; slot < CardDeckBuffer.HandSize; slot++)
            {
                CardData card = _deck.GetCardInSlot(slot);
                if (card == null || !_mana.HasEnoughMana(card.ManaCost))
                    continue;

                float score = 0f;
                Vector2 candidatePos;

                if (card.CardType == CardType.Spell)
                {
                    if (card.IsHealingSpell)
                    {
                        if (woundedCount < 2 && _difficulty != AIDifficulty.Normal)
                            continue;

                        candidatePos = woundedCount > 0 ? woundedPos : new Vector2(ArenaLayout.GetLaneX(attackLane), 2.5f);
                        score = woundedCount * 28f + (_difficulty == AIDifficulty.Master ? 12f : 0f);
                    }
                    else if (card.IsFreezeSpell)
                    {
                        if (clusterCount >= 2)
                        {
                            candidatePos = clusterPos;
                            score = 44f + clusterCount * 20f;
                        }
                        else if (TryGetAliveEnemyTowerTarget(attackLane, true, out Vector2 freezeTowerPos)
                                 && HasFriendlyUnitNear(freezeTowerPos, 5.5f))
                        {
                            candidatePos = freezeTowerPos;
                            score = 38f;
                        }
                        else
                        {
                            continue;
                        }
                    }
                    else
                    {
                        // Вогняна Куля по скупченню ворогів або по живій ворожій башті
                        if (clusterCount >= 2)
                        {
                            candidatePos = clusterPos;
                            score = 45f + clusterCount * 22f;
                        }
                        else if (_difficulty == AIDifficulty.Normal && TryGetAliveEnemyTowerTarget(attackLane, false, out Vector2 fireballTowerPos))
                        {
                            candidatePos = fireballTowerPos;
                            score = 18f;
                        }
                        else
                        {
                            continue;
                        }
                    }
                }
                else if (card.CardType == CardType.Building)
                {
                    // Гармата ставиться в центрі своєї половини для захисту
                    bool underAttack = (leftThreats + rightThreats) > 0;
                    float xShift = leftThreats > rightThreats ? -1.4f : (rightThreats > leftThreats ? 1.4f : 0f);
                    candidatePos = new Vector2(xShift, 3.6f);
                    score = underAttack ? 58f : 14f;
                }
                else
                {
                    // Військо: захист або атака
                    Lane chosenLane = attackLane;
                    bool defending = false;

                    if (_difficulty != AIDifficulty.Normal && (leftThreats > 0 || rightThreats > 0))
                    {
                        chosenLane = leftThreats >= rightThreats ? Lane.Left : Lane.Right;
                        defending = true;
                    }

                    float laneX = ArenaLayout.GetLaneX(chosenLane) + Random.Range(-0.55f, 0.55f);
                    float spawnY;

                    if (defending)
                    {
                        spawnY = Random.Range(3.2f, 5.2f);
                        score = 42f + (leftThreats + rightThreats) * 10f;
                    }
                    else
                    {
                        bool isTank = card.UnitData != null && card.UnitData.MaxHealth >= 1000f;
                        spawnY = isTank ? 6.2f : Random.Range(1.6f, 3.4f);
                        score = 26f + card.ManaCost * 4f;
                    }

                    candidatePos = new Vector2(laneX, spawnY);
                }

                // Накопичення еліксиру на Майстрі (не витрачати все одразу без загрози)
                if (_difficulty == AIDifficulty.Master && leftThreats == 0 && rightThreats == 0 && _mana.CurrentMana < 6.5f)
                {
                    score -= 24f;
                }

                // Невелика випадковість, щоб ШІ не був шаблонним
                score += Random.Range(-6f, 6f);

                if (score > bestScore && DeploymentValidator.CanDeploy(Team.Red, card, candidatePos, BattleRegistry.Instance))
                {
                    bestScore = score;
                    bestSlot = slot;
                    bestPos = candidatePos;
                }
            }

            if (bestSlot >= 0 && bestScore > 10f)
            {
                _spawnService.TryPlayCard(Team.Red, bestSlot, bestPos, _deck, _mana, _battleState);
            }
        }

        private Lane ChoosePreferredAttackLane()
        {
            if (_difficulty == AIDifficulty.Normal || BattleRegistry.Instance == null)
                return Random.value < 0.5f ? Lane.Left : Lane.Right;

            TowerController leftBlue = BattleRegistry.Instance.GetTower(Team.Blue, TowerKind.PrincessLeft);
            TowerController rightBlue = BattleRegistry.Instance.GetTower(Team.Blue, TowerKind.PrincessRight);

            float leftHp = (leftBlue != null && leftBlue.IsAlive) ? leftBlue.CurrentHealth : float.MaxValue;
            float rightHp = (rightBlue != null && rightBlue.IsAlive) ? rightBlue.CurrentHealth : float.MaxValue;

            if (Mathf.Approximately(leftHp, rightHp))
                return Random.value < 0.5f ? Lane.Left : Lane.Right;

            return leftHp < rightHp ? Lane.Left : Lane.Right;
        }

        private bool TryGetAliveEnemyTowerTarget(Lane preferredLane, bool requireActive, out Vector2 towerPos)
        {
            towerPos = Vector2.zero;
            if (BattleRegistry.Instance == null)
                return false;

            TowerKind primary = preferredLane == Lane.Left ? TowerKind.PrincessLeft : TowerKind.PrincessRight;
            TowerKind secondary = preferredLane == Lane.Left ? TowerKind.PrincessRight : TowerKind.PrincessLeft;

            TowerKind[] candidates = { primary, secondary, TowerKind.King };
            for (int i = 0; i < candidates.Length; i++)
            {
                TowerController tower = BattleRegistry.Instance.GetTower(Team.Blue, candidates[i]);
                if (tower != null && tower.IsAlive && (!requireActive || tower.IsActive))
                {
                    towerPos = tower.Position;
                    return true;
                }
            }

            return false;
        }

        private bool HasFriendlyUnitNear(Vector2 position, float radius)
        {
            if (BattleRegistry.Instance == null)
                return false;

            float radiusSq = radius * radius;
            var units = BattleRegistry.Instance.Units;
            for (int i = 0; i < units.Count; i++)
            {
                UnitController u = units[i];
                if (u != null && u.IsAlive && u.Team == Team.Red && (u.Position - position).sqrMagnitude <= radiusSq)
                    return true;
            }

            return false;
        }

        private void FindThreats(out int leftCount, out int rightCount, out Vector2 bestClusterPos, out int bestClusterCount)
        {
            leftCount = 0;
            rightCount = 0;
            bestClusterPos = Vector2.zero;
            bestClusterCount = 0;

            if (BattleRegistry.Instance == null) return;

            var units = BattleRegistry.Instance.Units;
            for (int i = 0; i < units.Count; i++)
            {
                UnitController u = units[i];
                if (u == null || !u.IsAlive || u.Team != Team.Blue) continue;

                if (u.Position.y > -0.5f)
                {
                    if (u.Position.x <= 0f) leftCount++;
                    else rightCount++;
                }

                // Рахуємо скупчення ворогів навколо цього юніта для Вогняної Кулі
                int nearby = 0;
                for (int j = 0; j < units.Count; j++)
                {
                    UnitController other = units[j];
                    if (other == null || !other.IsAlive || other.Team != Team.Blue) continue;
                    if (Vector2.Distance(u.Position, other.Position) <= 2.3f)
                        nearby++;
                }

                if (nearby > bestClusterCount)
                {
                    bestClusterCount = nearby;
                    bestClusterPos = u.Position;
                }
            }
        }

        private void FindWoundedAllies(out Vector2 center, out int count)
        {
            center = Vector2.zero;
            count = 0;

            if (BattleRegistry.Instance == null) return;

            var units = BattleRegistry.Instance.Units;
            Vector2 sum = Vector2.zero;
            for (int i = 0; i < units.Count; i++)
            {
                UnitController u = units[i];
                if (u == null || !u.IsAlive || !u.CanBeHealed || u.Team != Team.Red) continue;
                if (u.CurrentHealth < u.MaxHealth * 0.78f)
                {
                    sum += u.Position;
                    count++;
                }
            }

            if (count > 0)
                center = sum / count;
        }
    }
}
