using ArcaneTowers.Core;
using UnityEngine;

namespace ArcaneTowers.Systems
{
    public class LaneWaypoints : MonoBehaviour
    {
        [SerializeField] private LaneId laneId = LaneId.Left;
        [SerializeField] private Transform[] playerToAiWaypoints;
        [SerializeField] private BoxCollider2D playerSpawnZone;
        [SerializeField] private BoxCollider2D aiSpawnZone;

        public LaneId LaneId => laneId;
        public Transform[] PlayerToAiWaypoints => playerToAiWaypoints;
        public BoxCollider2D PlayerSpawnZone => playerSpawnZone;
        public BoxCollider2D AiSpawnZone => aiSpawnZone;

        public void Configure(
            LaneId id,
            Transform[] waypoints,
            BoxCollider2D playerZone,
            BoxCollider2D aiZone)
        {
            laneId = id;
            playerToAiWaypoints = waypoints;
            playerSpawnZone = playerZone;
            aiSpawnZone = aiZone;
        }

        public Vector3[] GetRoutePositions(Team team)
        {
            if (playerToAiWaypoints == null || playerToAiWaypoints.Length == 0)
            {
                return System.Array.Empty<Vector3>();
            }

            int count = playerToAiWaypoints.Length;
            Vector3[] positions = new Vector3[count];

            if (team == Team.Player)
            {
                for (int i = 0; i < count; i++)
                {
                    positions[i] = playerToAiWaypoints[i] != null ? playerToAiWaypoints[i].position : Vector3.zero;
                }
            }
            else
            {
                for (int i = 0; i < count; i++)
                {
                    Transform wp = playerToAiWaypoints[count - 1 - i];
                    positions[i] = wp != null ? wp.position : Vector3.zero;
                }
            }

            return positions;
        }

        public bool ContainsSpawnPoint(Team team, Vector2 worldPoint)
        {
            BoxCollider2D zone = team == Team.Player ? playerSpawnZone : aiSpawnZone;
            return zone != null && zone.OverlapPoint(worldPoint);
        }

        public Vector3 GetDefaultSpawnPoint(Team team)
        {
            BoxCollider2D zone = team == Team.Player ? playerSpawnZone : aiSpawnZone;
            return zone != null ? zone.bounds.center : transform.position;
        }

        private void OnDrawGizmos()
        {
            if (playerToAiWaypoints == null || playerToAiWaypoints.Length < 2)
            {
                return;
            }

            Gizmos.color = laneId == LaneId.Left
                ? new Color(0f, 0.71f, 0.85f, 0.85f)
                : new Color(0.88f, 0.69f, 0.36f, 0.85f);

            for (int i = 0; i < playerToAiWaypoints.Length; i++)
            {
                if (playerToAiWaypoints[i] == null) continue;
                Gizmos.DrawSphere(playerToAiWaypoints[i].position, 0.16f);
                if (i + 1 < playerToAiWaypoints.Length && playerToAiWaypoints[i + 1] != null)
                {
                    Gizmos.DrawLine(playerToAiWaypoints[i].position, playerToAiWaypoints[i + 1].position);
                }
            }
        }
    }
}
