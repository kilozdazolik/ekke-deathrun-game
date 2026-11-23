using System.Collections.Generic;

namespace Deathrun
{
    public enum ManeuverContext { Ground, Air, Wall }

    // A tervező által kipróbált manőverek döntési pontonként. Iránytól függnek, ezért irányonként egyszer készülnek el.
    public static class ManeuverLibrary
    {
        // a levegőugrás lehetséges időpontjai az elrugaszkodás után
        private static readonly float[] AirJumpTimes = { 0.2f, 0.35f, 0.5f };
        private static readonly float[] WallAirJumpTimes = { 0.35f, 0.55f };
        // a falugrás után eddig nem lehet irányítani (MovementSettings.WallJumpControlLock), utána kormányoz
        private const float AfterWallLock = 0.22f;
        private const float RunStep = 0.2f;
        private const float SlideBeforeJump = 0.2f;
        private const float SlideTime = 0.6f;
        private const float CruiseTime = 0.5f;

        private static readonly Maneuver CruiseRight = new Maneuver("cruise", CruiseTime, true, new ManeuverKey(0f, 1f));
        private static readonly Maneuver CruiseLeft = new Maneuver("cruise", CruiseTime, true, new ManeuverKey(0f, -1f));

        private static readonly Dictionary<int, Maneuver[]> Cache = new Dictionary<int, Maneuver[]>();

        // sima futás egy darabig: ha ez biztonságos, nem kell keresni
        public static Maneuver Cruise(int direction) => direction > 0 ? CruiseRight : CruiseLeft;

        // direction: a cél iránya; wallSide: melyik oldalon van a fal (csak falon)
        public static Maneuver[] For(ManeuverContext context, int direction, int wallSide, bool hasAirJump)
        {
            int key = ((int)context * 3 + (direction + 1)) * 3 + (wallSide + 1);
            key = key * 2 + (hasAirJump ? 1 : 0);

            if (!Cache.TryGetValue(key, out Maneuver[] maneuvers))
            {
                maneuvers = context switch
                {
                    ManeuverContext.Ground => Ground(direction),
                    ManeuverContext.Air => Air(direction, hasAirJump),
                    _ => Wall(wallSide)
                };
                Cache[key] = maneuvers;
            }

            return maneuvers;
        }

        private static Maneuver[] Ground(int d)
        {
            var list = new List<Maneuver>
            {
                new Maneuver("run", RunStep, true, new ManeuverKey(0f, d)),
                new Maneuver("back", RunStep, false, new ManeuverKey(0f, -d)),
                new Maneuver("jump", 0.05f, false, new ManeuverKey(0f, d, true)),
                new Maneuver("jump-back", 0.05f, false, new ManeuverKey(0f, -d, true)),
                new Maneuver("jump-up", 0.05f, false, new ManeuverKey(0f, 0f, true)),
                new Maneuver("slide", SlideTime, false, new ManeuverKey(0f, d, false, true)),
                new Maneuver("long", 0.05f, false,
                    new ManeuverKey(0f, d, false, true), new ManeuverKey(SlideBeforeJump, d, true)),
                new Maneuver("long-double", 0.05f, false,
                    new ManeuverKey(0f, d, false, true), new ManeuverKey(SlideBeforeJump, d, true),
                    new ManeuverKey(SlideBeforeJump + 0.35f, d, true))
            };

            foreach (float t in AirJumpTimes)
                list.Add(new Maneuver($"double@{t:0.##}", 0.05f, false,
                    new ManeuverKey(0f, d, true), new ManeuverKey(t, d, true)));

            list.Add(new Maneuver("double-back", 0.05f, false,
                new ManeuverKey(0f, -d, true), new ManeuverKey(0.35f, -d, true)));

            return list.ToArray();
        }

        private static Maneuver[] Air(int d, bool hasAirJump)
        {
            var list = new List<Maneuver>
            {
                new Maneuver("air-keep", 0.05f, true, new ManeuverKey(0f, d)),
                new Maneuver("air-stop", 0.05f, false, new ManeuverKey(0f, 0f)),
                new Maneuver("air-back", 0.05f, false, new ManeuverKey(0f, -d))
            };

            if (hasAirJump)
            {
                list.Add(new Maneuver("air-jump", 0.05f, false, new ManeuverKey(0f, d, true)));
                list.Add(new Maneuver("air-jump-back", 0.05f, false, new ManeuverKey(0f, -d, true)));
                list.Add(new Maneuver("air-jump-later", 0.05f, false,
                    new ManeuverKey(0f, d), new ManeuverKey(0.15f, d, true)));
            }

            return list.ToArray();
        }

        // Falugrásnál az első pillanatban a fal felé kell nyomni, különben a futó nincs falon, és nem ugrik.
        private static Maneuver[] Wall(int w)
        {
            var list = new List<Maneuver>
            {
                new Maneuver("wall-back", AfterWallLock + 0.1f, false,
                    new ManeuverKey(0f, w, true), new ManeuverKey(AfterWallLock, w)),
                new Maneuver("wall-away", AfterWallLock + 0.1f, false,
                    new ManeuverKey(0f, w, true), new ManeuverKey(AfterWallLock, -w)),
                new Maneuver("wall-drift", AfterWallLock + 0.1f, false,
                    new ManeuverKey(0f, w, true), new ManeuverKey(0.04f, 0f)),
                new Maneuver("wall-away-double", 0.05f, false,
                    new ManeuverKey(0f, w, true), new ManeuverKey(AfterWallLock, -w),
                    new ManeuverKey(0.45f, -w, true)),
                new Maneuver("release", 0.1f, false, new ManeuverKey(0f, -w))
            };

            foreach (float t in WallAirJumpTimes)
                list.Add(new Maneuver($"wall-back-double@{t:0.##}", 0.05f, false,
                    new ManeuverKey(0f, w, true), new ManeuverKey(AfterWallLock, w), new ManeuverKey(t, w, true)));

            return list.ToArray();
        }
    }
}
