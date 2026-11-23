using System.Collections.Generic;
using UnityEngine;

namespace Deathrun
{
    // Talajon állva eldönti, kell-e most ugrani, csúszni vagy várni. Levegőben nem dönt.
    [System.Serializable]
    public class RuleBasedPlanner : IBotPlanner
    {
        // a képességeinek csak ekkora részére számít, hogy maradjon tartalék
        [SerializeField] private float safetyFactor = 0.85f;
        [SerializeField] private float gapTakeoffDistance = 0.6f;
        [SerializeField] private float hazardWaitDistance = 1.5f;
        [SerializeField] private float slideStartDistance = 1.2f;
        [SerializeField] private float waitPadding = 0.2f;

        [Header("Caution")]
        // ilyen messze a gyanús hely előtt dönti el, hogy megáll-e
        [SerializeField] private float cautionDistance = 2.5f;
        // az egymáshoz ennyire közeli gyanús helyek egynek számítanak
        [SerializeField] private float spotRadius = 1.5f;
        // a csapda zónájának széle előtt ennyivel áll meg: a test fele és egy kis tartalék
        [SerializeField] private float trapClearance = 0.5f;

        private const float BodyHalfWidth = 0.35f;
        // a szenzorok 20 Hz-en frissülnek, ennyit halad a futó két mérés között
        private const float SenseLag = 0.4f;
        private const float HeadMargin = 0.15f;
        private const float LandingInset = 0.3f;
        private const float FloorTolerance = 0.1f;
        private const float MinTriggerDistance = 0.05f;

        private BotProfile _profile;
        private BotRandom _random;
        // pozitív = korábban cselekszik, negatív = később; akciónként újrasorsolva
        private float _timingOffset;
        // ahol már döntött a megállásról, ott ebben az életben nem dönt újra
        private readonly List<float> _handledSpots = new List<float>();

        public void Begin(BotProfile profile, BotRandom random)
        {
            _profile = profile;
            _random = random;
            _handledSpots.Clear();
            RollTiming();
        }

        public BotDecision Plan(BotPerception p, MovementSettings settings, float gravity)
        {
            if (!p.Self.IsGrounded) return BotDecision.None;

            BotDecision decision = Decide(p, settings, gravity);
            if (decision.HasAction) RollTiming();

            return decision;
        }

        // A várakozó és óvatos szabályok külön is hívhatók: a SimulationPlanner ezeket megtartja,
        // csak a mozgást (ugrás, csúszás) dönti el szimulációval.
        public bool TryCaution(BotPerception p, out BotDecision decision)
        {
            decision = BotDecision.None;
            if (!p.Self.IsGrounded) return false;

            if (!TryWaitForHazard(p, out decision) && !TryBeCautious(p, out decision)) return false;

            RollTiming();
            return true;
        }

        private BotDecision Decide(BotPerception p, MovementSettings settings, float gravity)
        {
            JumpModel jump = new JumpModel(settings, gravity, p.Self.JumpHeight);

            if (TryWaitForHazard(p, out BotDecision decision)) return decision;
            if (TryBeCautious(p, out decision)) return decision;
            if (TryCrossGap(p, jump, out decision)) return decision;
            if (TryClearObstacle(p, jump, out decision)) return decision;
            if (TrySlideUnder(p, settings, out decision)) return decision;

            return BotDecision.None;
        }

        // Akciónként sorsol, nem képkockánként: különben a sok sorsolásból mindig a legkorábbi nyerne.
        private void RollTiming()
        {
            float inaccuracy = _profile != null ? _profile.Inaccuracy : 0f;
            _timingOffset = _random != null ? _random.Range(-inaccuracy, inaccuracy) : 0f;
        }

        private float Trigger(float distance)
        {
            return Mathf.Max(MinTriggerDistance, distance + _timingOffset);
        }

