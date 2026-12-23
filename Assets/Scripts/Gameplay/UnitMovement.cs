using ArcaneTowers.Core;
using ArcaneTowers.Systems;
using UnityEngine;

namespace ArcaneTowers.Gameplay
{
    public class UnitMovement : MonoBehaviour
    {
        private const float LeftBridgeX = -3.12f;
        private const float RightBridgeX = 3.12f;
        private const float BridgeHalfWidth = 0.64f;
        private const float RiverHalfHeight = 0.82f;

        [SerializeField] private float waypointReachRadius = 0.22f;

        private static int nextTieBreakerId;
        private int tieBreakerId;
        private Unit unit;
        private Vector3[] route = System.Array.Empty<Vector3>();
        private int currentWaypointIndex;

        public bool IsMovingThisFrame { get; private set; }
        public int CurrentWaypointIndex => currentWaypointIndex;
        public bool HasReachedEndOfRoute => route == null || currentWaypointIndex >= route.Length;

        public void Initialize(Unit owner, LaneWaypoints lane)
        {
            tieBreakerId = ++nextTieBreakerId;
            unit = owner;
            if (lane != null)
            {
                route = lane.GetRoutePositions(owner.Team);
                currentWaypointIndex = FindFirstForwardWaypointIndex(owner.transform.position, owner.Team, route);
            }
            else
            {
                route = System.Array.Empty<Vector3>();
                currentWaypointIndex = 0;
            }
        }

        public void ResetFrameMoveState()
        {
            IsMovingThisFrame = false;
        }

        public void MoveTowards(Vector3 targetPosition)
        {
            if (unit == null || unit.Data == null)
            {
                return;
            }

            Vector3 current = transform.position;
            Vector3 navTarget = ResolveGroundNavigationTarget(current, targetPosition);
            Vector3 toTarget = navTarget - current;
            toTarget.z = 0f;

            float dist = toTarget.magnitude;
            if (dist <= 0.001f)
            {
                IsMovingThisFrame = false;
                return;
            }

            float step = unit.Data.moveSpeed * Time.deltaTime;
            Vector3 nextPos;
            if (step >= dist)
            {
                nextPos = new Vector3(navTarget.x, navTarget.y, current.z);
            }
            else
            {
                Vector3 dir = toTarget / dist;
                Vector3 separation = ComputeAlliedSeparation(current);
                nextPos = current + (dir * step) + (separation * (Time.deltaTime * 0.55f));
                unit.FaceDirection(dir);
            }

            nextPos.x = Mathf.Clamp(nextPos.x, -5.55f, 5.55f);
            nextPos.y = Mathf.Clamp(nextPos.y, -5.35f, 5.35f);
            nextPos = ClampOutOfRiver(current, nextPos);
            nextPos.z = current.z;
            transform.position = nextPos;

            IsMovingThisFrame = true;
        }

        private static bool IsOnBridge(float x)
        {
            return Mathf.Abs(x - LeftBridgeX) <= BridgeHalfWidth ||
                   Mathf.Abs(x - RightBridgeX) <= BridgeHalfWidth;
        }

        private Vector3 ResolveGroundNavigationTarget(Vector3 current, Vector3 desiredTarget)
        {
            if (unit == null || unit.Domain != UnitDomain.Ground)
            {
                return desiredTarget;
            }

            // If ground unit is currently crossing a bridge, keep it aligned inside the bridge until clear of the river
            if (Mathf.Abs(current.y) < RiverHalfHeight && IsOnBridge(current.x))
            {
                float activeBridgeX = current.x < 0f ? LeftBridgeX : RightBridgeX;
                if (Mathf.Abs(desiredTarget.x - activeBridgeX) > BridgeHalfWidth)
                {
                    float exitY = desiredTarget.y >= current.y ? (RiverHalfHeight + 0.18f) : -(RiverHalfHeight + 0.18f);
                    return new Vector3(activeBridgeX, exitY, current.z);
                }
            }

            bool belowRiver = current.y <= -RiverHalfHeight + 0.02f;
            bool aboveRiver = current.y >= RiverHalfHeight - 0.02f;
            bool crossesRiver = (belowRiver && desiredTarget.y > -RiverHalfHeight) ||
                                (aboveRiver && desiredTarget.y < RiverHalfHeight);

            if (!crossesRiver)
            {
                return desiredTarget;
            }

            // Route ground units through the nearest bridge instead of cutting straight across the chasm
            float bridgeX = current.x < 0f ? LeftBridgeX : RightBridgeX;
            if (Mathf.Abs(current.x - bridgeX) > BridgeHalfWidth * 0.72f)
            {
                float bankY = belowRiver ? -(RiverHalfHeight + 0.12f) : (RiverHalfHeight + 0.12f);
                return new Vector3(bridgeX, bankY, current.z);
            }

            return new Vector3(bridgeX, desiredTarget.y, current.z);
        }

