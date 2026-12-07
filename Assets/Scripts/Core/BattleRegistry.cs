using System.Collections.Generic;
using UnityEngine;
using ArcaneTowers.Combat;
using ArcaneTowers.Towers;
using ArcaneTowers.Units;

namespace ArcaneTowers.Core
{
    /// <summary>
    /// Центральний реєстр бойових об'єктів (юнітів, башт та снарядів) без FindObjectsByType в Update.
    /// </summary>
    public class BattleRegistry : MonoBehaviour
    {
        public static BattleRegistry Instance { get; private set; }

        private readonly List<TowerController> _towers = new List<TowerController>(8);
        private readonly List<UnitController> _units = new List<UnitController>(64);
        private readonly List<IDamageable> _damageables = new List<IDamageable>(72);
        private readonly List<Projectile2D> _projectiles = new List<Projectile2D>(48);

        public IReadOnlyList<TowerController> Towers => _towers;
        public IReadOnlyList<UnitController> Units => _units;
        public IReadOnlyList<IDamageable> Damageables => _damageables;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void RegisterTower(TowerController tower)
        {
            if (tower == null) return;
            if (!_towers.Contains(tower)) _towers.Add(tower);
            if (!_damageables.Contains(tower)) _damageables.Add(tower);
        }

        public void UnregisterTower(TowerController tower)
        {
            if (tower == null) return;
            _towers.Remove(tower);
            _damageables.Remove(tower);
        }

        public void RegisterUnit(UnitController unit)
        {
            if (unit == null) return;
            if (!_units.Contains(unit)) _units.Add(unit);
            if (!_damageables.Contains(unit)) _damageables.Add(unit);
        }

        public void UnregisterUnit(UnitController unit)
        {
            if (unit == null) return;
            _units.Remove(unit);
            _damageables.Remove(unit);
        }

        public TowerController GetTower(Team team, TowerKind kind)
        {
            for (int i = 0; i < _towers.Count; i++)
            {
                TowerController t = _towers[i];
                if (t != null && t.Team == team && t.Kind == kind)
                    return t;
            }
            return null;
        }

        public bool IsTowerDestroyed(Team team, TowerKind kind)
        {
            TowerController t = GetTower(team, kind);
            return t == null || !t.IsAlive;
        }

        public float GetTotalTowerHealth(Team team)
        {
            float total = 0f;
            for (int i = 0; i < _towers.Count; i++)
            {
                TowerController t = _towers[i];
                if (t != null && t.Team == team && t.IsAlive)
                    total += t.CurrentHealth;
            }
            return total;
        }

        public int GetDestroyedEnemyTowersCount(Team attackerTeam)
        {
            Team enemyTeam = attackerTeam == Team.Blue ? Team.Red : Team.Blue;
            int destroyed = 0;
            for (int i = 0; i < _towers.Count; i++)
            {
                TowerController t = _towers[i];
                if (t != null && t.Team == enemyTeam && !t.IsAlive)
                    destroyed++;
            }
            return destroyed;
        }

        public void RegisterProjectile(Projectile2D projectile)
        {
            if (projectile != null && !_projectiles.Contains(projectile))
                _projectiles.Add(projectile);
        }

        public void UnregisterProjectile(Projectile2D projectile)
        {
            if (projectile != null)
                _projectiles.Remove(projectile);
        }

        public void ClearAllProjectiles()
        {
            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                if (_projectiles[i] != null)
                    Destroy(_projectiles[i].gameObject);
            }
            _projectiles.Clear();
        }

        /// <summary>
        /// Знищує всіх живих юнітів та активні снаряди на полі при перезапуску матчу.
        /// </summary>
        public void ClearAllUnits()
        {
            ClearAllProjectiles();
            for (int i = _units.Count - 1; i >= 0; i--)
            {
                if (_units[i] != null)
                    Destroy(_units[i].gameObject);
            }
            _units.Clear();
            _damageables.RemoveAll(d => d == null || d is UnitController);
        }
    }
}
