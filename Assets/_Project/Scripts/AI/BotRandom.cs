// Egy bot saját véletlenforrása. Ugyanabból a magból mindig ugyanazt a sorozatot adja,
// és nem keveredik a többi bot vagy a játék többi részének véletlenjével.
public class BotRandom
{
    private readonly System.Random _random;

    public BotRandom(int seed)
    {
        _random = new System.Random(seed);
    }

    public float Value => (float)_random.NextDouble();

    public float Range(float min, float max) => min + (max - min) * Value;

    public bool Chance(float probability) => Value < probability;
}
