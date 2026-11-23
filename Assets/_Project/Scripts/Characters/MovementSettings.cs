using UnityEngine;

namespace Deathrun
{
    // A futó mozgásának hangolható értékei egy közös, újrahasznosítható assetben.
    // A RunnerController ebből olvas; később a bot-szenzorok és a tervező is innen tudják,
    // mekkorát ugrik és milyen gyorsan fut egy futó.
    [CreateAssetMenu(fileName = "RunnerMovement", menuName = "Deathrun/Movement Settings")]
    public class MovementSettings : ScriptableObject
    {
        [Header("Run")]
        [field: SerializeField] public float MoveSpeed { get; private set; } = 7f;
        [field: SerializeField] public float CrouchSpeed { get; private set; } = 3f;

        [Header("Jump")]
        [field: SerializeField] public float JumpForce { get; private set; } = 5f;
        // a földről indított ugráson felül ennyi levegőben ugrás jár (1 = dupla ugrás)
        [field: SerializeField] public int MaxAirJumps { get; private set; } = 1;

        [Header("Collider")]
        [field: SerializeField] public float StandHeight { get; private set; } = 1.8f;
        [field: SerializeField] public float CrouchHeight { get; private set; } = 0.9f;

        [Header("Slide")]
        // ennél gyorsabb futásból csúszik, lassabból guggol
        [field: SerializeField] public float SlideStartSpeed { get; private set; } = 5f;
        [field: SerializeField] public float SlideBoost { get; private set; } = 1.2f;
        [field: SerializeField] public float SlideDeceleration { get; private set; } = 6f;
        // csúszásból ugrásnál (long jump) a függőleges erő szorzója
        [field: SerializeField] public float SlideJumpMultiplier { get; private set; } = 0.75f;

        [Header("Wall")]
        // vízszintes tengely: falon töltött idő (s), függőleges: maximális csúszási sebesség
        [field: SerializeField] public AnimationCurve WallSlideSpeedOverTime { get; private set; } = new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(1.5f, 0f),
            new Keyframe(2f, 2f), new Keyframe(3f, 4f), new Keyframe(5f, 10f));
        // ennyi idő után már nem fékez a fal, szabadon esik
        [field: SerializeField] public float WallFreeFallTime { get; private set; } = 5f;
        [field: SerializeField] public Vector2 WallJumpForce { get; private set; } = new Vector2(8f, 12f);
        // falugrás után ennyi ideig nem lehet irányítani, hogy tényleg elrugaszkodjon a faltól
        [field: SerializeField] public float WallJumpControlLock { get; private set; } = 0.2f;

        [Header("Checks")]
        [field: SerializeField] public float GroundCheckRadius { get; private set; } = 0.15f;
        [field: SerializeField] public float WallCheckRadius { get; private set; } = 0.1f;
        // eddig fix 0.25f volt a CanStandUp()-ban
        [field: SerializeField] public float CeilingCheckRadius { get; private set; } = 0.25f;
    }
}
