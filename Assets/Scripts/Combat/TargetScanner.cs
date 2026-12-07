using System.Collections.Generic;
using UnityEngine;
using ArcaneTowers.Core;

namespace ArcaneTowers.Combat
{
    /// <summary>
    /// Пошук найближчих допустимих цілей через 2D-фізику без зайвих алокацій пам'яті.
    /// </summary>
    public static class TargetScanner
    {
        private static readonly Collider2D[] ColliderBuffer = new Collider2D[48];
        private static readonly ContactFilter2D AllFilter = new ContactFilter2D
        {
            useTriggers = true,
            useLayerMask = false,
            useDepth = false
        };

        public static bool IsValidTarget(Team attackerTeam, TargetDomain domain, IDamageable candidate)
        {
            if (candidate == null || !candidate.IsAlive) return false;
            if (candidate.Team == attackerTeam) return false;

            return domain switch
            {
                TargetDomain.GroundOnly => !candidate.IsFlying,
                TargetDomain.GroundAndAir => true,
                TargetDomain.BuildingsOnly => candidate.IsBuilding,
                _ => false
            };
        }

        public static IDamageable FindNearestTarget(Vector2 origin, float radius, Team attackerTeam, TargetDomain domain)
        {
            int hits = Physics2D.OverlapCircle(origin, radius, AllFilter, ColliderBuffer);
            IDamageable best = null;
            float bestDistSqr = float.MaxValue;

            for (int i = 0; i < hits; i++)
            {
                Collider2D col = ColliderBuffer[i];
                if (col == null) continue;

                IDamageable target = col.GetComponent<IDamageable>();
                if (target == null)
                    target = col.GetComponentInParent<IDamageable>();

                if (!IsValidTarget(attackerTeam, domain, target))
                    continue;

                float distSqr = (target.Position - origin).sqrMagnitude;
                if (distSqr < bestDistSqr)
                {
                    bestDistSqr = distSqr;
                    best = target;
                }
            }

            return best;
        }

        public static void FindTargetsInRadius(
            Vector2 center,
            float radius,
            Team attackerTeam,
            TargetDomain domain,
            List<IDamageable> results)
        {
            results.Clear();
            int hits = Physics2D.OverlapCircle(center, radius, AllFilter, ColliderBuffer);

            for (int i = 0; i < hits; i++)
            {
                Collider2D col = ColliderBuffer[i];
                if (col == null) continue;

                IDamageable target = col.GetComponent<IDamageable>();
                if (target == null)
                    target = col.GetComponentInParent<IDamageable>();

                if (!IsValidTarget(attackerTeam, domain, target))
                    continue;

                if (!results.Contains(target))
                    results.Add(target);
            }
        }

        public static void FindHealableAlliesInRadius(
            Vector2 center,
            float radius,
            Team casterTeam,
            List<IHealable> results)
        {
            results.Clear();
            int hits = Physics2D.OverlapCircle(center, radius, AllFilter, ColliderBuffer);

            for (int i = 0; i < hits; i++)
            {
                Collider2D col = ColliderBuffer[i];
                if (col == null) continue;

                IHealable ally = col.GetComponent<IHealable>();
                if (ally == null)
                    ally = col.GetComponentInParent<IHealable>();

                if (ally == null || !ally.IsAlive || !ally.CanBeHealed || ally.Team != casterTeam)
                    continue;

                if (!results.Contains(ally))
                    results.Add(ally);
            }
        }
    }
}
