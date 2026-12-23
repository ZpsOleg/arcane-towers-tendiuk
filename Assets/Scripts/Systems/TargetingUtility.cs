using System.Collections.Generic;
using ArcaneTowers.Core;
using UnityEngine;

namespace ArcaneTowers.Systems
{
    /// <summary>
    /// Central registry and targeting helper for all combat entities (buildings and units).
    /// Enforces team separation and domain/target-mask rules.
    /// </summary>
    public static class TargetingUtility
    {
        private static readonly List<ITargetable> ActiveTargets = new List<ITargetable>(64);

        public static IReadOnlyList<ITargetable> AllActiveTargets => ActiveTargets;

        public static void Register(ITargetable target)
        {
            if (target != null && !ActiveTargets.Contains(target))
            {
                ActiveTargets.Add(target);
            }
        }

        public static void Unregister(ITargetable target)
        {
            if (target != null)
            {
                ActiveTargets.Remove(target);
            }
        }

        public static void Clear()
        {
            ActiveTargets.Clear();
        }

        public static bool IsValidTarget(ITargetable candidate, Team attackerTeam, TargetTypeMask allowedTargets)
        {
            if (candidate == null || !candidate.IsAlive)
            {
                return false;
            }

            if (candidate.Team == attackerTeam)
            {
                return false;
            }

            return MatchesDomain(candidate.Domain, allowedTargets);
        }

        public static bool MatchesDomain(UnitDomain domain, TargetTypeMask mask)
        {
            return domain switch
            {
                UnitDomain.Ground => (mask & TargetTypeMask.Ground) != 0,
                UnitDomain.Air => (mask & TargetTypeMask.Air) != 0,
                UnitDomain.Building => (mask & TargetTypeMask.Building) != 0,
                _ => false
            };
        }

        public static ITargetable FindNearestValidTarget(
            Vector3 origin,
            float range,
            Team attackerTeam,
            TargetTypeMask allowedTargets)
        {
            float rangeSqr = range * range;
            ITargetable nearest = null;
            float bestDistSqr = float.MaxValue;

            for (int i = ActiveTargets.Count - 1; i >= 0; i--)
            {
                ITargetable candidate = ActiveTargets[i];
                if (candidate == null || (candidate is UnityEngine.Object unityObj && unityObj == null))
                {
                    ActiveTargets.RemoveAt(i);
                    continue;
                }

                if (!IsValidTarget(candidate, attackerTeam, allowedTargets))
                {
                    continue;
                }

                Vector3 delta = candidate.Position - origin;
                delta.z = 0f;
                float distSqr = delta.sqrMagnitude;
                if (distSqr <= rangeSqr && distSqr < bestDistSqr)
                {
                    bestDistSqr = distSqr;
                    nearest = candidate;
                }
            }

            return nearest;
        }
    }
}
