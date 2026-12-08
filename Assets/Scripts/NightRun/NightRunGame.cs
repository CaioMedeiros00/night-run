using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace NightRun
{
    public enum GameState { MainMenu, HowToPlay, Playing, Paused, Ending, Result }

    /// <summary>
    /// NIGHT//RUN: the whole game starts from this one component.
    /// Put it on an empty GameObject in the scene (or use the menu NIGHT RUN > Add Game To Scene) and press Play.
    ///
    /// Game loop:
    ///   Main Menu -> (How To Play) -> Level 1 -> Level 2 -> ... -> Level 6 -> ESCAPED
    ///   Caught in any level -> CAUGHT -> Retry (same level) or Main Menu
    ///
    /// Rules (the same as the How To Play screen):
    ///   Tap to jump. Jump over obstacles. Don't fall in the gaps.
    ///   Stumble twice and the drone catches you. Reach the exit flag to escape.
    ///   Each level ends at an exit flag; the drone meter refills at the start of every level.
    ///
    /// Every tuning value below shows up in the Inspector, so playtest changes don't need code.
    /// </summary>
    public class NightRunGame : MonoBehaviour
    {
        [Header("Levels (in order, easy to hard). Edit each one after playtests.")]
        public LevelSettings[] levels = LevelSettings.Defaults();

        // When the default levels (or other defaults) change in code, this makes scenes saved with
        // the old values pick up the new ones. Bump it whenever a default changes.
        const int DefaultLevelsVersion = 8;
        [SerializeField, HideInInspector] int levelsVersion;

        [Header("Jump feel")]
        [Tooltip("Gravity while rising. Higher = quicker, less floaty jump.")]
        public float jumpGravity = 75f;
        [Tooltip("Extra gravity while falling. 1 = floaty, 1.5 = snappy, 2+ = very heavy.")]
        public float fallGravityMultiplier = 1.5f;
        [Tooltip("Upward speed at take-off. Higher = higher jump.")]
        public float jumpSpeed = 20f;

        [Header("Drone meter")]
        [Tooltip("Stumbles before the drone catches you. The HUD art has 2 segments.")]
        public int stumblesAllowed = 2;
        [Tooltip("Seconds without stumbling to win back one meter segment. 0 = never (strict 'stumble twice').")]
        public float meterRecoverySeconds = 0f;

        [Header("Camera")]
        public float lookAhead = 4f;          // the camera sits this far ahead so you can see what's coming
        public float cameraSize = 5.625f;     // 11.25 units tall = 180 px of the 1x art (the background height)

        [Header("Testing (turn off before building)")]
        [Tooltip("Can't stumble or die. Use it to time the full game.")]
        public bool invincible;
        public bool skipMenu;
        [Tooltip("Start from this level (1 = first). Handy for testing later levels.")]
        public int startLevel = 1;

        public GameState State { get; private set; }

        // Scene objects
        Camera cam;
        GameObject world;
        RunnerController runner;
        LevelGenerator level;
        DroneChaser drone;
        ParallaxBackground skyline;

        // UI
        GameObject menuScreen, howScreen, hud, pauseScreen, endScreen;
        Image meter, objective, warning, endSign, fade;
        Image[] levelPips;
        RectTransform marker;
        Sprite[] meterSprites;
        Sprite caughtSprite, escapedSprite;
        const float MarkerStart = 10f, MarkerEnd = 505f;   // pixel range along the progress bar art

        // Pip colours, picked from the HUD palette.
        static readonly Color PipDone = new Color32(94, 225, 230, 255);    // cyan
        static readonly Color PipCurrent = new Color32(247, 178, 72, 255); // orange
        static readonly Color PipLocked = new Color32(30, 38, 66, 255);    // dark navy

        // Run state
        int currentLevel;   // 0-based index into levels
        int lives;
        float runTime, sinceStumble, objectiveTimer, endTimer;
        bool escaped, levelCleared;

        LevelSettings Current => levels[currentLevel];
        bool IsLastLevel => currentLevel >= levels.Length - 1;
        JumpPhysics Jump => new JumpPhysics(jumpGravity, fallGravityMultiplier, jumpSpeed);

        // ------------------------------------------------------------------ Setup

        void OnValidate() => UpgradeLevels();   // runs in the Editor when the scene loads or a value changes

        void UpgradeLevels()
        {
            if (levels == null || levels.Length == 0 || levelsVersion < 7)
            {
                if (levelsVersion < 7) jumpSpeed = 20f;   // v7: back to the original jump
                levels = LevelSettings.Defaults();
                levelsVersion = DefaultLevelsVersion;
            }
            else if (levelsVersion < 8)
            {
                // v8: fixed layouts. Only adds the default seeds, so any level values tuned
                // in the Inspector after playtests are kept.
                LevelSettings[] d = LevelSettings.Defaults();
                for (int i = 0; i < levels.Length; i++)
                    if (levels[i].seed == 0) levels[i].seed = i < d.Length ? d[i].seed : 100 * (i + 1) + i + 1;
                levelsVersion = DefaultLevelsVersion;
            }
        }

        void Awake()
        {
            UpgradeLevels();

            Application.targetFrameRate = 60;
            SetupCamera();
            EnsureEventSystem();
            Sfx.Init(cam.gameObject);
            BuildUI();

            if (skipMenu) StartGame();
            else ShowMenu();
        }

        void SetupCamera()
        {
            cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            cam.orthographic = true;
            cam.orthographicSize = cameraSize;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(20, 14, 42, 255);
            cam.transform.position = new Vector3(0f, 0f, -10f);
        }

        void EnsureEventSystem()
        {
            // UI buttons need an EventSystem. The project uses the new Input System,
            // so it needs the matching input module.
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        void BuildUI()
        {
            Transform root = UIFactory.CreateCanvas("NIGHT RUN UI", 10).transform;
            Vector2 c = UIFactory.Center;

            // ---- HUD ----
            hud = UIFactory.Group(root, "HUD");
            meterSprites = new[] { Art.Get("HUD/Drone Meter_0"), Art.Get("HUD/Drone Meter_1"), Art.Get("HUD/Drone Meter_2") };
            meter = UIFactory.MakeImage(hud.transform, "HUD/Drone Meter_0", UIFactory.TopLeft, UIFactory.TopLeft, new Vector2(32f, -32f));

            Image bar = UIFactory.MakeImage(hud.transform, "HUD/HUD Progress Bar", UIFactory.TopCenter, UIFactory.TopCenter, new Vector2(0f, -50f));
            marker = UIFactory.MakeImage(bar.transform, "HUD/HUD Runner Marker", new Vector2(0f, 0.5f), c, new Vector2(MarkerStart, 0f)).rectTransform;

            // One small square per level under the progress bar: done / current / still to come.
            levelPips = new Image[levels.Length];
            const float pipSize = 24f, pipGap = 14f;
            float rowWidth = levels.Length * pipSize + (levels.Length - 1) * pipGap;
            for (int i = 0; i < levels.Length; i++)
            {
                float x = -rowWidth * 0.5f + pipSize * 0.5f + i * (pipSize + pipGap);
                levelPips[i] = UIFactory.Block(hud.transform, UIFactory.TopCenter, new Vector2(x, -118f), new Vector2(pipSize, pipSize), PipLocked);
            }

            UIFactory.MakeButton(hud.transform, "HUD/HUD Pause", null, UIFactory.TopRight, UIFactory.TopRight, new Vector2(-32f, -32f), Pause);
            objective = UIFactory.MakeImage(hud.transform, "HUD/HUD Objective", UIFactory.TopCenter, UIFactory.TopCenter, new Vector2(0f, -170f));
            warning = UIFactory.MakeImage(hud.transform, "HUD/HUD Warning", UIFactory.TopCenter, UIFactory.TopCenter, new Vector2(0f, -170f));

            // ---- Pause ----
            pauseScreen = UIFactory.Group(root, "Pause");
            UIFactory.Dim(pauseScreen.transform, 0.6f);
            Image pausePanel = UIFactory.MakeImage(pauseScreen.transform, "Menu/Menu Panel", c, c, Vector2.zero);
            UIFactory.MakeButton(pausePanel.transform, "Menu/Back", null, c, c, new Vector2(0f, 150f), Resume);
            UIFactory.MakeButton(pausePanel.transform, "Menu/Retry", null, c, c, new Vector2(0f, 0f), RetryLevel);
            UIFactory.MakeButton(pausePanel.transform, "Menu/Main Menu", null, c, c, new Vector2(0f, -150f), BackToMenu);

            // ---- Caught / Escaped ----
            endScreen = UIFactory.Group(root, "End Screen");
            UIFactory.Dim(endScreen.transform, 0.55f);
            caughtSprite = Art.Get("Menu/CAUGHT Sign");
            escapedSprite = Art.Get("Menu/ESCAPED Sign");
            endSign = UIFactory.MakeImage(endScreen.transform, "Menu/CAUGHT Sign", c, c, new Vector2(0f, 200f));
            UIFactory.MakeButton(endScreen.transform, "Menu/Retry", null, c, c, new Vector2(0f, -40f), RetryLevel);
            UIFactory.MakeButton(endScreen.transform, "Menu/Main Menu", null, c, c, new Vector2(0f, -190f), BackToMenu);

            // ---- How To Play ----
            howScreen = UIFactory.Group(root, "How To Play");
            UIFactory.FullScreen(howScreen.transform, "Menu/How To Play Screen");
            UIFactory.MakeButton(howScreen.transform, "Menu/Back", null, c, c, new Vector2(0f, -400f), ShowMenu);

            // ---- Main menu ----
            menuScreen = UIFactory.Group(root, "Main Menu");
            UIFactory.FullScreen(menuScreen.transform, "Environment/BG - 6x");
            UIFactory.MakeImage(menuScreen.transform, "Menu/NIGHT RUN Logo", c, c, new Vector2(0f, 340f));
            Image panel = UIFactory.MakeImage(menuScreen.transform, "Menu/Menu Panel", c, c, new Vector2(0f, -150f));
            UIFactory.MakeButton(panel.transform, "Menu/Start", "Menu/Start - Hover", c, c, new Vector2(0f, 150f), StartGame);
            UIFactory.MakeButton(panel.transform, "Menu/How To Play", "Menu/How To Play - Hover", c, c, new Vector2(0f, 0f), ShowHowToPlay);
            UIFactory.MakeButton(panel.transform, "Menu/Quit", "Menu/Quit - Hover", c, c, new Vector2(0f, -150f), Quit);

            // ---- Fade (on top of everything, used between levels) ----
            fade = UIFactory.Dim(root, 0f);
            fade.color = new Color(0f, 0f, 0f, 0f);
            fade.raycastTarget = false;
        }

        // ------------------------------------------------------------------ Screens

        void ShowOnly(GameObject screen)
        {
            menuScreen.SetActive(screen == menuScreen);
            howScreen.SetActive(screen == howScreen);
            hud.SetActive(screen == hud);
            pauseScreen.SetActive(false);
            endScreen.SetActive(screen == endScreen);
        }

        void ShowMenu()
        {
            StopAllCoroutines();
            SetFade(0f);
            ClearWorld();
            Time.timeScale = 1f;
            State = GameState.MainMenu;
            ShowOnly(menuScreen);
            Sfx.MusicQuiet(false);
            Sfx.Music("menu");   // calm track on the menus (How To Play keeps it playing)
        }

        void ShowHowToPlay()
        {
            State = GameState.HowToPlay;
            ShowOnly(howScreen);
        }

        void BackToMenu() => ShowMenu();

        void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ------------------------------------------------------------------ Levels

        void StartGame() => StartLevel(Mathf.Clamp(startLevel - 1, 0, levels.Length - 1));

        void RetryLevel() => StartLevel(currentLevel);

        void StartLevel(int index)
        {
            StopAllCoroutines();   // cancel any level transition that's running
            SetFade(0f);
            BuildLevel(index);
            Sfx.MusicQuiet(false);
            // Fast track for the chase. Retrying or moving to the next level keeps it going
            // (Sfx.Music ignores a call for the track that's already playing).
            Sfx.Music("music");
        }

        /// <summary>Builds the world for one level. Called by StartLevel and by the NextLevel transition.</summary>
        void BuildLevel(int index)
        {
            ClearWorld();
            Time.timeScale = 1f;
            currentLevel = index;

            world = new GameObject("World - " + Current.name);

            skyline = new GameObject("Skyline").AddComponent<ParallaxBackground>();
            skyline.transform.SetParent(world.transform, false);
            skyline.Init("Environment/Background NoRooftop - 6x");
            skyline.SetTint(Current.skylineTint);

            level = new GameObject("Level").AddComponent<LevelGenerator>();
            level.transform.SetParent(world.transform, false);
            level.Init(Current, Jump, 0.25f);

            runner = new GameObject("Runner").AddComponent<RunnerController>();
            runner.transform.SetParent(world.transform, false);
            runner.Jump = Jump;
            runner.invincible = invincible;
            runner.Init(level);
            runner.transform.position = new Vector3(level.StartX, level.StartTop, 0f);
            runner.BaseSpeed = Current.startSpeed;
            runner.Stumbled += OnStumbled;
            runner.FellInGap += OnFellInGap;

            drone = new GameObject("Drone").AddComponent<DroneChaser>();
            drone.transform.SetParent(world.transform, false);
            drone.Init(runner, stumblesAllowed);

            lives = stumblesAllowed;   // the meter refills at the start of every level
            runTime = 0f;
            sinceStumble = 0f;
            objectiveTimer = 3f;
            escaped = false;
            levelCleared = false;

            for (int i = 0; i < levelPips.Length; i++)
                levelPips[i].color = i < currentLevel ? PipDone : i == currentLevel ? PipCurrent : PipLocked;

            State = GameState.Playing;
            ShowOnly(hud);
            FollowCamera();   // build the first stretch of roofs before the first frame
        }

        void ClearWorld()
        {
            if (world != null) Destroy(world);
            world = null;
            runner = null;
            level = null;
            drone = null;
            skyline = null;
        }

        void Update()
        {
            switch (State)
            {
                case GameState.Playing:
                    if (OneButton.PausePressed()) { Pause(); break; }

                    runTime += Time.deltaTime;
                    runner.BaseSpeed = Current.SpeedAtTime(runTime);

                    // Optional: win back a meter segment after a clean stretch.
                    sinceStumble += Time.deltaTime;
                    if (meterRecoverySeconds > 0f && lives < stumblesAllowed && sinceStumble >= meterRecoverySeconds)
                    {
                        lives++;
                        sinceStumble = 0f;
                        drone.Lives = lives;
                        Sfx.Play("recover");
                    }

                    if (level.Finished && runner.transform.position.x >= level.GoalX) ReachedExit();
                    break;

                case GameState.Paused:
                    if (OneButton.PausePressed()) Resume();
                    break;

                case GameState.Ending:
                    if (levelCleared) break;   // the NextLevel coroutine is handling it
                    endTimer -= Time.deltaTime;
                    if (endTimer <= 0f) ShowResult();
                    break;
            }
        }

        void LateUpdate()
        {
            if (world == null) return;
            FollowCamera();
            UpdateHud();
        }

        void FollowCamera()
        {
            float camX = runner.transform.position.x + lookAhead;
            cam.transform.position = new Vector3(camX, 0f, -10f);
            float halfWidth = cam.orthographicSize * cam.aspect;
            skyline.Follow(camX, 0f);
            level.Stream(camX - halfWidth, camX + halfWidth);
        }

        // ------------------------------------------------------------------ Events

        void OnStumbled()
        {
            if (State != GameState.Playing) return;
            lives--;
            sinceStumble = 0f;
            drone.Lives = lives;
            Sfx.Play("stumble");
            if (lives <= 0) Caught();
        }

        void OnFellInGap()
        {
            if (State != GameState.Playing) return;
            lives = 0;
            Caught();
        }

        void Caught()
        {
            State = GameState.Ending;
            escaped = false;
            endTimer = 1.6f;
            runner.Stop(true, 4f);
            drone.CurrentMode = DroneChaser.Mode.Catching;
            Sfx.Play("caught");
        }

        void ReachedExit()
        {
            State = GameState.Ending;
            runner.Stop(true, 1.5f);
            drone.CurrentMode = DroneChaser.Mode.Leaving;
            Sfx.Play("escaped");

            if (IsLastLevel)
            {
                escaped = true;   // beat the final level: ESCAPED screen
                endTimer = 1.8f;
            }
            else
            {
                levelCleared = true;
                StartCoroutine(NextLevel());
            }
        }

        IEnumerator NextLevel()
        {
            yield return new WaitForSeconds(1.2f);   // let the runner stop and the drone fly off
            yield return FadeTo(1f, 0.35f);
            BuildLevel(currentLevel + 1);              // screen is black while the next level is built
            yield return FadeTo(0f, 0.35f);
        }

        IEnumerator FadeTo(float target, float duration)
        {
            float start = fade.color.a;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                SetFade(Mathf.Lerp(start, target, t / duration));
                yield return null;
            }
            SetFade(target);
        }

        void SetFade(float alpha)
        {
            if (fade != null) fade.color = new Color(0f, 0f, 0f, alpha);
        }

        void ShowResult()
        {
            State = GameState.Result;
            endSign.sprite = escaped ? escapedSprite : caughtSprite;
            if (endSign.sprite != null) endSign.rectTransform.sizeDelta = endSign.sprite.rect.size;
            ShowOnly(endScreen);
        }

        void Pause()
        {
            if (State != GameState.Playing) return;
            State = GameState.Paused;
            Time.timeScale = 0f;
            pauseScreen.SetActive(true);
            Sfx.MusicQuiet(true);   // music drops right down while paused
        }

        void Resume()
        {
            if (State != GameState.Paused) return;
            State = GameState.Playing;
            Time.timeScale = 1f;
            pauseScreen.SetActive(false);
            Sfx.MusicQuiet(false);
        }

        // ------------------------------------------------------------------ HUD

        void UpdateHud()
        {
            if (!hud.activeSelf) return;

            // Meter art: 0 = full, 1 = half, 2 = empty.
            int frame = lives >= stumblesAllowed ? 0 : lives <= 0 ? 2 : 1;
            meter.sprite = meterSprites[frame];

            // Progress through the current level.
            float progress = Mathf.InverseLerp(level.StartX, level.GoalX, runner.transform.position.x);
            marker.anchoredPosition = new Vector2(Mathf.Lerp(MarkerStart, MarkerEnd, progress), 0f);

            objectiveTimer -= Time.deltaTime;
            bool danger = State == GameState.Playing && lives > 0 && lives < stumblesAllowed;
            objective.enabled = objectiveTimer > 0f && !danger;
            // Blinks 3 times a second; unscaled so it keeps blinking on the pause screen.
            warning.enabled = danger && Mathf.FloorToInt(Time.unscaledTime * 3f) % 2 == 0;
        }
    }
}
