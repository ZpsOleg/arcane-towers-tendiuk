using ArcaneTowers.Audio;
using ArcaneTowers.Core;
using ArcaneTowers.Data;
using ArcaneTowers.Gameplay;
using UnityEngine;

namespace ArcaneTowers.Systems
{
    /// <summary>
    /// Validates lane spawn zones and instantiates units on the battlefield.
    /// </summary>
    public class UnitSpawner : MonoBehaviour
    {
        [SerializeField] private LaneWaypoints leftLane;
        [SerializeField] private LaneWaypoints rightLane;
        [SerializeField] private Transform unitsContainer;
        [SerializeField] private Vector2 arenaMinBounds = new Vector2(-5.4f, -7.2f);
        [SerializeField] private Vector2 arenaMaxBounds = new Vector2(5.4f, 7.2f);

        public LaneWaypoints LeftLane => leftLane;
        public LaneWaypoints RightLane => rightLane;

        public LaneWaypoints GetLane(LaneId laneId)
        {
            return laneId == LaneId.Left ? leftLane : rightLane;
        }

        public bool IsInsideArena(Vector2 worldPoint)
        {
            return worldPoint.x >= arenaMinBounds.x && worldPoint.x <= arenaMaxBounds.x
                && worldPoint.y >= arenaMinBounds.y && worldPoint.y <= arenaMaxBounds.y;
        }

        public bool TryFindValidSpawnLane(Team team, Vector2 worldPoint, out LaneWaypoints matchedLane)
        {
            if (leftLane != null && leftLane.ContainsSpawnPoint(team, worldPoint))
            {
                matchedLane = leftLane;
                return true;
            }

            if (rightLane != null && rightLane.ContainsSpawnPoint(team, worldPoint))
            {
                matchedLane = rightLane;
                return true;
            }

            matchedLane = null;
            return false;
        }

        public Vector3 GetRandomSpawnPointInLane(Team team, LaneId laneId)
        {
            LaneWaypoints lane = GetLane(laneId);
            if (lane == null)
            {
                return Vector3.zero;
            }

            BoxCollider2D zone = team == Team.Player ? lane.PlayerSpawnZone : lane.AiSpawnZone;
            if (zone == null)
            {
                return lane.GetDefaultSpawnPoint(team);
            }

            Bounds b = zone.bounds;
            float x = Random.Range(b.min.x + 0.4f, b.max.x - 0.4f);
            float y = Random.Range(b.min.y + 0.3f, b.max.y - 0.3f);
            return new Vector3(x, y, 0f);
        }

        public Unit SpawnUnit(UnitData data, Team team, LaneWaypoints lane, Vector3 worldPosition)
        {
            if (data == null || data.prefab == null)
            {
                return null;
            }

            worldPosition.z = 0f;
            Unit instance = Instantiate(data.prefab, worldPosition, Quaternion.identity, unitsContainer);
            instance.name = $"{team}_{data.unitId}";
            instance.Initialize(data, team, lane);

            VFXManager.Instance?.PlaySpawnEffect(worldPosition, team);
            AudioManager.Instance?.PlaySfx(SfxType.CardDeploy);
            return instance;
        }
    }
}
