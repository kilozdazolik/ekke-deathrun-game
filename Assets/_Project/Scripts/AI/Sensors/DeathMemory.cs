using System.Collections.Generic;
using UnityEngine;

// Hol haltak meg futók. Minden bot ugyanazt a példányt olvassa, így tanulnak egymástól.
// Egyelőre senki nem tölti; a GameManager fogja.
public class DeathMemory
{
    public static DeathMemory Shared { get; private set; } = new DeathMemory();

    private readonly List<Vector2> _positions = new List<Vector2>();

    public IReadOnlyList<Vector2> Positions => _positions;

    public void Report(Vector2 position) => _positions.Add(position);

    public void Clear() => _positions.Clear();

    // Kikapcsolt domain reload mellett a statikus mező megmaradna két Play között.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetShared()
    {
        Shared = new DeathMemory();
    }
}
