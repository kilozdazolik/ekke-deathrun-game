using UnityEngine;

// A többi bot-komponens már az Awake-ben olvassa, ezért előttük kell ébrednie.
[DefaultExecutionOrder(-100)]
public class BotIdentity : MonoBehaviour
{
    [SerializeField] private int baseSeed = 12345;

    private static int _spawnCounter;

    public int Index { get; private set; }
    public BotRandom Random { get; private set; }

    // Kikapcsolt domain reload mellett a statikus mező megmaradna két Play között.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSpawnCounter()
    {
        _spawnCounter = 0;
    }

    private void Awake()
    {
        Index = _spawnCounter++;
        // minden bot más sorozatot kap, de futásról futásra ugyanazt
        Random = new BotRandom(unchecked(baseSeed * 397 ^ Index));
    }
}
