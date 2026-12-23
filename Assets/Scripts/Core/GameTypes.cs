using System;
using UnityEngine;

namespace ArcaneTowers.Core
{
    public enum Team
    {
        Player = 0,
        AI = 1
    }

    public enum LaneId
    {
        Left = 0,
        Right = 1
    }

    public enum UnitDomain
    {
        Ground = 0,
        Air = 1,
        Building = 2
    }

    [Flags]
    public enum TargetTypeMask
    {
        None = 0,
        Ground = 1 << 0,
        Air = 1 << 1,
        Building = 1 << 2,
        GroundAndAir = Ground | Air,
        GroundAndBuilding = Ground | Building,
        All = Ground | Air | Building
    }

    public enum BuildingType
    {
        MainFortress = 0,
        DefenseTower = 1
    }

    public interface ITargetable
    {
        Team Team { get; }
        UnitDomain Domain { get; }
        bool IsAlive { get; }
        Vector3 Position { get; }
        float BodyRadius { get; }
        ArcaneTowers.Gameplay.Health Health { get; }
        Transform Transform { get; }
    }
}