        private Vector3 ClampOutOfRiver(Vector3 current, Vector3 nextPos)
        {
            if (unit == null || unit.Domain != UnitDomain.Ground)
            {
                return nextPos;
            }

            if (Mathf.Abs(nextPos.y) < RiverHalfHeight && !IsOnBridge(nextPos.x))
            {
                if (Mathf.Abs(current.y) >= RiverHalfHeight - 0.02f)
                {
                    // Prevent stepping off the riverbank into the impassable chasm
                    nextPos.y = current.y >= 0f ? RiverHalfHeight : -RiverHalfHeight;
                }
                else if (IsOnBridge(current.x))
                {
                    // Prevent sliding sideways off a bridge into the chasm
                    float bridgeCenter = current.x < 0f ? LeftBridgeX : RightBridgeX;
                    nextPos.x = Mathf.Clamp(nextPos.x, bridgeCenter - BridgeHalfWidth, bridgeCenter + BridgeHalfWidth);
                }
            }

            return nextPos;
        }

        private Vector3 ComputeAlliedSeparation(Vector3 currentPos)
        {
            if (unit == null)
            {
                return Vector3.zero;
            }

            const float minSpacing = 0.36f;
            const float minSpacingSqr = minSpacing * minSpacing;
            var targets = TargetingUtility.AllActiveTargets;
            Vector3 push = Vector3.zero;

            for (int i = 0; i < targets.Count; i++)
            {
                ITargetable other = targets[i];
                if (ReferenceEquals(other, unit) || other == null || !other.IsAlive)
                {
                    continue;
                }

                if (other.Team != unit.Team || other.Domain != unit.Domain)
                {
                    continue;
                }

                Vector3 away = currentPos - other.Position;
                away.z = 0f;
                float sqr = away.sqrMagnitude;
                if (sqr < minSpacingSqr)
                {
                    if (sqr < 0.0001f)
                    {
                        float jitter = (tieBreakerId & 1) == 0 ? 1f : -1f;
                        push += new Vector3(jitter, 0f, 0f);
                    }
                    else
                    {
                        float d = Mathf.Sqrt(sqr);
                        push += (away / d) * ((minSpacing - d) / minSpacing);
                    }
                }
            }

            return Vector3.ClampMagnitude(push, 1.0f);
        }

        public void AdvanceAlongWaypoints()
        {
            if (route == null || route.Length == 0 || currentWaypointIndex >= route.Length)
            {
                IsMovingThisFrame = false;
                return;
            }

            Vector3 wp = route[currentWaypointIndex];
            Vector3 delta = wp - transform.position;
            delta.z = 0f;

            if (delta.sqrMagnitude <= waypointReachRadius * waypointReachRadius)
            {
                currentWaypointIndex++;
                if (currentWaypointIndex >= route.Length)
                {
                    IsMovingThisFrame = false;
                    return;
                }
                wp = route[currentWaypointIndex];
            }

            MoveTowards(wp);
        }

        private static int FindFirstForwardWaypointIndex(Vector3 spawnPos, Team team, Vector3[] waypoints)
        {
            if (waypoints == null || waypoints.Length == 0)
            {
                return 0;
            }

            // Player advances toward +Y, AI advances toward -Y.
            // Pick the first waypoint strictly ahead of spawnPos along the team's forward axis.
            for (int i = 0; i < waypoints.Length; i++)
            {
                if (team == Team.Player && waypoints[i].y > spawnPos.y + 0.15f)
                {
                    return i;
                }

                if (team == Team.AI && waypoints[i].y < spawnPos.y - 0.15f)
                {
                    return i;
                }
            }

            return waypoints.Length - 1;
        }
    }
}
