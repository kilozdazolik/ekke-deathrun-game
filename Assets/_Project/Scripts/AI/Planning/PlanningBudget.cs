using UnityEngine;

namespace Deathrun
{
    // Közös tervezési keret képkockánként: sok botnál se fusson egy képkockában túl sok keresés.
    // A keresések időszeleteket kapnak, és a következő képkockában ott folytatják, ahol abbahagyták.
    public static class PlanningBudget
    {
        public const float FrameMilliseconds = 2f;
        // Aki ennyi ideje nem kapott szeletet, akkor is kap egy kicsit, ha a keret elfogyott,
        // de képkockánként csak egy ilyen van: különben a kör elején mindenki egyszerre jönne.
        public const float MaxWait = 0.1f;
        public const float MinSliceMilliseconds = 0.5f;

        private static int _frame = -1;
        private static float _spent;
        private static bool _guardUsed;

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
            _guardUsed = false;
            ResetStats();
        }

        public static void ResetStats()
        {
            LastFrameMilliseconds = PeakFrameMilliseconds = 0f;
            Searches = Reuses = Deferrals = 0;
        }

        // ennyi milliszekundumot kereshet most; 0, ha ebben a képkockában már nem jut neki
        public static float Slice(float waitingSince)
        {
            Roll();
            float remaining = FrameMilliseconds - _spent;
            if (remaining >= MinSliceMilliseconds) return remaining;

            if (!_guardUsed && Time.time - waitingSince >= MaxWait)
            {
                _guardUsed = true;
                return MinSliceMilliseconds;
            }

            Deferrals++;
            return 0f;
        }

        public static void CountSearch() => Searches++;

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
            _guardUsed = false;
        }
    }
}
