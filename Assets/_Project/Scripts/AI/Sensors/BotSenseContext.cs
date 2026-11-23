using UnityEngine;

namespace Deathrun
{
    // A szenzorok ezen keresztül érik el a botot és a világot.
    public class BotSenseContext
    {
        public Transform Transform { get; set; }
        public IRunnerView View { get; set; }
        public RunnerController Controller { get; set; }
        public MovementSettings Settings { get; set; }
        public Rigidbody2D Body { get; set; }
        public Collider2D BodyCollider { get; set; }
        public FinishLine Finish { get; set; }
        public Rect FinishArea { get; set; }
        public Trap[] Traps { get; set; }
        // a csapdák összes collidere, és melyik csapdához tartozik
        public Collider2D[] TrapColliders { get; set; }
        public Trap[] TrapColliderOwners { get; set; }
        public DeathMemory Deaths { get; set; }
        public float SightMultiplier { get; set; } = 1f;
        // a Traps tömbbel párhuzamos: melyik csapdáról tud a bot, mielőtt elsütnék
        public bool[] KnownTraps { get; set; }

        public ContactFilter2D GroundFilter { get; set; }
        public ContactFilter2D HazardFilter { get; set; }
        public ContactFilter2D GroundAndHazardFilter { get; set; }
        public LayerMask GroundLayer { get; set; }
        public LayerMask HazardLayer { get; set; }

        public bool KnowsTrap(int index)
        {
            return KnownTraps == null || KnownTraps[index];
        }

        public bool IsHazard(Collider2D collider)
        {
            return (HazardLayer.value & (1 << collider.gameObject.layer)) != 0;
        }
    }
}
