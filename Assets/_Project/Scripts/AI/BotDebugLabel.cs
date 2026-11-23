using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Deathrun
{
    // Hibakereséshez: a bot feje fölé írja, amit a szenzorai éppen észlelnek.
    [RequireComponent(typeof(TMP_Text))]
    public class BotDebugLabel : MonoBehaviour
    {
        [SerializeField] private Key toggleKey = Key.F1;
        [SerializeField] private float refreshInterval = 0.1f;

        // közös minden címkének, hogy egy gombnyomás az összeset kapcsolja; alapból rejtett
        private static bool _visible;
        private static int _lastToggleFrame = -1;

        private readonly StringBuilder _builder = new StringBuilder(256);
        private TMP_Text _text;
        private BotSensors _sensors;
        private RunnerHealth _health;
        private BotIdentity _identity;
        private BotBrain _brain;
        private float _nextRefreshTime;

        // Kikapcsolt domain reload mellett a statikus mezők megmaradnának két Play között.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _visible = false;
            _lastToggleFrame = -1;
        }

        private void Awake()
        {
            _text = GetComponent<TMP_Text>();
            _sensors = GetComponentInParent<BotSensors>();
            _health = GetComponentInParent<RunnerHealth>();
            _identity = GetComponentInParent<BotIdentity>();
            _brain = GetComponentInParent<BotBrain>();

            if (_sensors == null)
                Debug.LogError($"{name}: nem található BotSensors a szülők között.", this);
        }

        private void Update()
        {
            HandleToggle();
            _text.enabled = _visible;

            if (!_visible || _sensors == null || Time.time < _nextRefreshTime) return;
            _nextRefreshTime = Time.time + refreshInterval;

            _builder.Clear();
            Write(_sensors.Perceived);
            _text.SetText(_builder);
        }

        // minden címke figyeli a billentyűt, de egy képkockán belül csak az első vált
        private void HandleToggle()
        {
            if (Keyboard.current == null || !Keyboard.current[toggleKey].wasPressedThisFrame) return;
            if (_lastToggleFrame == Time.frameCount) return;

            _lastToggleFrame = Time.frameCount;
            _visible = !_visible;
        }

        private void Write(BotPerception p)
        {
            if (_identity != null)
            {
                _builder.Append('#').Append(_identity.Index).Append(' ')
                    .Append(_identity.Profile.name).Append(' ')
                    .Append(_sensors.ReactionDelay.ToString("0.00")).AppendLine("s");
            }

            if (!p.IsSensing)
            {
                bool dead = _health != null && !_health.IsAlive;
                _builder.Append(dead ? "halott" : "célban");
                return;
            }

            if (_brain != null)
            {
                _builder.Append(_brain.State);
                if (_brain.ManeuverName.Length > 0) _builder.Append(' ').Append(_brain.ManeuverName);
                _builder.Append(" | ");
            }

            _builder.Append(p.Self.State).Append(" | ").AppendLine(Stance(p));

            if (p.Target.HasTarget)
                AppendDistance("cél", p.Target.HorizontalDistance);

            WriteTerrain(p);
            WriteHeadroom(p);
            WriteObstacle(p);
            WriteWalls(p);
            WriteHazard(p);

            if (p.Suspicious.HasTrap)
                AppendDistance("csapda", Ahead(p, p.Suspicious.TrapPosition.x));

            if (p.Suspicious.HasDeathSpot)
            {
                _builder.Append("halálhely x").Append(p.Suspicious.DeathCount).Append(' ');
                AppendValue(Ahead(p, p.Suspicious.DeathSpot.x));
            }
        }

        private static string Stance(BotPerception p)
        {
            if (p.Self.IsOnWall) return "falon";
            return p.Self.IsGrounded ? "földön" : "repül";
        }

        private void WriteTerrain(BotPerception p)
        {
            for (int i = 0; i < p.TerrainCount; i++)
            {
                TerrainSample sample = p.Terrain[i];
                if (sample.HasGround && !sample.Deadly) continue;

                AppendDistance(sample.HasGround ? "halálos talaj" : "szakadék", Ahead(p, sample.Point.x));
                return;
            }
        }

        private void WriteHeadroom(BotPerception p)
        {
            for (int i = 0; i < p.TerrainCount; i++)
            {
                TerrainSample sample = p.Terrain[i];
                if (sample.Headroom == Clearance.Standing) continue;

                _builder.Append("fejtér ").Append(sample.Headroom).Append(' ');
                AppendValue(Ahead(p, sample.Point.x));
                return;
            }
        }

        private void WriteObstacle(BotPerception p)
        {
            if (!p.Obstacle.HasObstacle) return;

            _builder.Append("akadály ").Append(p.Obstacle.Clearance).Append(' ');
            AppendValue(Ahead(p, p.Obstacle.Point.x));

            if (p.Obstacle.Clearance == Clearance.Blocked)
                AppendDistance("  magas", p.Obstacle.TopY - p.Self.Feet.y);
        }

        private void WriteWalls(BotPerception p)
        {
            if (p.Walls.HasLeft)
                AppendDistance("fal balra", p.Self.Position.x - p.Walls.LeftPoint.x);

            if (p.Walls.HasRight)
                AppendDistance("fal jobbra", p.Walls.RightPoint.x - p.Self.Position.x);
        }

        private void WriteHazard(BotPerception p)
        {
            HazardInfo hazard = p.Hazard;
            if (!hazard.HasHazard) return;

            float nearEdge = p.Self.Facing > 0 ? hazard.Min.x : hazard.Max.x;
            _builder.Append("veszély ").Append(Ahead(p, nearEdge).ToString("0.0")).Append(" | ");

            if (!hazard.IsActive)
                _builder.AppendLine(hazard.EarliestActivation > 0f ? "tölt" : "élesítve");
            else if (float.IsPositiveInfinity(hazard.TimeUntilSafe))
                _builder.AppendLine("állandó");
            else
                AppendDistance("aktív", hazard.TimeUntilSafe);
        }

        // vízszintes távolság a bottól a nézési irányban
        private static float Ahead(BotPerception p, float x)
        {
            return Mathf.Max(0f, (x - p.Self.Position.x) * p.Self.Facing);
        }

        private void AppendDistance(string label, float value)
        {
            _builder.Append(label).Append(' ');
            AppendValue(value);
        }

        private void AppendValue(float value)
        {
            _builder.AppendLine(value.ToString("0.0"));
        }
    }
}
