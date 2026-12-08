using System.Collections.Generic;
using UnityEngine;

namespace NightRun
{
    /// <summary>
    /// Builds ONE level's rooftops ahead of the camera, using that level's LevelSettings,
    /// and deletes buildings once they are behind the camera. The level ends with a final
    /// roof and the exit flag.
    ///
    /// Units: 1 world unit = 1 tile = 16 pixels of the original 1x art. The PNGs are the 6x
    /// exports (96 px per tile) imported at 96 Pixels Per Unit, so every tile is exactly 1x1 unit.
    ///
    /// Collision does not use Unity physics. The generator knows where every roof and obstacle is,
    /// so the runner asks it directly: "how high is the ground here?", "is there a wall in
    /// front of me?", "am I touching an obstacle?".
    ///
    /// Fairness: every gap and obstacle is checked against the real jump arc (JumpPhysics) at the
    /// speed the runner will be going when they reach it, so nothing impossible is ever built.
    ///
    /// Layout follows Caio's CA1 level map: low rooftops along the bottom of the screen (the skyline
    /// fills the rest), sections of flat roofs with obstacles, step-ups, rhythm "combos" of
    /// short platforms, and a finish where a raised building slopes down to the exit flag.
    /// </summary>
    public class LevelGenerator : MonoBehaviour
    {
        // ---------- Data ----------

        public class Obstacle
        {
            public Rect hitbox;
            public Transform view;
            public bool knocked;

            public void Knock()
            {
                knocked = true;
                if (view != null) view.gameObject.AddComponent<KnockAway>();
            }
        }

        class Roof
        {
            public float x0, x1;          // left and right edge (including ramps)
            public float top;             // roof height
            public bool rampLeft, rampRight;
            public GameObject view;
            public readonly List<Obstacle> obstacles = new List<Obstacle>();

            public float FlatStart => rampLeft ? x0 + 1f : x0;
            public float FlatEnd => rampRight ? x1 - 1f : x1;
            public float LeftEdgeTop => rampLeft ? top - 1f : top;
            public float RightEdgeTop => rampRight ? top - 1f : top;

            public float HeightAt(float x)
            {
                if (rampLeft && x < x0 + 1f) return top - 1f + (x - x0);         // rising slope  /
                if (rampRight && x > x1 - 1f) return top - (x - (x1 - 1f));      // falling slope \
                return top;
            }
        }

        struct ObstacleType
        {
            public string sprite;
            public float width, height;      // size in units (before hitboxShrink)
            public ObstacleType(string s, float w, float h) { sprite = s; width = w; height = h; }
            public bool IsWide => width > 1.5f;
        }

        // Sizes measured from the 1x art (16 px = 1 unit):
        //   coffee sign 12x13 px, vending machine 13x13 px, and the AC unit 39x12 px, which is the
        //   two-tile obstacle (its outer edges are trim, so the hitbox is a bit narrower than the art).
        static readonly ObstacleType CoffeeSign = new ObstacleType("Obstacles/Obstacles_0", 0.75f, 0.8f);
        static readonly ObstacleType Vending = new ObstacleType("Obstacles/Obstacles_1", 0.8f, 0.8f);
        static readonly ObstacleType AcUnit = new ObstacleType("Obstacles/Obstacles_2", 2.25f, 0.75f);

        // ---------- Tuning ----------

        [Header("Roof heights (world units)")]
        // The camera shows y = -5.6 to +5.6, so these keep the roofs low like the level map:
        // only the top one or two rows of each building are on screen.
        public float minTop = -4f;
        public float maxTop = -2f;
        public float startTop = -4f;

        [Header("Gaps")]
        public float minGap = 1.0f;
        [Tooltip("Fraction of the full jump distance a gap may use. Lower = more forgiving.")]
        [Range(0.3f, 0.9f)] public float gapSafety = 0.65f;

        [Header("Obstacles")]
        public float hitboxShrink = 0.85f;       // hitboxes are a bit smaller than the art, which feels fairer
        [Tooltip("Minimum time window (seconds) the player has to press jump and clear an obstacle.")]
        public float minTimingWindow = 0.1f;
        [Tooltip("Same, for two-tile obstacles. Higher, because clearing them needs most of the jump.")]
        public float minWideTimingWindow = 0.12f;

