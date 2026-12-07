using UnityEngine;
using ArcaneTowers.Data;

namespace ArcaneTowers.Core
{
    /// <summary>
    /// Валідатор зон висадки карт на арені.
    /// Враховує тип карти (військо / споруда / заклинання), річку та відкриті зони після знищення Веж Принцес.
    /// </summary>
    public static class DeploymentValidator
    {
        public static bool CanDeploy(Team team, CardData card, Vector2 worldPoint, BattleRegistry registry)
        {
            if (card == null) return false;
            if (!ArenaLayout.IsInsideArena(worldPoint)) return false;

            // Заклинання можна застосовувати будь-де на арені
            if (card.CardType == CardType.Spell)
                return true;

            bool isFlying = card.UnitData != null && card.UnitData.IsFlying;
            if (!isFlying && ArenaLayout.IsInRiver(worldPoint))
                return false;

            // Захисні споруди ставляться лише на своїй половині
            if (card.CardType == CardType.Building)
                return IsOnOwnHalf(team, worldPoint.y);

            // Війська: своя половина завжди відкрита
            if (IsOnOwnHalf(team, worldPoint.y))
                return true;

            // Відкрита зона (pocket) на ворожій половині після знищення відповідної Вежі Принцеси
            if (registry == null) return false;

            Team enemyTeam = team == Team.Blue ? Team.Red : Team.Blue;
            bool leftPocketOpen = registry.IsTowerDestroyed(enemyTeam, TowerKind.PrincessLeft);
            bool rightPocketOpen = registry.IsTowerDestroyed(enemyTeam, TowerKind.PrincessRight);

            if (IsInEnemyPocketY(team, worldPoint.y))
            {
                if (worldPoint.x <= 0f && leftPocketOpen) return true;
                if (worldPoint.x >= 0f && rightPocketOpen) return true;
            }

            return false;
        }

        public static bool IsOnOwnHalf(Team team, float y)
        {
            if (team == Team.Blue)
                return y >= ArenaLayout.OwnMinY && y <= ArenaLayout.OwnMaxY;

            return y <= -ArenaLayout.OwnMinY && y >= -ArenaLayout.OwnMaxY;
        }

        private static bool IsInEnemyPocketY(Team team, float y)
        {
            if (team == Team.Blue)
                return y >= ArenaLayout.RiverHalfHeight + 0.25f && y <= ArenaLayout.PocketMaxY;

            return y <= -(ArenaLayout.RiverHalfHeight + 0.25f) && y >= -ArenaLayout.PocketMaxY;
        }
    }
}