        // Csak ideiglenes veszélyre vár; az állandót (láva) a terepminták szakadéknak látják.
        private bool TryWaitForHazard(BotPerception p, out BotDecision decision)
        {
            decision = BotDecision.None;
            HazardInfo hazard = p.Hazard;

            if (!hazard.HasHazard || !hazard.IsActive) return false;
            if (float.IsPositiveInfinity(hazard.TimeUntilSafe)) return false;
            if (hazard.Max.y <= p.Self.Feet.y + FloorTolerance) return false;

            float distance = Ahead(p, p.Self.Facing > 0 ? hazard.Min.x : hazard.Max.x);
            if (distance <= 0f || distance > hazardWaitDistance) return false;

            decision = new BotDecision(BotAction.Wait, hazard.TimeUntilSafe + waitPadding);
            return true;
        }

        // Ahol már meghalt valaki, vagy ahol tud egy élesített csapdáról, ott a gyávább bot megáll,
        // és kivárja, hátha az activator elsüti előtte. Ha elsüti, a TryWaitForHazard várja ki.
        private bool TryBeCautious(BotPerception p, out BotDecision decision)
        {
            decision = BotDecision.None;
            if (_profile == null || _random == null) return false;

            SuspiciousInfo suspicious = p.Suspicious;

            if (suspicious.HasDeathSpot &&
                TryStopBefore(p, suspicious.DeathSpot.x, spotRadius, DeathSpotWaitChance(suspicious.DeathCount), out decision))
                return true;

            if (suspicious.HasTrap &&
                TryStopBefore(p, suspicious.TrapPosition.x, trapClearance, 1f - _profile.Courage, out decision))
                return true;

            return false;
        }

        // minél többen haltak meg ott, annál valószínűbb, hogy megáll
        private float DeathSpotWaitChance(int deathCount)
        {
            return (1f - _profile.Courage) * Mathf.Min(1f, 0.5f + 0.25f * deathCount);
        }

        // clearance: ennyivel a hely előtt áll meg; a halálhely a veszélyzónán belül van, nem a szélén
        private bool TryStopBefore(BotPerception p, float spotX, float clearance, float chance, out BotDecision decision)
        {
            decision = BotDecision.None;

            float distance = Ahead(p, spotX) - clearance;
            if (distance <= 0f || distance > cautionDistance || WasHandled(spotX)) return false;

            _handledSpots.Add(spotX);
            if (!_random.Chance(chance)) return false;

            decision = new BotDecision(BotAction.Wait, _profile.Patience * _random.Range(0.5f, 1f));
            return true;
        }

        private bool WasHandled(float spotX)
        {
            for (int i = 0; i < _handledSpots.Count; i++)
            {
                if (Mathf.Abs(_handledSpots[i] - spotX) <= spotRadius) return true;
            }

            return false;
        }

        private bool TryCrossGap(BotPerception p, JumpModel jump, out BotDecision decision)
        {
            decision = BotDecision.None;
            if (p.TerrainCount == 0) return false;

            int first = FirstUnsafe(p);
            if (first < 0) return false;

            float step = Ahead(p, p.Terrain[0].Point.x);
            float edge = Ahead(p, p.Terrain[first].Point.x) - step * 0.5f;
            if (edge > Trigger(gapTakeoffDistance)) return false;

            int landing = FirstLandingAfter(p, first);
            if (landing < 0)
            {
                decision = new BotDecision(BotAction.Wait, 0.5f);
                return true;
            }

            float needed = (Ahead(p, p.Terrain[landing].Point.x) + LandingInset) / safetyFactor;
            float rise = p.Terrain[landing].Point.y - p.Self.Feet.y;

            // ha egyik ugrás sem elég, a legnagyobbal próbálkozik
            int extra = jump.AirJumps;
            for (int i = 0; i <= jump.AirJumps; i++)
            {
                float reach = jump.Reach(i, rise);
                if (!float.IsNaN(reach) && reach >= needed)
                {
                    extra = i;
                    break;
                }
            }

            decision = new BotDecision(extra == 0 ? BotAction.Jump : BotAction.DoubleJump);
            return true;
        }