        const float BottomOfWorld = -7f;
        const float LowestRampEdge = -5f;    // the bottom of the screen is -5.6     // tiles are drawn down to here (below the camera)
        const int TileOrder = 0, ObstacleOrder = 5, FlagOrder = 4;

        // ---------- State ----------

        readonly List<Roof> roofs = new List<Roof>();
        LevelSettings settings;
        JumpPhysics jump;
        float playerHalfWidth;
        float cursorX;         // right edge of the last roof built
        Roof lastRoof;
        int comboLeft;         // short platforms still to build in the current combo

        public float StartX { get; private set; }
        public float StartTop => startTop;
        public float GoalX { get; private set; }
        public bool Finished { get; private set; }

        // ---------- Fixed layouts ----------
        // Every random choice in this level (gaps, roof widths, obstacles, tiles) comes from this
        // generator. Seeded with the level's seed, the same level is built the same way every time,
        // so each level is a fixed, designed space (and a retry is the exact same run).
        // Seed 0 = a new random layout on every run.
        System.Random rng;

        float Rand01 => (float)rng.NextDouble();
        float RandRange(float min, float max) => min + (max - min) * Rand01;   // like Random.Range(float, float)
        int RandRange(int min, int maxExclusive) => rng.Next(min, Mathf.Max(min + 1, maxExclusive)); // like Random.Range(int, int)

        public void Init(LevelSettings settings, JumpPhysics jump, float playerHalfWidth)
        {
            rng = settings.seed != 0 ? new System.Random(settings.seed) : new System.Random();
            this.settings = settings;
            this.jump = jump;
            this.playerHalfWidth = playerHalfWidth;

            StartX = 0f;
            GoalX = StartX + settings.Length;

            // A safe starting roof so the player can get their bearings.
            lastRoof = AddRoof(-14f, 14f, startTop, false, false);
            cursorX = lastRoof.x1;
        }

        /// <summary>Called every frame with the camera's left/right edges.</summary>
        public void Stream(float cameraLeft, float cameraRight)
        {
            while (!Finished && cursorX < cameraRight + 25f) SpawnNextRoof();

            for (int i = roofs.Count - 1; i >= 0; i--)
            {
                if (roofs[i].x1 < cameraLeft - 4f)
                {
                    Destroy(roofs[i].view);
                    roofs.RemoveAt(i);
                }
            }
        }

        // ---------- Generation ----------

