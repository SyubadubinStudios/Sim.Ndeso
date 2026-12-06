using SimNdeso.Core.Models;

namespace SimNdeso.Core.Models;

/// <summary>
/// Compact value-type tile state stored contiguously in a flat array for CPU cache efficiency.
/// </summary>
public struct TileData
{
    public TerrainType Terrain;
    public byte Elevation;          // 0 = river bed, 1 = lowland, 2 = plain, 3 = highland, 4 = volcano foot
    public byte RwId;               // 1..4 (RW 01 - RW 04)
    public byte RtId;               // 1..8
    public BuildingType Building;
    public byte BuildingLevel;      // 1..3
    public byte Condition;          // 0..100
    public byte RoadMask;           // 4-bit N/E/S/W connectivity bitmask
    public byte IrrigationMask;     // 4-bit N/E/S/W connectivity bitmask
    public float GrowthProgress;    // 0..1 crop/construction progress
    public float LightCoverage;     // 0..100
    public float SecurityCoverage;  // 0..100
    public float MysticalAura;      // 0..100
    public float IrrigationCoverage;// 0..100
    public float LandValue;         // 0..100
    public bool HasCropCircle;
    public bool IsFlooded;
    public float BuildAnimTimer;    // >0 for pop-in bounce animation

    public readonly bool IsWalkable =>
        Terrain != TerrainType.River || Building is BuildingType.JalanTanah or BuildingType.JalanAspal;

    public readonly bool HasBuilding => Building != BuildingType.None;
}
