using UnityEngine;

namespace NightRun
{
    /// <summary>
    /// The police drone. It stays behind the runner, and how close it gets shows the drone meter:
    ///   meter full -> hangs back at the edge of the screen
    ///   meter half -> moves in close with the searchlight on (danger)
    ///   caught     -> flies over the runner and shines the light on them
    ///   escaped    -> gives up and flies away
    /// Uses Obstacles_3 / Obstacles_4 (police lights flashing) and Obstacles_5 (searchlight cone).
    /// </summary>
    public class DroneChaser : MonoBehaviour
    {
        public enum Mode { Chasing, Catching, Leaving }

        // The runner sits 6 units from the left edge of the screen, so 4 behind keeps the whole
        // drone in view (about 2 units in from the edge) while it's still clearly chasing.
        public float farBehind = 4f;       // units behind the runner when the meter is full
        public float closeBehind = 2.2f;   // units behind when the meter is half (danger)
        public float heightAboveRunner = 3f;   // follows the roof height, like on the level map

        public Mode CurrentMode { get; set; } = Mode.Chasing;
        public int Lives { get; set; }

        RunnerController runner;
        SpriteRenderer body, searchlight;
        Sprite lightsA, lightsB;
        int maxLives;
        float behind, yVelocity, flash;

        public void Init(RunnerController runner, int maxLives)
        {
            this.runner = runner;
            this.maxLives = maxLives;
            Lives = maxLives;
            behind = farBehind + 3f;   // starts off-screen and flies in

            lightsA = Art.Get("Obstacles/Obstacles_3");
            lightsB = Art.Get("Obstacles/Obstacles_4");

            body = gameObject.AddComponent<SpriteRenderer>();
            body.sprite = lightsA;
            body.sortingOrder = 20;

            // The searchlight cell lines up with the drone cell in the sprite sheet, so with both
            // pivoted at the centre the beam comes out from under the drone.
            searchlight = Art.Spawn("Obstacles/Obstacles_5", transform, transform.position, 19, "Searchlight");
            searchlight.color = new Color(1f, 1f, 1f, 0.85f);
            searchlight.enabled = false;

            Vector3 r = runner.transform.position;
            transform.position = new Vector3(r.x - behind, r.y + heightAboveRunner + 1f, 0f);
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || runner == null) return;

            Vector3 r = runner.transform.position;
            Vector3 p = transform.position;
            float bob = Mathf.Sin(Time.time * 3f) * 0.2f;

            switch (CurrentMode)
            {
                case Mode.Chasing:
                    // x is locked to the runner (no lag at high speed); only the gap eases in and out.
                    float target = Lives >= maxLives ? farBehind : closeBehind;
                    behind = Mathf.MoveTowards(behind, target, 2.5f * dt);
                    p.x = r.x - behind;
                    // Height eases towards the runner's height, so jumps don't jerk the drone around,
                    // and it doesn't dive after a runner falling into a gap.
                    p.y = Mathf.SmoothDamp(p.y, Mathf.Max(r.y, -5f) + heightAboveRunner + bob, ref yVelocity, 0.5f);
                    break;

                case Mode.Catching:
                    // Hover above and slightly behind so the beam (pointing down-right) lands on the runner.
                    Vector3 over = new Vector3(r.x - 1.1f, Mathf.Max(r.y, -5f) + 2.3f + bob * 0.3f, 0f);
                    p = Vector3.MoveTowards(p, over, 14f * dt);
                    break;

                case Mode.Leaving:
                    p += new Vector3(-5f, 6f, 0f) * dt;
                    break;
            }
            transform.position = p;

            searchlight.enabled = CurrentMode == Mode.Catching || (CurrentMode == Mode.Chasing && Lives < maxLives);

            // Flashing police lights.
            flash += dt;
            body.sprite = Mathf.FloorToInt(flash * 5f) % 2 == 0 ? lightsA : lightsB;
        }
    }
}
