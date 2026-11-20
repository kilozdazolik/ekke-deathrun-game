using UnityEngine;

// Közös tervezési keret képkockánként: sok botnál ne fusson egy képkockában több drága keresés.
// Aki kimarad, a következő képkockában próbálja újra; a várakozás belefér a bot reakcióidejébe.
public static class PlanningBudget
{
    public const float FrameMilliseconds = 2f;
    // Ennyi várakozás után akkor is sorra kerül, ha a keret elfogyott, hogy senki ne maradjon ki tartósan,
    // de csak ha ebben a képkockában még nem volt keresés: különben a kör elején mindenki egyszerre jönne.
    public const float MaxWait = 0.1f;

    private static int _frame = -1;
    private static float _spent;
    private static int _searchesThisFrame;

    // mérésekhez
    public static float LastFrameMilliseconds { get; private set; }
    public static float PeakFrameMilliseconds { get; private set; }
    public static int Searches { get; private set; }
    public static int Reuses { get; private set; }
    public static int Deferrals { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _frame = -1;
        _spent = 0f;
        _searchesThisFrame = 0;
        ResetStats();
    }

    public static void ResetStats()
    {
        LastFrameMilliseconds = PeakFrameMilliseconds = 0f;
        Searches = Reuses = Deferrals = 0;
    }

    public static bool TrySearch(float waitingSince)
    {
        Roll();
        bool waitedLong = Time.time - waitingSince >= MaxWait;
        if (_spent < FrameMilliseconds || (waitedLong && _searchesThisFrame == 0))
        {
            Searches++;
            _searchesThisFrame++;
            return true;
        }

        Deferrals++;
        return false;
    }

    public static void CountReuse() => Reuses++;

    public static void Spend(float milliseconds)
    {
        Roll();
        _spent += milliseconds;
        PeakFrameMilliseconds = Mathf.Max(PeakFrameMilliseconds, _spent);
    }

    private static void Roll()
    {
        if (_frame == Time.frameCount) return;

        LastFrameMilliseconds = _spent;
        _frame = Time.frameCount;
        _spent = 0f;
        _searchesThisFrame = 0;
    }
}