        void SpawnNextRoof()
        {
            float distance = cursorX - StartX;
            float progress = Mathf.Clamp01(distance / Mathf.Max(settings.Length, 1f));   // 0..1 through this level
            // Expected speed when the runner gets here, minus a margin for stumble slowdowns.
            float speed = settings.SpeedAtDistance(distance) * 0.92f;
            float jumpLength = speed * jump.AirTime;     // flat-ground jump distance
            float takeoffTop = lastRoof.RightEdgeTop;

            // --- Finish (like the level map): a raised building that slopes down onto the flag roof ---
            if (comboLeft == 0 && GoalX - cursorX < 34f)
            {
                BuildFinish(speed);
                return;
            }

            // --- Combo: a run of short platforms, jumped one after another in rhythm ---
            if (comboLeft == 0 && progress > 0.1f && GoalX - cursorX > 60f && Rand01 < settings.comboChance)
                comboLeft = RandRange(3, 5);
            if (comboLeft > 0)
            {
                BuildComboPlatform(speed, jumpLength);
                comboLeft--;
                return;
            }

            // --- Ramps ---
            bool rampLeft = Rand01 < settings.rampChance;
            bool rampRight = Rand01 < settings.rampChance * 0.8f;

            // --- Height change ---
            float top = lastRoof.top;
            if (settings.heightChanges && Rand01 < Mathf.Lerp(0.35f, 0.65f, progress))
            {
                int[] steps = { -1, -1, 1, 1 };
                top = Mathf.Clamp(lastRoof.top + steps[RandRange(0, steps.Length)], minTop, maxTop);
            }
            // A ramp dips one tile below the roof; make sure that stays on screen.
            if (top - 1f < LowestRampEdge) { rampLeft = false; rampRight = false; }
            float landingEdgeTop = rampLeft ? top - 1f : top;

            // If a step up would make the gap too tight, flatten it out.
            float maxGap = MaxGap(landingEdgeTop - takeoffTop, speed);
            if (maxGap < minGap + 0.3f)
            {
                top = lastRoof.top;
                rampLeft = false;
                landingEdgeTop = top;
                maxGap = MaxGap(landingEdgeTop - takeoffTop, speed);
            }

            // --- Gap: this level's difficulty, nudged up a little towards the end of the level ---
            float difficulty = Mathf.Clamp01(settings.gapDifficulty * (0.85f + 0.3f * progress));
            float hardest = Mathf.Lerp(minGap + 0.3f, maxGap, difficulty);
            float gap = RandRange(minGap, Mathf.Max(minGap, hardest));

            // --- Roof width ---
            int minW = Mathf.Max(6, settings.minRoofWidth);
            int maxW = Mathf.Max(minW, settings.maxRoofWidth);
            int width = RandRange(minW, maxW + 1);

            float x0 = Mathf.Round((cursorX + gap) * 4f) / 4f;   // snap to quarter tiles to keep pixels tidy
            var roof = AddRoof(x0, x0 + width, top, rampLeft, rampRight);

            PlaceObstacles(roof, speed, jumpLength, gap);

            lastRoof = roof;
            cursorX = roof.x1;
        }

        /// <summary>
        /// One platform of a combo. Sizes come from the jump length L at this speed:
        ///   gap = 45% of L, platform = 55% of L + 1.2 tiles.
        /// A jump taken at the very edge lands at most 55% of L onto the platform, which leaves
        /// room to land, and a jump taken straight away still clears the next gap.
        /// </summary>
        void BuildComboPlatform(float speed, float jumpLength)
        {
            float gap = Mathf.Clamp(jumpLength * 0.45f, minGap, Mathf.Max(minGap, MaxGap(lastRoof.top - lastRoof.RightEdgeTop, speed)));
            int width = Mathf.Clamp(Mathf.RoundToInt(jumpLength * 0.55f + 1.2f), 2, 5);
            float x0 = Mathf.Round((cursorX + gap) * 4f) / 4f;
            lastRoof = AddRoof(x0, x0 + width, lastRoof.top, false, false);
            cursorX = lastRoof.x1;
        }

        /// <summary>
        /// The end of every level: a raised building with a ramp down on its right side,
        /// joined straight onto a long flat roof with the exit flag.
        /// </summary>
        void BuildFinish(float speed)
        {
            float takeoffTop = lastRoof.RightEdgeTop;
            // Raised by one tile if that's jumpable, but always at least one tile above the lowest roof
            // so the flag roof (one tile lower) is still on screen.
            float top = Mathf.Clamp(lastRoof.top + 1f, minTop + 1f, maxTop);
            float maxGap = MaxGap(top - takeoffTop, speed);
            if (maxGap < minGap + 0.3f)
            {
                top = Mathf.Max(lastRoof.top, minTop + 1f);
                maxGap = MaxGap(top - takeoffTop, speed);
                if (maxGap < minGap + 0.3f) { top = lastRoof.top; maxGap = MaxGap(0f, speed); }
            }

            float gap = RandRange(minGap, Mathf.Max(minGap, Mathf.Lerp(minGap, maxGap, 0.4f)));
            float x0 = Mathf.Round((cursorX + gap) * 4f) / 4f;
            bool slope = top - 1f >= LowestRampEdge;
            var raised = AddRoof(x0, x0 + 8f, top, false, slope);

            // The ramp ends one tile lower, exactly where the flag roof starts, so you run straight down onto it.
            var final = AddRoof(raised.x1, raised.x1 + 22f, slope ? top - 1f : top, false, false);
            GoalX = final.x0 + 7f;
            Art.Spawn("Environment/Goal Flag", final.view.transform, new Vector3(GoalX, final.top, 0f), FlagOrder, "Exit Flag");

            lastRoof = final;
            cursorX = final.x1;
            Finished = true;
        }

