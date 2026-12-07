using UnityEngine;

namespace ArcaneTowers.Core
{
    /// <summary>
    /// Єдине джерело координат 2D-арени, мостів, башт, зон висадки та маршрутів.
    /// </summary>
    public static class ArenaLayout
    {
        // Ігрове поле (у світових координатах Unity 2D, 1 unit = 100 px)
        public const float ArenaHalfWidth = 6.0f;
        public const float ArenaHalfHeight = 10.0f;

        // Річка по центру арени
        public const float RiverHalfHeight = 0.85f;

        // Центри лівого та правого мостів
        public const float LeftLaneX = -3.2f;
        public const float RightLaneX = 3.2f;
        public const float BridgeHalfWidth = 1.05f;

        // Позиції башт Синіх (гравець, знизу)
        public static readonly Vector2 BlueKingPos = new Vector2(0f, -8.0f);
        public static readonly Vector2 BlueLeftPrincessPos = new Vector2(LeftLaneX, -5.4f);
        public static readonly Vector2 BlueRightPrincessPos = new Vector2(RightLaneX, -5.4f);

        // Позиції башт Червоних (ШІ, зверху)
        public static readonly Vector2 RedKingPos = new Vector2(0f, 8.0f);
        public static readonly Vector2 RedLeftPrincessPos = new Vector2(LeftLaneX, 5.4f);
        public static readonly Vector2 RedRightPrincessPos = new Vector2(RightLaneX, 5.4f);

        // Межі висадки по Y
        public const float OwnMinY = -9.1f;
        public const float OwnMaxY = -1.15f;
        public const float PocketMaxY = 3.8f; // Відкрита зона на ворожій половині після знищення Вежі Принцеси

        public static float GetLaneX(Lane lane) => lane == Lane.Left ? LeftLaneX : RightLaneX;

        public static Lane GetNearestLane(float x) => x <= 0f ? Lane.Left : Lane.Right;

        public static Vector2 GetTowerPosition(Team team, TowerKind kind)
        {
            if (team == Team.Blue)
            {
                return kind switch
                {
                    TowerKind.PrincessLeft => BlueLeftPrincessPos,
                    TowerKind.PrincessRight => BlueRightPrincessPos,
                    _ => BlueKingPos
                };
            }

            return kind switch
            {
                TowerKind.PrincessLeft => RedLeftPrincessPos,
                TowerKind.PrincessRight => RedRightPrincessPos,
                _ => RedKingPos
            };
        }

        public static bool IsInsideArena(Vector2 point)
        {
            return point.x >= -ArenaHalfWidth + 0.35f &&
                   point.x <= ArenaHalfWidth - 0.35f &&
                   point.y >= -ArenaHalfHeight + 0.45f &&
                   point.y <= ArenaHalfHeight - 0.45f;
        }

        public static bool IsInRiver(Vector2 point)
        {
            if (Mathf.Abs(point.y) > RiverHalfHeight)
                return false;

            bool onLeftBridge = Mathf.Abs(point.x - LeftLaneX) <= BridgeHalfWidth;
            bool onRightBridge = Mathf.Abs(point.x - RightLaneX) <= BridgeHalfWidth;
            return !onLeftBridge && !onRightBridge;
        }

        public static Vector2 ClampToArena(Vector2 point)
        {
            return new Vector2(
                Mathf.Clamp(point.x, -ArenaHalfWidth + 0.45f, ArenaHalfWidth - 0.45f),
                Mathf.Clamp(point.y, -ArenaHalfHeight + 0.55f, ArenaHalfHeight - 0.55f)
            );
        }

        /// <summary>
        /// Повертає точку входу на найближчий міст для наземних юнітів.
        /// </summary>
        public static Vector2 GetBridgePoint(Lane lane, float yOffset = 0f)
        {
            return new Vector2(GetLaneX(lane), yOffset);
        }

        /// <summary>
        /// Повертає список waypoint-ів по дорозі до ворожої Вежі Принцеси, а потім до Короля.
        /// </summary>
        public static Vector2[] BuildLaneWaypoints(Team team, Lane lane)
        {
            float lx = GetLaneX(lane);
            if (team == Team.Blue)
            {
                return new[]
                {
                    new Vector2(lx, -1.2f),
                    new Vector2(lx, 1.2f),
                    new Vector2(lx, 5.4f),
                    RedKingPos
                };
            }

            return new[]
            {
                new Vector2(lx, 1.2f),
                new Vector2(lx, -1.2f),
                new Vector2(lx, -5.4f),
                BlueKingPos
            };
        }
    }
}
