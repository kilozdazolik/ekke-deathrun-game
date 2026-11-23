using UnityEngine;

namespace Deathrun
{
    // A többi bot-komponens már az Awake-ben olvassa, ezért előttük kell ébrednie.
    [DefaultExecutionOrder(-100)]
    public class BotIdentity : MonoBehaviour
    {
        // csak akkor számít, ha nincs GameManager, ami körönként új magot ad
        [SerializeField] private int baseSeed = 12345;
        // a GameManager felülírhatja; üresen az alapprofil
        [SerializeField] private BotProfile profile;

        private static int _spawnCounter;

        public int Index { get; private set; }
        public BotRandom Random { get; private set; }
        public BotProfile Profile => profile != null ? profile : BotProfile.Default;

        public void SetProfile(BotProfile newProfile)
        {
            profile = newProfile;
        }

        // Kikapcsolt domain reload mellett a statikus mező megmaradna két Play között.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSpawnCounter()
        {
            _spawnCounter = 0;
        }

        private void Awake()
        {
            Index = _spawnCounter++;
            Random = new BotRandom(SeedFor(baseSeed));
        }

        public void Reseed(int roundSeed)
        {
            Random.Reseed(SeedFor(roundSeed));
        }

        // minden bot más sorozatot kap, de ugyanarra a magra mindig ugyanazt
        private int SeedFor(int seed)
        {
            return unchecked(seed * 397 ^ Index);
        }
    }
}