        /// <summary>
        /// The widest gap that can be cleared when the landing edge is dh higher (or lower) than
        /// take-off: the time until the feet come back down to dh, times speed, keeping only
        /// gapSafety of it as a timing margin.
        /// </summary>
        float MaxGap(float dh, float speed)
        {
            float t = jump.TimeDownTo(dh);
            if (t < 0f) return 0f;   // too high to ever reach
            return speed * t * gapSafety - playerHalfWidth;
        }

        /// <summary>
        /// Seconds of leeway the player has to time a jump over this obstacle at this speed.
        /// The feet must be above the obstacle for the whole time the body overlaps it.
        /// </summary>
        float TimingWindow(ObstacleType type, float speed)
        {
            float h = type.height * hitboxShrink;
            float up = jump.TimeUpTo(h), down = jump.TimeDownTo(h);
            if (up < 0f || down < 0f) return -1f;
            float clearDistance = speed * (down - up);
            float bodyWidth = type.width * hitboxShrink + playerHalfWidth * 2f;
            return (clearDistance - bodyWidth) / Mathf.Max(speed, 0.01f);
        }

        /// <summary>Can the jump clear this obstacle at this speed with a comfortable timing margin?</summary>
        bool IsFair(ObstacleType type, float speed)
        {
            return TimingWindow(type, speed) >= (type.IsWide ? minWideTimingWindow : minTimingWindow);
        }

        void PlaceObstacles(Roof roof, float speed, float jumpLength, float gap)
        {
            if (settings.maxObstaclesPerRoof <= 0) return;

            // 'speed' has a safety margin taken off for gaps. Obstacles are checked at the real speed
            // (if you've just stumbled you're invulnerable for a moment anyway).
            float realSpeed = speed / 0.92f;
            float realJump = jumpLength / 0.92f;

            // Leave room to land after the gap before the first obstacle
            // (a jump from the very edge lands realJump - gap onto this roof)...
            float zoneStart = roof.FlatStart + Mathf.Max(realJump - gap, 0f) + 1f;
            // ...and room after the last obstacle to land before the edge. Jumping a little early
            // still clears the obstacle, so half a jump plus a tile is enough.
            float zoneEnd = roof.FlatEnd - (realJump * 0.5f + 1f);

            // The two-tile AC unit is only placed when it can be cleared fairly at this speed.
            bool acFair = IsFair(AcUnit, realSpeed);

            float cursor = zoneStart;
            int count = 0;
            while (count < settings.maxObstaclesPerRoof && cursor < zoneEnd)
            {
                if (Rand01 > settings.obstacleChance) { cursor += 2f; continue; }

                ObstacleType type = Rand01 < 0.5f ? CoffeeSign : Vending;
                if (acFair && Rand01 < settings.wideChance) type = AcUnit;

                float room = zoneEnd - cursor - type.width;
                if (room < 0f && type.IsWide)
                {
                    type = CoffeeSign;                    // no room for a wide one here: use a small one
                    room = zoneEnd - cursor - type.width;
                }
                if (room < 0f || !IsFair(type, realSpeed)) break;

                float left = cursor + RandRange(0f, Mathf.Min(2f, room));
                AddObstacle(roof, type, left);
                count++;

                // Next obstacle: far enough to land from this jump (even a late one) and jump again.
                cursor = Mathf.Max(left + type.width + 1.5f, left + realJump + 1f);
            }
        }

        // ---------- Building the visuals ----------

