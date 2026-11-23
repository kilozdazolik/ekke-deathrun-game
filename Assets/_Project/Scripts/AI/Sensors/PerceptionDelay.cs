using UnityEngine;

namespace Deathrun
{
    // Reakcióidő-sor: a külvilágról készült pillanatképeket késleltetve adja tovább,
    // a bot saját állapotát és a célpontot viszont mindig frissen.
    public class PerceptionDelay
    {
        // 20 Hz-es méréssel 0,75 s-nyi kép fér el, ez bőven fedi a reakcióidőket
        private const int Capacity = 16;

        private readonly BotPerception[] _frames = new BotPerception[Capacity];
        private int _newest = -1;
        private int _count;

        public PerceptionDelay()
        {
            for (int i = 0; i < Capacity; i++)
                _frames[i] = new BotPerception();
        }

        public void Clear()
        {
            _count = 0;
            _newest = -1;
        }

        // a distanceScale a mérési hiba: a bot talpától mért vízszintes távolságok ennyiszeresét látja
        public void Push(BotPerception current, float distanceScale)
        {
            _newest = (_newest + 1) % Capacity;
            if (_count < Capacity) _count++;

            BotPerception frame = _frames[_newest];
            frame.CopyFrom(current);
            Distort(frame, distanceScale);
        }

        public void Compose(BotPerception current, float delay, BotPerception target)
        {
            BotPerception frame = Find(current.Time - delay);
            target.CopyFrom(frame ?? current);

            target.Time = current.Time;
            target.IsSensing = current.IsSensing;
            target.Self = current.Self;
            target.Target = current.Target;

            if (frame != null)
                AgeTimers(ref target.Hazard, current.Time - frame.Time);
        }

        // a legújabb kép, amely legalább ilyen régi; ha mind újabb, a legrégebbi
        private BotPerception Find(float time)
        {
            if (_count == 0) return null;

            BotPerception oldest = null;
            for (int i = 0; i < _count; i++)
            {
                BotPerception frame = _frames[(_newest - i + Capacity) % Capacity];
                if (frame.Time <= time) return frame;
                oldest = frame;
            }

            return oldest;
        }

        // a bot a régen látott visszaszámlálást fejben továbbszámolja
        private static void AgeTimers(ref HazardInfo hazard, float age)
        {
            if (!hazard.HasHazard) return;

            if (hazard.IsActive && !float.IsPositiveInfinity(hazard.TimeUntilSafe))
                hazard.TimeUntilSafe = Mathf.Max(0f, hazard.TimeUntilSafe - age);

            if (!hazard.IsActive && !float.IsPositiveInfinity(hazard.EarliestActivation))
                hazard.EarliestActivation = Mathf.Max(0f, hazard.EarliestActivation - age);
        }

        private static void Distort(BotPerception p, float scale)
        {
            if (Mathf.Approximately(scale, 1f)) return;

            float originX = p.Self.Feet.x;

            for (int i = 0; i < p.TerrainCount; i++)
                p.Terrain[i].Point.x = Scale(p.Terrain[i].Point.x, originX, scale);

            p.Obstacle.Point.x = Scale(p.Obstacle.Point.x, originX, scale);
            p.Hazard.Min.x = Scale(p.Hazard.Min.x, originX, scale);
            p.Hazard.Max.x = Scale(p.Hazard.Max.x, originX, scale);
        }

        private static float Scale(float x, float originX, float scale)
        {
            return originX + (x - originX) * scale;
        }
    }
}
