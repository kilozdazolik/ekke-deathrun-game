namespace Deathrun
{
    public readonly struct ManeuverKey
    {
        public readonly float Time;
        public readonly float Move;
        public readonly bool Jump;
        public readonly bool Slide;

        public ManeuverKey(float time, float move, bool jump = false, bool slide = false)
        {
            Time = time;
            Move = move;
            Jump = jump;
            Slide = slide;
        }
    }

    // Rövid input-forgatókönyv (például "ugrás, majd 0,35 s múlva levegőugrás").
    // A tervező ezt szimulálja előre, a BotBrain pedig ugyanígy játssza le.
    public class Maneuver
    {
        public string Name { get; }
        public ManeuverKey[] Keys { get; }
        // ennyi ideig biztosan tart, utána a következő döntési pontnál (talaj, fal) véget ér
        public float MinDuration { get; }
        public bool HasJump { get; }
        // ilyenkor a futó amúgy is a cél felé fut tovább, nem kell külön lejátszani
        public bool IsPlainRun { get; }

        public Maneuver(string name, float minDuration, bool isPlainRun, params ManeuverKey[] keys)
        {
            Name = name;
            Keys = keys;
            IsPlainRun = isPlainRun;

            float last = 0f;
            foreach (ManeuverKey key in keys)
            {
                if (key.Jump) HasJump = true;
                if (key.Time > last) last = key.Time;
            }

            MinDuration = System.Math.Max(minDuration, last);
        }

        // a legutóbbi kulcs iránya és csúszása; az ugrás csak abban a pillanatban számít, amikor a kulcs elindul
        public ManeuverKey InputAt(float time)
        {
            ManeuverKey current = Keys[0];
            for (int i = 1; i < Keys.Length && Keys[i].Time <= time; i++)
                current = Keys[i];

            return current;
        }

        public bool IsOver(float elapsed, bool grounded, bool onWall, bool leftGround)
        {
            if (elapsed < MinDuration) return false;
            if (onWall) return true;
            return grounded && (!HasJump || leftGround);
        }
    }
}