        Roof AddRoof(float x0, float x1, float top, bool rampLeft, bool rampRight)
        {
            var roof = new Roof { x0 = x0, x1 = x1, top = top, rampLeft = rampLeft, rampRight = rampRight };
            roof.view = new GameObject("Roof @" + x0.ToString("0"));
            roof.view.transform.SetParent(transform, false);

            int cols = Mathf.RoundToInt(x1 - x0);
            int rows = Mathf.CeilToInt(top - BottomOfWorld);

            for (int c = 0; c < cols; c++)
            {
                float x = x0 + c;
                bool slopeL = rampLeft && c == 0;
                bool slopeR = rampRight && c == cols - 1;

                for (int r = 0; r < rows; r++)
                {
                    // Tile sprites are pivoted top-left, so (x, y) is the tile's top-left corner.
                    float y = top - r;
                    string tile;

                    if (slopeL) tile = r == 0 ? "Tiles/Roof Slope_0" : r == 1 ? "Tiles/Roof Slope_1" : "Tiles/Tiles_1";
                    else if (slopeR) tile = r == 0 ? "Tiles/Roof Slope_2" : r == 1 ? "Tiles/Roof Slope_3" : "Tiles/Tiles_1";
                    else if (r == 0) tile = c == 0 ? "Tiles/Tiles_0" : (c == cols - 1 ? "Tiles/Tiles_2" : "Tiles/Tiles_3");
                    else if (r == 1)
                    {
                        float roll = Rand01;
                        tile = roll < 0.08f ? "Tiles/Tiles_5" : roll < 0.2f ? "Tiles/Tiles_4" : "Tiles/Tiles_1";
                    }
                    else tile = Rand01 < 0.06f ? "Tiles/Tiles_4" : "Tiles/Tiles_1";

                    Art.Spawn(tile, roof.view.transform, new Vector3(x, y, 0f), TileOrder, "Tile");
                }
            }

            roofs.Add(roof);
            return roof;
        }

        void AddObstacle(Roof roof, ObstacleType type, float left)
        {
            float centerX = left + type.width * 0.5f;

            // A parent object per obstacle, which gets knocked over when you stumble into it.
            var holder = new GameObject("Obstacle");
            holder.transform.SetParent(roof.view.transform, false);
            holder.transform.position = new Vector3(centerX, roof.top, 0f);

            // Obstacle sprites are pivoted bottom-centre, so they sit on the roof.
            Art.Spawn(type.sprite, holder.transform, holder.transform.position, ObstacleOrder, "Prop");

            float w = type.width * hitboxShrink, h = type.height * hitboxShrink;
            roof.obstacles.Add(new Obstacle
            {
                hitbox = new Rect(centerX - w * 0.5f, roof.top, w, h),
                view = holder.transform
            });
        }

        // ---------- Queries used by the runner ----------

        /// <summary>Highest ground under any part of the runner's feet.</summary>
        public bool TryGetGround(float x, float halfWidth, out float groundY)
        {
            groundY = float.NegativeInfinity;
            bool found = false;
            foreach (var roof in roofs)
            {
                if (x + halfWidth < roof.x0 || x - halfWidth > roof.x1) continue;
                float sx = Mathf.Clamp(x, roof.x0, roof.x1);   // nearest point of this roof under the runner
                float h = roof.HeightAt(sx);
                if (h > groundY) { groundY = h; found = true; }
            }
            return found;
        }

        /// <summary>
        /// True if the runner's front edge crossed the left wall of a building this frame
        /// while their feet were below its roof (they jumped too late and hit the side).
        /// </summary>
        public bool HitsWall(float prevFront, float newFront, float feetY, out float wallX)
        {
            foreach (var roof in roofs)
            {
                if (prevFront <= roof.x0 + 0.001f && newFront > roof.x0 && feetY < roof.LeftEdgeTop - 0.05f)
                {
                    wallX = roof.x0;
                    return true;
                }
            }
            wallX = 0f;
            return false;
        }

        public Obstacle HitObstacle(Rect runnerBox)
        {
            foreach (var roof in roofs)
                foreach (var ob in roof.obstacles)
                    if (!ob.knocked && ob.hitbox.Overlaps(runnerBox)) return ob;
            return null;
        }

        /// <summary>Used by test mode: a safe spot on the next roof after x.</summary>
        public bool TryFindLandingAhead(float x, out Vector2 spot)
        {
            foreach (var roof in roofs)
            {
                if (roof.FlatStart > x)
                {
                    spot = new Vector2(roof.FlatStart + 1f, roof.top);
                    return true;
                }
            }
            spot = Vector2.zero;
            return false;
        }
    }
}
