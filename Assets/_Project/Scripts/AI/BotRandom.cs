namespace Deathrun
{
    // Egy bot saját véletlenforrása. Ugyanabból a magból mindig ugyanazt a sorozatot adja,
    // és nem keveredik a többi bot vagy a játék többi részének véletlenjével.
    public class BotRandom
    {
        private System.Random _random;

        public BotRandom(int seed)
        {
            Reseed(seed);
        }

        // Helyben cseréli a sorozatot, így akinél már megvan a példány, az is az újat kapja.
        public void Reseed(int seed)
        {
            _random = new System.Random(seed);
        }

        public float Value => (float)_random.NextDouble();

        public float Range(float min, float max) => min + (max - min) * Value;

        // a felső határ is benne van
        public int RangeInclusive(int min, int max) => _random.Next(min, max + 1);

        public bool Chance(float probability) => Value < probability;
    }
}