        private bool TryClearObstacle(BotPerception p, JumpModel jump, out BotDecision decision)
        {
            decision = BotDecision.None;
            ObstacleInfo obstacle = p.Obstacle;
            if (!obstacle.HasObstacle || obstacle.Clearance != Clearance.Blocked) return false;

            float distance = Ahead(p, obstacle.Point.x);
            float height = (obstacle.TopY - p.Self.Feet.y + HeadMargin) / safetyFactor;

            for (int extra = 0; extra <= jump.AirJumps; extra++)
            {
                float takeoff = jump.TakeoffFor(extra, height);
                if (float.IsNaN(takeoff)) continue;

                if (distance > Trigger(takeoff + BodyHalfWidth + SenseLag)) return false;

                decision = new BotDecision(extra == 0 ? BotAction.Jump : BotAction.DoubleJump);
                return true;
            }

            return false;
        }

        private bool TrySlideUnder(BotPerception p, MovementSettings settings, out BotDecision decision)
        {
            decision = BotDecision.None;

            float start = float.PositiveInfinity;
            float end = 0f;

            if (p.Obstacle.HasObstacle && p.Obstacle.Clearance == Clearance.Crouching)
            {
                start = Ahead(p, p.Obstacle.Point.x);
                end = start + 1f;
            }

            for (int i = 0; i < p.TerrainCount; i++)
            {
                if (p.Terrain[i].Headroom != Clearance.Crouching) continue;

                float distance = Ahead(p, p.Terrain[i].Point.x);
                start = Mathf.Min(start, distance);
                end = Mathf.Max(end, distance);
            }

            if (start > Trigger(slideStartDistance)) return false;

            // túl hosszan tartani nem baj: plafon alatt a futó úgysem áll fel
            decision = new BotDecision(BotAction.Slide, end / settings.MoveSpeed + 0.3f);
            return true;
        }

        private static int FirstUnsafe(BotPerception p)
        {
            for (int i = 0; i < p.TerrainCount; i++)
            {
                if (!p.Terrain[i].HasGround || p.Terrain[i].Deadly) return i;
            }

            return -1;
        }

        private static int FirstLandingAfter(BotPerception p, int index)
        {
            for (int i = index + 1; i < p.TerrainCount; i++)
            {
                TerrainSample sample = p.Terrain[i];
                if (sample.HasGround && !sample.Deadly && sample.Headroom != Clearance.Blocked) return i;
            }

            return -1;
        }

        private static float Ahead(BotPerception p, float x)
        {
            return (x - p.Self.Feet.x) * p.Self.Facing;
        }

        // Egyszerű ugrásmodell: a levegőugrásokat mindig az előző ív csúcsán nyomja.
        private readonly struct JumpModel
        {
            public readonly int AirJumps;
            private readonly float _speed;
            private readonly float _jumpSpeed;
            private readonly float _gravity;
            private readonly float _height;

            public JumpModel(MovementSettings settings, float gravity, float height)
            {
                AirJumps = settings.MaxAirJumps;
                _speed = settings.MoveSpeed;
                _jumpSpeed = settings.JumpForce;
                _gravity = Mathf.Max(gravity, 0.0001f);
                _height = height;
            }

            private float ApexTime => _jumpSpeed / _gravity;

            // vízszintes táv, amíg a futó a felugrás szintjéhez képest rise magasságba ér vissza; NaN, ha oda fel sem jut
            public float Reach(int extraJumps, float rise)
            {
                float peak = _height * (1 + extraJumps);
                if (rise > peak) return float.NaN;

                float fallTime = Mathf.Sqrt(2f * (peak - rise) / _gravity);
                return _speed * (ApexTime * (1 + extraJumps) + fallTime);
            }

            // vízszintes táv a felugrástól addig, amíg a futó emelkedve eléri a height magasságot; NaN, ha nem éri el
            public float TakeoffFor(int extraJumps, float height)
            {
                if (height > _height * (1 + extraJumps)) return float.NaN;

                float lastArc = Mathf.Max(0f, height - _height * extraJumps);
                float discriminant = _jumpSpeed * _jumpSpeed - 2f * _gravity * lastArc;
                float riseTime = (_jumpSpeed - Mathf.Sqrt(Mathf.Max(0f, discriminant))) / _gravity;

                return _speed * (ApexTime * extraJumps + riseTime);
            }
        }
    }
}
