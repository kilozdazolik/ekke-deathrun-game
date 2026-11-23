using UnityEngine;

namespace Deathrun
{
    public struct RunnerMotorState
    {
        public Vector2 Velocity;
        public RunnerState State;
        public int AirJumpsLeft;
        public float WallTime;
        public float WallJumpLockTimer;
        public float CarriedSpeed;
        public float SlideSpeed;
        public float SlideDirection;

        public bool IsGrounded;
        public bool IsOnWall;
        public int WallSide;
    }

    public struct RunnerMotorInput
    {
        public float Move;
        public bool Jump;
        public bool SlideHeld;
    }

    // A futó teste és érzékelőpontjai a test pozíciójához képest; a bot szimulációja ezekkel számol.
    public struct RunnerShape
    {
        public float Width;
        public Vector2 GroundCheck;
        public Vector2 WallCheckLeft;
        public Vector2 WallCheckRight;
        public Vector2 CeilingCheck;
    }

    // amit a fizikai világ mond a futóról ebben a lépésben
    public struct RunnerContacts
    {
        public bool TouchingGround;
        public int WallSide;
        public bool CanStandUp;
    }

    // A futó mozgásszabályai fizika nélkül: a RunnerController és a botok szimulációja is ezt hívja,
    // így a bot pontosan azt a mozgást számolja előre, amit a futó valóban csinálna.
    public static class RunnerMotor
    {
        public static void Step(ref RunnerMotorState s, RunnerMotorInput input, RunnerContacts contacts,
            MovementSettings settings, float dt)
        {
            bool grounded = contacts.TouchingGround && s.Velocity.y <= 0.01f;
            if (grounded)
            {
                s.AirJumpsLeft = settings.MaxAirJumps;
                s.CarriedSpeed = 0f;
                s.WallTime = 0f;
            }

            UpdateState(ref s, input, contacts, settings, grounded, dt);

            int wallSide = contacts.WallSide;
            bool pushingIntoWall = wallSide != 0 && input.Move != 0 && Mathf.Sign(input.Move) == wallSide;
            bool onWall = !grounded && pushingIntoWall && s.State == RunnerState.Normal;

            s.IsGrounded = grounded;
            s.IsOnWall = onWall;
            s.WallSide = wallSide;

            MoveHorizontally(ref s, input, settings, dt);

            if (onWall)
                ClampWallSlide(ref s, settings, dt);

            bool canJumpFromState = s.State == RunnerState.Normal
                                 || (s.State == RunnerState.Sliding && contacts.CanStandUp);

            if (input.Jump && canJumpFromState)
                Jump(ref s, settings, grounded, onWall, wallSide);
        }

        private static void UpdateState(ref RunnerMotorState s, RunnerMotorInput input, RunnerContacts contacts,
            MovementSettings settings, bool grounded, float dt)
        {
            if (input.SlideHeld && grounded && s.State == RunnerState.Normal)
            {
                float currentSpeed = Mathf.Abs(s.Velocity.x);

                if (currentSpeed >= settings.SlideStartSpeed)
                {
                    s.SlideSpeed = currentSpeed * settings.SlideBoost;
                    s.SlideDirection = Mathf.Sign(s.Velocity.x);
                    s.State = RunnerState.Sliding;
                }
                else
                    s.State = RunnerState.Crouching;
            }
            else if (s.State == RunnerState.Sliding)
            {
                s.SlideSpeed -= settings.SlideDeceleration * dt;
                if (s.SlideSpeed <= settings.CrouchSpeed)
                    s.State = RunnerState.Crouching;
            }

            if (!input.SlideHeld && s.State != RunnerState.Normal && contacts.CanStandUp)
                s.State = RunnerState.Normal;
        }

        private static void MoveHorizontally(ref RunnerMotorState s, RunnerMotorInput input,
            MovementSettings settings, float dt)
        {
            if (s.State == RunnerState.Sliding)
            {
                s.Velocity.x = s.SlideDirection * s.SlideSpeed;
                return;
            }

            if (s.WallJumpLockTimer > 0f)
            {
                s.WallJumpLockTimer -= dt;
                return;
            }

            float speed = s.State == RunnerState.Crouching ? settings.CrouchSpeed : settings.MoveSpeed;
            bool pushingAgainst = input.Move * s.CarriedSpeed < 0;

            if (s.CarriedSpeed != 0f && !pushingAgainst)
                s.Velocity.x = s.CarriedSpeed;
            else
            {
                s.CarriedSpeed = 0f;
                s.Velocity.x = input.Move * speed;
            }
        }

        // a fal az elején megtartja a futót, aztán egyre gyorsabban engedi csúszni
        private static void ClampWallSlide(ref RunnerMotorState s, MovementSettings settings, float dt)
        {
            s.WallTime += dt;
            if (s.WallTime >= settings.WallFreeFallTime) return;

            float maxFallSpeed = settings.WallSlideSpeedOverTime.Evaluate(s.WallTime);
            if (s.Velocity.y < -maxFallSpeed)
                s.Velocity.y = -maxFallSpeed;
        }

        private static void Jump(ref RunnerMotorState s, MovementSettings settings, bool grounded, bool onWall,
            int wallSide)
        {
            if (s.State == RunnerState.Sliding)
            {
                s.CarriedSpeed = s.SlideDirection * s.SlideSpeed;
                s.State = RunnerState.Normal;
                s.Velocity.y = settings.JumpForce * settings.SlideJumpMultiplier;
            }
            else if (grounded)
                s.Velocity.y = settings.JumpForce;
            else if (onWall)
            {
                s.Velocity = new Vector2(-wallSide * settings.WallJumpForce.x, settings.WallJumpForce.y);
                s.CarriedSpeed = -wallSide * settings.WallJumpForce.x;
                s.WallJumpLockTimer = settings.WallJumpControlLock;
                s.AirJumpsLeft = settings.MaxAirJumps;
            }
            else if (s.AirJumpsLeft > 0)
            {
                s.Velocity.y = settings.JumpForce;
                s.AirJumpsLeft--;
            }
        }
    }
}
