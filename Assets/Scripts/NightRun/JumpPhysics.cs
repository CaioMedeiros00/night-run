using UnityEngine;

namespace NightRun
{
    /// <summary>
    /// The jump arc, kept in one place so the runner and the level generator always agree.
    ///
    /// Why it isn't floaty: real jumps go up quickly and come down even faster.
    /// Gravity is strong, and it is multiplied (fallMultiplier) once the runner is past the top
    /// of the jump. That gives a short, snappy arc instead of a slow, even rise and fall.
    ///
    ///   going up:   height = v*t - (g/2)*t^2           until the peak at t = v/g
    ///   coming down: falls from the peak with gravity g * fallMultiplier
    /// </summary>
    public struct JumpPhysics
    {
        public float gravity;          // pull while rising (units/s^2)
        public float fallMultiplier;   // extra pull while falling (1 = symmetric arc)
        public float jumpSpeed;        // upward speed at take-off (units/s)

        public JumpPhysics(float gravity, float fallMultiplier, float jumpSpeed)
        {
            this.gravity = Mathf.Max(gravity, 0.01f);
            this.fallMultiplier = Mathf.Max(fallMultiplier, 0.01f);
            this.jumpSpeed = Mathf.Max(jumpSpeed, 0.01f);
        }

        public float FallGravity => gravity * fallMultiplier;
        public float TimeToPeak => jumpSpeed / gravity;
        public float PeakHeight => jumpSpeed * jumpSpeed / (2f * gravity);

        /// <summary>Total time in the air when landing at the same height.</summary>
        public float AirTime => TimeDownTo(0f);

        /// <summary>Time after take-off when, on the way UP, the feet reach height h. -1 if never.</summary>
        public float TimeUpTo(float h)
        {
            if (h <= 0f) return 0f;
            if (h >= PeakHeight) return -1f;
            return (jumpSpeed - Mathf.Sqrt(jumpSpeed * jumpSpeed - 2f * gravity * h)) / gravity;
        }

        /// <summary>Time after take-off when, on the way DOWN, the feet pass height h. -1 if never.</summary>
        public float TimeDownTo(float h)
        {
            if (h >= PeakHeight) return -1f;
            return TimeToPeak + Mathf.Sqrt(2f * (PeakHeight - h) / FallGravity);
        }
    }
}
