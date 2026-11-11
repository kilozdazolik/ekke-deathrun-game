using UnityEngine;

public struct TargetInfo
{
    public bool HasTarget;
    public Vector2 Position;
    public float HorizontalDistance;
    // -1 = balra, 1 = jobbra
    public int Direction;
    // közbenső útvonalpontnál hamis
    public bool IsFinish;
}

public struct SelfInfo
{
    public Vector2 Position;
    public Vector2 Feet;
    // a következő célpont iránya, nem a mozgásé
    public int Facing;
    public RunnerState State;
    public bool IsGrounded;
    public bool IsOnWall;
    public int WallSide;
    public Vector2 Velocity;
    public int AirJumpsLeft;

    // A MovementSettings-ből számolt értékek, sík talajra.
    // A levegőugrásos távok felső becslések: a levegőugrás a földet érés előtti pillanatban indul.
    public float JumpHeight;
    public float DoubleJumpHeight;
    public float JumpDistance;
    public float DoubleJumpDistance;
    public float LongJumpDistance;
    public float LongDoubleJumpDistance;
    public float MaxJumpDistance;
}

public struct GroundInfo
{
    public bool HasGround;
    public float Distance;
    // a találat a Hazard layeren van
    public bool Deadly;
}

public struct TerrainSample
{
    public bool HasGround;
    // Világkoordináta, hogy a késleltetett pillanatképben se avuljon el, miközben a bot továbbfut.
    // Talaj nélkül a sugár alja.
    public Vector2 Point;
    public bool Deadly;
    public Clearance Headroom;
}

// A legközelebbi szilárd akadály a bot előtt.
public struct ObstacleInfo
{
    public bool HasObstacle;
    // az akadály bot felőli oldala
    public Vector2 Point;
    // Crouching = csak guggolómagasság fölött van akadály, át lehet csúszni alatta
    public Clearance Clearance;
    // Csak Blocked esetén érvényes. Ha az akadály magasabb, mint amit a futó át tud ugrani,
    // a legnagyobb ugrásmagasság fölötti értéket ad.
    public float TopY;
}

public struct WallInfo
{
    public bool HasLeft;
    public bool HasRight;
    // fal nélkül a sugár vége
    public Vector2 LeftPoint;
    public Vector2 RightPoint;
}

// A legközelebbi veszély (Hazard layer) a bot előtt. A már végleg ártalmatlan csapda nem számít.
public struct HazardInfo
{
    public bool HasHazard;
    // a veszély befoglaló téglalapja
    public Vector2 Min;
    public Vector2 Max;

    public bool IsActive;
    // Csak ha IsActive: ennyi idő múlva biztonságos. Végtelen = állandó veszély (például láva).
    public float TimeUntilSafe;
    // Csak ha nem aktív: legkorábban ennyi idő múlva lehet veszélyes. 0 = bármikor elsüthetik.
    public float EarliestActivation;
}

// Helyek a bot előtt, ahol baj történhet: még elsüthető csapda, vagy ahol korábban futó halt meg.
public struct SuspiciousInfo
{
    public bool HasTrap;
    public Vector2 TrapPosition;
    public bool HasDeathSpot;
    public Vector2 DeathSpot;
    public int DeathCount;
}

// Pillanatkép arról, amit a bot éppen észlel. A szenzorok írják, a tervező olvassa.
public class BotPerception
{
    public const int MaxTerrainSamples = 32;

    public float Time;
    // hamis, ha a bot halott vagy célba ért
    public bool IsSensing;

    public TargetInfo Target;
    public SelfInfo Self;
    public GroundInfo GroundBelow;

    // a bot előtti talaj, a nézési irányban távolodva; csak az első TerrainCount elem érvényes
    public readonly TerrainSample[] Terrain = new TerrainSample[MaxTerrainSamples];
    public int TerrainCount;

    public ObstacleInfo Obstacle;
    public WallInfo Walls;
    public HazardInfo Hazard;
    public SuspiciousInfo Suspicious;

    // A reakcióidő-sor ezzel másol pillanatképet új objektum létrehozása nélkül.
    public void CopyFrom(BotPerception other)
    {
        Time = other.Time;
        IsSensing = other.IsSensing;
        Target = other.Target;
        Self = other.Self;
        GroundBelow = other.GroundBelow;

        TerrainCount = other.TerrainCount;
        System.Array.Copy(other.Terrain, Terrain, other.TerrainCount);

        Obstacle = other.Obstacle;
        Walls = other.Walls;
        Hazard = other.Hazard;
        Suspicious = other.Suspicious;
    }
}
