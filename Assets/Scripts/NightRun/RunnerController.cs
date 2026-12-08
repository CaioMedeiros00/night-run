using UnityEngine;

namespace NightRun
{
    /// <summary>
    /// The runner. Runs to the right on their own; the player's only input is jump.
    ///
    /// Movement is done by hand (no Rigidbody2D):
    ///   x += speed * dt              constant forward run
    ///   vy -= gravity * dt           gravity (stronger on the way down, see JumpPhysics)
    ///   y += vy * dt
    /// then the level is asked about walls, ground and obstacles.
    ///
    /// Two small "game feel" helpers make one-button timing fair:
    ///   Coyote time: you can still jump for a moment after running off an edge.
    ///   Jump buffer: a press just before landing still counts.
    /// </summary>
    public class RunnerController : MonoBehaviour
    {
        [Header("Jump")]
        public float coyoteTime = 0.1f;
        public float jumpBuffer = 0.12f;

        [Header("Body (world units)")]
        public float halfWidth = 0.25f;
        public float height = 1.4f;
        public float killY = -7f;             // fall below this and you're caught
        public float maxFallSpeed = 28f;

        [Header("Stumble")]
        public float invulnerableTime = 1.6f; // blinking time after a hit
        public float stumbleSpeed = 0.55f;    // speed drops to 55% when you trip...
        public float stumbleRecover = 0.9f;   // ...and comes back to full over this many seconds

        [Header("Testing")]
        public bool invincible;

        // Frames in Character/Frames (Character_00..09):
        // 0 = facing camera, 1 = side idle, 2-7 = run cycle, 8 = jump, 9 = stumble
        static readonly int[] RunFrames = { 2, 3, 4, 5, 6, 7 };
        const int FrontFrame = 0, IdleFrame = 1, JumpFrame = 8, StumbleFrame = 9;

        public event System.Action Stumbled;
        public event System.Action FellInGap;

        /// <summary>The jump arc (set by NightRunGame from the Inspector values).</summary>
        public JumpPhysics Jump { get; set; } = new JumpPhysics(75f, 1.5f, 20f);

        public float BaseSpeed { get; set; }          // set every frame by NightRunGame (speeds up over time)
        public bool ControlEnabled { get; set; } = true;
        public bool Grounded { get; private set; }

        LevelGenerator level;
        SpriteRenderer sr;
        Sprite[] frames;
        float vy, coyote, buffer, invulnerable, stumbleAnim, animTime;
        float speedFactor = 1f;
        bool stopping, faceCameraWhenStopped, fell;
        float stopRate;

        public void Init(LevelGenerator level)
        {
            this.level = level;
            sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 10;

            frames = new Sprite[10];
            for (int i = 0; i < frames.Length; i++)
                frames[i] = Art.Get("Character/Character_" + i.ToString("00"));
            sr.sprite = frames[IdleFrame];
        }

        /// <summary>Stops the runner (caught or escaped). rate = how fast they slow down.</summary>
        public void Stop(bool faceCamera, float rate)
        {
            stopping = true;
            faceCameraWhenStopped = faceCamera;
            stopRate = rate;
            ControlEnabled = false;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 1f / 30f);   // cap dt so a lag spike can't skip through a wall
            if (dt <= 0f || level == null) return;            // paused

            // ---- Input ----
            if (ControlEnabled && OneButton.JumpPressed()) buffer = jumpBuffer;
            buffer -= dt;
            coyote -= dt;
            invulnerable -= dt;
            stumbleAnim -= dt;

            // ---- Speed ----
            if (stopping) speedFactor = Mathf.MoveTowards(speedFactor, 0f, stopRate * dt);
            else speedFactor = Mathf.MoveTowards(speedFactor, 1f, (1f - stumbleSpeed) / stumbleRecover * dt);
            float speed = BaseSpeed * speedFactor;

            // ---- Jump ----
            if (ControlEnabled && buffer > 0f && (Grounded || coyote > 0f))
            {
                vy = Jump.jumpSpeed;
                Grounded = false;
                coyote = 0f;
                buffer = 0f;
                // No jump sound: playtesting showed a sound on every jump got annoying.
            }

            // ---- Move ----
            Vector3 p = transform.position;
            float prevX = p.x, prevY = p.y;
            p.x += speed * dt;
            // Normal gravity on the way up, stronger gravity on the way down (snappy, not floaty).
            float g = vy > 0f ? Jump.gravity : Jump.FallGravity;
            vy = Mathf.Max(vy - g * dt, -maxFallSpeed);
            p.y += vy * dt;

            // ---- Wall: jumped too late and hit the side of the next building ----
            if (level.HitsWall(prevX + halfWidth, p.x + halfWidth, p.y, out float wallX))
                p.x = wallX - halfWidth - 0.001f;   // pinned against the wall, slides down into the gap

            // ---- Ground ----
            bool wasGrounded = Grounded;
            Grounded = false;
            if (level.TryGetGround(p.x, halfWidth, out float groundY))
            {
                // Landing: the feet were on or above the ground last frame and are at or below it now.
                // On a rising ramp the ground can climb by up to the distance moved this frame
                // (ramps are 45 degrees), so that much is allowed, or the runner would slip through the slope.
                float slopeAllowance = Mathf.Abs(p.x - prevX);
                bool landing = p.y <= groundY && prevY >= groundY - 0.05f - slopeAllowance;
                // Keeps the feet on a ramp while running along it (not while jumping off it).
                bool followSlope = vy <= 0f && wasGrounded && Mathf.Abs(p.y - groundY) < 0.5f;
                if (landing || followSlope)
                {
                    p.y = groundY;
                    vy = 0f;
                    Grounded = true;
                    coyote = coyoteTime;
                }
            }

            // ---- Fell into a gap ----
            if (p.y < killY && !fell)
            {
                if (invincible && level.TryFindLandingAhead(p.x, out Vector2 spot))
                {
                    p = new Vector3(spot.x, spot.y, 0f);   // test mode: put back on the next roof
                    vy = 0f;
                }
                else
                {
                    fell = true;
                    FellInGap?.Invoke();
                }
            }

            transform.position = p;

            // ---- Obstacles ----
            if (!invincible && ControlEnabled && invulnerable <= 0f)
            {
                var box = new Rect(p.x - halfWidth, p.y, halfWidth * 2f, height);
                var hit = level.HitObstacle(box);
                if (hit != null)
                {
                    hit.Knock();
                    invulnerable = invulnerableTime;
                    speedFactor = stumbleSpeed;
                    stumbleAnim = 0.4f;
                    Stumbled?.Invoke();
                }
            }

            Animate(dt, speed);
        }

        void Animate(float dt, float speed)
        {
            Sprite frame;
            if (stopping && speed < 0.3f && Grounded)
                frame = frames[faceCameraWhenStopped ? FrontFrame : IdleFrame];
            else if (stumbleAnim > 0f)
                frame = frames[StumbleFrame];
            else if (!Grounded)
                frame = frames[JumpFrame];
            else
            {
                // Legs move faster as the run speeds up.
                animTime += dt * Mathf.Lerp(10f, 15f, Mathf.InverseLerp(6f, 10.5f, speed));
                frame = frames[RunFrames[(int)animTime % RunFrames.Length]];
            }
            sr.sprite = frame;

            // Blink while invulnerable after a stumble.
            sr.enabled = invulnerable <= 0f || Mathf.FloorToInt(Time.time * 14f) % 2 == 0;
        }
    }
}
