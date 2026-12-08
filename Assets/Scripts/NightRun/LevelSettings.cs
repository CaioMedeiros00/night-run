using UnityEngine;

namespace NightRun
{
    /// <summary>
    /// The settings for one level. NightRunGame holds a list of these, ordered easy to hard,
    /// and every value can be edited in the Inspector (Levels list) after a playtest.
    /// </summary>
    [System.Serializable]
    public class LevelSettings
    {
        public string name = "Level";

        [Tooltip("Fixes this level's layout: the same seed always builds the same rooftops, gaps and obstacles. " +
                 "Change it to try a different layout; 0 = a new random layout every run.")]
        public int seed = 0;

        [Tooltip("Roughly how long a clean run of this level takes, in seconds.")]
        public float lengthSeconds = 60f;

        [Tooltip("Run speed at the start and at the end of this level (tiles per second).")]
        public float startSpeed = 6f;
        public float endSpeed = 7f;

        [Tooltip("0 = short gaps, 1 = gaps right at the edge of what the jump can clear.")]
        [Range(0f, 1f)] public float gapDifficulty = 0.3f;

        [Tooltip("Chance of an obstacle at each free spot on a roof.")]
        [Range(0f, 1f)] public float obstacleChance = 0.5f;
        [Range(0, 3)] public int maxObstaclesPerRoof = 1;

        [Tooltip("Chance that the next section is a 'combo': 3-4 short platforms in a row, jumped in rhythm.")]
        [Range(0f, 1f)] public float comboChance = 0f;

        [Tooltip("Roofs at different heights (step-ups and drops).")]
        public bool heightChanges;
        [Tooltip("Chance of a sloped edge (Roof Slope tiles) on each side of a roof.")]
        [Range(0f, 1f)] public float rampChance = 0f;
        [Tooltip("Share of obstacles that are the two-tile AC unit. Kept at 0 for the slow levels (1-2); " +
                 "only placed when the speed makes it fair to clear (from late level 3).")]
        [Range(0f, 1f)] public float wideChance = 0f;

        [Tooltip("Roof width range, in tiles. Narrower roofs = more jumps.")]
        public int minRoofWidth = 14;
        public int maxRoofWidth = 24;

        [Tooltip("Colour tint for the skyline, so each level looks a bit different.")]
        public Color skylineTint = Color.white;

        // ---- Speed curve inside the level: straight line from startSpeed to endSpeed ----

        float Acceleration => (endSpeed - startSpeed) / Mathf.Max(lengthSeconds, 0.01f);

        public float SpeedAtTime(float t) => Mathf.Lerp(startSpeed, endSpeed, t / Mathf.Max(lengthSeconds, 0.01f));

        /// <summary>Level length in tiles = average speed * time.</summary>
        public float Length => (startSpeed + endSpeed) * 0.5f * lengthSeconds;

        /// <summary>Speed the runner will have after running d tiles (v^2 = u^2 + 2as).</summary>
        public float SpeedAtDistance(float d)
        {
            float a = Acceleration;
            if (Mathf.Abs(a) < 0.0001f) return startSpeed;
            if (d >= Length) return endSpeed;
            return Mathf.Sqrt(Mathf.Max(startSpeed * startSpeed + 2f * a * Mathf.Max(d, 0f), 0.01f));
        }

        // ---- The six default levels (each under a minute, about 5 min 15 s in total) ----
        // Built on Caio's CA1 level map: Warming Up -> Gaps -> Combos -> Final Sprint,
        // with two extra levels that mix everything before the finale.

        public static LevelSettings[] Defaults()
        {
            return new[]
            {
                // Establish movement: flat roofs, small gaps, single obstacles.
                new LevelSettings { name = "1 - Warming Up", seed = 101, lengthSeconds = 45f, startSpeed = 6f, endSpeed = 6.5f,
                    gapDifficulty = 0.2f, obstacleChance = 0.6f, maxObstaclesPerRoof = 1, wideChance = 0f,
                    minRoofWidth = 9, maxRoofWidth = 14, skylineTint = Color.white },

                // Commit to the jump: wider gaps, step-ups with obstacles on top.
                new LevelSettings { name = "2 - Gaps", seed = 202, lengthSeconds = 50f, startSpeed = 6.5f, endSpeed = 7.2f,
                    gapDifficulty = 0.45f, obstacleChance = 0.65f, maxObstaclesPerRoof = 2, wideChance = 0f, heightChanges = true, rampChance = 0.2f,
                    minRoofWidth = 8, maxRoofWidth = 13, skylineTint = new Color(0.95f, 0.9f, 1f) },

                // Maintain the rhythm: runs of short platforms.
                new LevelSettings { name = "3 - Combos", seed = 303, lengthSeconds = 52f, startSpeed = 7.2f, endSpeed = 8f,
                    gapDifficulty = 0.5f, obstacleChance = 0.7f, maxObstaclesPerRoof = 2, wideChance = 0.35f, heightChanges = true, rampChance = 0.25f,
                    comboChance = 0.3f, minRoofWidth = 7, maxRoofWidth = 12, skylineTint = new Color(1f, 0.85f, 0.95f) },

                new LevelSettings { name = "4 - High Rise", seed = 404, lengthSeconds = 55f, startSpeed = 8f, endSpeed = 8.8f,
                    gapDifficulty = 0.62f, obstacleChance = 0.8f, maxObstaclesPerRoof = 2, wideChance = 0.45f, heightChanges = true, rampChance = 0.35f,
                    comboChance = 0.25f, minRoofWidth = 7, maxRoofWidth = 11, skylineTint = new Color(0.9f, 1f, 0.92f) },

                new LevelSettings { name = "5 - Maglev Line", seed = 505, lengthSeconds = 57f, startSpeed = 8.8f, endSpeed = 9.6f,
                    gapDifficulty = 0.72f, obstacleChance = 0.85f, maxObstaclesPerRoof = 3, wideChance = 0.5f, heightChanges = true, rampChance = 0.4f,
                    comboChance = 0.3f, minRoofWidth = 6, maxRoofWidth = 10,
                    skylineTint = new Color(0.85f, 0.9f, 1f) },

                // Finish with momentum: fastest, everything at once.
                new LevelSettings { name = "6 - Final Sprint", seed = 606, lengthSeconds = 58f, startSpeed = 9.6f, endSpeed = 10.5f,
                    gapDifficulty = 0.82f, obstacleChance = 0.9f, maxObstaclesPerRoof = 3, wideChance = 0.55f, heightChanges = true, rampChance = 0.4f,
                    comboChance = 0.35f, minRoofWidth = 6, maxRoofWidth = 10,
                    skylineTint = new Color(1f, 0.8f, 0.82f) },
            };
        }
    }
}
