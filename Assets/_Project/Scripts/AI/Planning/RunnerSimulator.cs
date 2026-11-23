using System.Collections.Generic;
using UnityEngine;

namespace Deathrun
{
    public enum SimOutcome { Landed, WallGrab, Finished, Died, Timeout }

    public struct SimResult
    {
        public SimOutcome Outcome;
        public Vector2 Position;
        public RunnerMotorState Motor;
        public float Time;
    }

    // Egy manőver előre lejátszva fizikai lépésenként: ugyanaz a RunnerMotor számol, mint a valódi futónál,
    // csak az ütközést a bot által látott világ (BotWorldView) adja a Physics2D helyett.
    public class RunnerSimulator
    {
        // A BotBrain egy képkockával később nyomja meg az ugrást, és a RunnerController csak a következő
        // fizikai lépésben látja; ennyivel később is szimuláljuk.
        public const float InputLatency = 0.03f;
        public const float Timeout = 2.5f;

        // A kapszula alja és teteje kerek: a peremen addig áll meg, amíg a közepe a talaj fölött van.
        // Függőlegesen ezért keskenyebb dobozzal ütközik, oldalt a teljes szélességgel.
        private const float VerticalBodyWidth = 0.3f;

        private readonly BotWorldView _world;
        private MovementSettings _settings;
        private RunnerShape _shape;
        private float _gravity;
        private float _dt;

        public RunnerSimulator(BotWorldView world)
        {
            _world = world;
        }

        public void Configure(MovementSettings settings, RunnerShape shape, float gravity, float dt)
        {
            _settings = settings;
            _shape = shape;
            _gravity = gravity;
            _dt = dt;
        }

        // A látótér alá zuhanó futót halottnak vesszük: onnan a bot nem lát talajt.
        public SimResult Run(Vector2 position, RunnerMotorState motor, Maneuver maneuver, Rect finish,
            List<Vector2> trace = null)
        {
            float minY = _world.ViewBottom;
            float t = 0f;
            int nextKey = 0;
            bool leftGround = !motor.IsGrounded;
            ManeuverKey[] keys = maneuver.Keys;

            while (t < Timeout)
            {
                float keyTime = t - InputLatency;
                bool jump = false;
                while (nextKey < keys.Length && keys[nextKey].Time <= keyTime)
                {
                    if (keys[nextKey].Jump) jump = true;
                    nextKey++;
                }

                ManeuverKey current = maneuver.InputAt(Mathf.Max(keyTime, 0f));
                Advance(ref position, ref motor,
                    new RunnerMotorInput { Move = current.Move, Jump = jump, SlideHeld = current.Slide });

                t += _dt;
                trace?.Add(position);

                Rect body = Body(position, motor.State);
                if (_world.OverlapsDeadly(body) || position.y < minY) return Result(SimOutcome.Died, position, motor, t);
                if (finish.Overlaps(body)) return Result(SimOutcome.Finished, position, motor, t);

                if (!motor.IsGrounded) leftGround = true;
                if (maneuver.IsOver(keyTime, motor.IsGrounded, motor.IsOnWall, leftGround))
                    return Result(motor.IsOnWall ? SimOutcome.WallGrab : SimOutcome.Landed, position, motor, t);
            }

            return Result(SimOutcome.Timeout, position, motor, t);
        }

        // A futó a mostani inputtal ennyi ideig. A tervező innen kezd keresni, mert a több képkockán át
        // tartó keresés alatt a bot tovább halad. A kimenet csak a halál és a cél szempontjából számít.
        public SimResult Hold(Vector2 position, RunnerMotorState motor, float move, float duration, Rect finish)
        {
            float minY = _world.ViewBottom;
            RunnerMotorInput input = new RunnerMotorInput { Move = move };
            float t = 0f;

            while (t < duration)
            {
                Advance(ref position, ref motor, input);
                t += _dt;

                Rect body = Body(position, motor.State);
                if (_world.OverlapsDeadly(body) || position.y < minY) return Result(SimOutcome.Died, position, motor, t);
                if (finish.Overlaps(body)) return Result(SimOutcome.Finished, position, motor, t);
            }

            return Result(SimOutcome.Timeout, position, motor, t);
        }

        private void Advance(ref Vector2 position, ref RunnerMotorState motor, RunnerMotorInput input)
        {
            RunnerMotor.Step(ref motor, input, Contacts(position), _settings, _dt);
            motor.Velocity.y -= _gravity * _dt;
            Move(ref position, ref motor);
        }

        private void Move(ref Vector2 position, ref RunnerMotorState motor)
        {
            Rect body = Body(position, motor.State);

            float wantedX = motor.Velocity.x * _dt;
            float dx = _world.SweepX(body, wantedX);
            if (!Mathf.Approximately(dx, wantedX)) motor.Velocity.x = 0f;
            position.x += dx;

            Rect vertical = Body(position, motor.State);
            vertical.xMin = position.x - VerticalBodyWidth * 0.5f;
            vertical.width = VerticalBodyWidth;

            float wantedY = motor.Velocity.y * _dt;
            float dy = _world.SweepY(vertical, wantedY);
            if (!Mathf.Approximately(dy, wantedY)) motor.Velocity.y = 0f;
            position.y += dy;
        }

        // ugyanazok a pontok és sugarak, mint a RunnerController OverlapCircle-jeinél, csak négyzettel
        private RunnerContacts Contacts(Vector2 position)
        {
            int wallSide = 0;
            if (_world.OverlapsSolid(Probe(position + _shape.WallCheckLeft, _settings.WallCheckRadius))) wallSide = -1;
            else if (_world.OverlapsSolid(Probe(position + _shape.WallCheckRight, _settings.WallCheckRadius))) wallSide = 1;

            return new RunnerContacts
            {
                TouchingGround = _world.OverlapsSolid(Probe(position + _shape.GroundCheck, _settings.GroundCheckRadius)),
                WallSide = wallSide,
                CanStandUp = !_world.OverlapsSolid(Probe(position + _shape.CeilingCheck, _settings.CeilingCheckRadius))
            };
        }

        // guggoláskor a collider felülről megy össze, az alja a talpnál marad
        private Rect Body(Vector2 position, RunnerState state)
        {
            float height = state == RunnerState.Normal ? _settings.StandHeight : _settings.CrouchHeight;
            float bottom = position.y - _settings.StandHeight * 0.5f;
            return new Rect(position.x - _shape.Width * 0.5f, bottom, _shape.Width, height);
        }

        private static Rect Probe(Vector2 center, float radius)
        {
            return new Rect(center.x - radius, center.y - radius, radius * 2f, radius * 2f);
        }

        private static SimResult Result(SimOutcome outcome, Vector2 position, RunnerMotorState motor, float time)
        {
            return new SimResult { Outcome = outcome, Position = position, Motor = motor, Time = time };
        }
    }
}
