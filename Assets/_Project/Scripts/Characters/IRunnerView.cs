using UnityEngine;

namespace Deathrun
{
    // A futó kifelé látható állapota, csak olvasásra.
    // A megjelenítés (animátor, később a bot-szenzorok saját-állapot része) ezen keresztül olvas,
    // így nem függ attól, hogy a futót helyben a RunnerController szimulálja,
    // vagy később a hálózatról érkező adat írja le.
    public interface IRunnerView
    {
        RunnerState State { get; }
        bool IsGrounded { get; }
        bool IsOnWall { get; }
        // -1 = bal oldalt van fal, 1 = jobb oldalt, 0 = nincs
        int WallSide { get; }
        Vector2 Velocity { get; }
        int AirJumpsLeft { get; }
    }
}
