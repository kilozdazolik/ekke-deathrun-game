using UnityEngine;

namespace Deathrun
{
    public class SelfSensor : ISensor
    {
        public void Sense(BotSenseContext ctx, BotPerception p)
        {
            IRunnerView view = ctx.View;
            Bounds bounds = ctx.BodyCollider.bounds;

            p.Self.Position = ctx.Transform.position;
            // guggoláskor a collider felülről megy össze, az alja a talpnál marad
            p.Self.Feet = new Vector2(bounds.center.x, bounds.min.y);
            p.Self.Facing = p.Target.HasTarget ? p.Target.Direction : 1;

            p.Self.State = view.State;
            p.Self.IsGrounded = view.IsGrounded;
            p.Self.IsOnWall = view.IsOnWall;
            p.Self.WallSide = view.WallSide;
            p.Self.Velocity = view.Velocity;
            p.Self.AirJumpsLeft = view.AirJumpsLeft;
            p.Self.Motor = ctx.Controller.MotorState;

            ComputeJumpAbilities(ctx, p);
        }

        private void ComputeJumpAbilities(BotSenseContext ctx, BotPerception p)
        {
            MovementSettings s = ctx.Settings;
            float gravity = Mathf.Abs(Physics2D.gravity.y) * ctx.Body.gravityScale;
            if (gravity <= 0.0001f) return;

            // Egy ugrásív: v sebességgel felfelé indulva v/g idő alatt ér a csúcsra,
            // és ugyanennyi idő alatt esik vissza az indulás szintjére.
            float jumpAirTime = 2f * s.JumpForce / gravity;
            float jumpHeight = s.JumpForce * s.JumpForce / (2f * gravity);

            // csúszásból ugorva kisebb a függőleges erő, de a futó viszi magával a csúszás sebességét
            float longJumpAirTime = 2f * s.JumpForce * s.SlideJumpMultiplier / gravity;
            float longJumpSpeed = s.MoveSpeed * s.SlideBoost;

            int arcs = 1 + s.MaxAirJumps;

            p.Self.JumpHeight = jumpHeight;
            p.Self.DoubleJumpHeight = jumpHeight * arcs;

            p.Self.JumpDistance = s.MoveSpeed * jumpAirTime;
            p.Self.DoubleJumpDistance = s.MoveSpeed * jumpAirTime * arcs;
            p.Self.LongJumpDistance = longJumpSpeed * longJumpAirTime;
            p.Self.LongDoubleJumpDistance = longJumpSpeed * (longJumpAirTime + jumpAirTime * s.MaxAirJumps);

            p.Self.MaxJumpDistance = Mathf.Max(
                Mathf.Max(p.Self.JumpDistance, p.Self.DoubleJumpDistance),
                Mathf.Max(p.Self.LongJumpDistance, p.Self.LongDoubleJumpDistance));
        }

        // fehér: a legnagyobb ugrástáv; sárga: a sima ugrás távja és csúcsmagassága
        public void DrawGizmos(BotSenseContext ctx, BotPerception p)
        {
            Vector3 feet = p.Self.Feet;
            Vector3 forward = Vector3.right * p.Self.Facing;

            Gizmos.color = Color.white;
            Gizmos.DrawLine(feet, feet + forward * p.Self.MaxJumpDistance);

            Gizmos.color = Color.yellow;
            Vector3 jumpEnd = feet + forward * p.Self.JumpDistance;
            Gizmos.DrawLine(feet, jumpEnd);
            Gizmos.DrawLine(jumpEnd, jumpEnd + Vector3.up * p.Self.JumpHeight);
        }
    }
}
