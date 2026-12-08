# NIGHT//RUN: Unity setup guide (CA2)

Project: `Desktop\Cyberpunk Game\NIGHT RUN` (Unity 6, Universal 2D, new Input System)

## What's already in the project

| Folder | What it is |
|---|---|
| `Assets/Resources/NightRun/` | Copies of your Piskel art (originals untouched in `Cyberpunk Game`) |
| `Assets/Scripts/NightRun/` | The game code, commented throughout |
| `Assets/Scripts/NightRun/Editor/` | Import settings + `NIGHT RUN` menu (editor only, not in the build) |
| `Assets/Resources/NightRun/Audio/` | Empty: drop sound files here (see "Sound") |

## 1. First run (about 2 minutes)

1. Open the project in Unity Hub and wait for it to finish importing.
2. Check the **Console** (Window > General > Console). It should have no red errors.
3. Open `Assets/Scenes/NightRun` (it has the Main Camera and Global Light 2D the sprites need).
4. Top menu **NIGHT RUN > Add Game To Scene**, then **Ctrl+S**.
5. Set the Game view resolution to **1920x1080 (16:9)** and press **Play**.

If any art looks blurry or the wrong size, use **NIGHT RUN > Reimport Art**.

## 2. How the code fits together

| Script | Job |
|---|---|
| `NightRunGame` | Starts everything: menus, levels, HUD, pause, caught/escaped, level transitions |
| `LevelSettings` | One level's settings + the 5 default levels |
| `JumpPhysics` | The jump arc (shared by the runner and the level so gaps are always fair) |
| `RunnerController` | Auto-run, tap-to-jump (with coyote time + jump buffer), stumbles, falling |
| `LevelGenerator` | Builds one level's rooftops/gaps/obstacles/ramps; checks every gap and obstacle is clearable |
| `DroneChaser` | Police drone: closes in as the meter drops, catches you, or flies off |
| `ParallaxBackground` | Slow-scrolling skyline |
| `OneButton` | The single button: Space / W / Up / click / tap |
| `UIFactory` | Builds menus/HUD from your Piskel UI art (no fonts needed) |
| `Sfx` | Plays optional sounds if you add them |
| `Art` | Loads sprites from `Resources/NightRun` by name |

No Rigidbody2D: the runner's movement is done by hand, and the level answers "how high is the ground here?". That keeps the jump the same every time.

## 3. Levels and tuning from playtests (no code needed)

The game is **6 levels**, easy to hard. Each takes under a minute, about 5 min 15 s of running in total (more with retries).
Each ends at an exit flag. The screen fades to the next level and the drone meter refills.
Caught? **Retry** restarts the level you're on. The squares under the progress bar show which level you're on.

| Level | Length | Speed | Focus (from the CA1 level map) |
|---|---|---|---|
| 1 Warming Up | 45 s | 6 to 6.5 | Flat roofs, small gaps, single obstacles |
| 2 Gaps | 50 s | 6.5 to 7.2 | Commit to the jump: wider gaps, step-ups with obstacles, first ramps |
| 3 Combos | 52 s | 7.2 to 8 | Runs of 3-4 short platforms jumped in rhythm |
| 4 High Rise | 55 s | 8 to 8.8 | Everything so far, more ramps |
| 5 Maglev Line | 57 s | 8.8 to 9.6 | Up to 3 obstacles per roof, lots of two-tile obstacles |
| 6 Final Sprint | 58 s | 9.6 to 10.5 | Fastest, everything at once |

Every level ends like the map: a raised building that slopes down onto the exit flag roof.
Roofs sit low (only the top rows of the buildings are visible), so the skyline fills the screen.

Select **NIGHT RUN Game** in the Hierarchy. In the Inspector:

- **Levels**: open each one to change its **seed** (fixed layout: the same seed always builds the same level; 0 = random every run), length, speeds, gap difficulty, obstacle chance, wide chance (AC unit / coffee sign + vending pair), combo chance, ramp chance, roof widths, skyline tint. You can add or remove levels too.
- **Jump Gravity / Fall Gravity Multiplier / Jump Speed**: jump feel. Raise the fall multiplier for a heavier landing. Gaps and obstacles re-fit to the jump automatically.
- **Stumbles Allowed** (2) / **Meter Recovery Seconds** (0 = strict "stumble twice").
- **Start Level** (testing): jump straight to a later level.
- **Invincible** (testing): can't stumble or die. Use it to time the full game, then **turn it off**.

If the values look wrong after updating the scripts, right-click the **Night Run Game** component > **Reset**.

The pause screen turns the music down until you resume.

Write down what you change after each playtest. It's evidence of iteration for the rubric.

## 4. Sound (optional, approved sources only)

Put files in `Assets/Resources/NightRun/Audio/` with these exact names (`.wav`/`.mp3`/`.ogg`):
`stumble`, `caught`, `escaped`, `click`, `recover` (SFX from **Pixabay**) and two looping tracks from **Incompetech** (credit Kevin MacLeod): `menu` (calm, plays on the menus) and `music` (fast, plays during the levels and carries on through retries and level changes).

## 5. Build for Windows

**Quick way:** close Unity, then double-click `Build NIGHT RUN.bat` in the `Cyberpunk Game` folder. It builds to `Cyberpunk Game\NIGHT RUN Build\NIGHT RUN.exe` and writes `build-log.txt`. Inside the editor the same build is **NIGHT RUN > Build Windows**.

Manual way:

1. **File > Build Profiles** (Build Settings in older versions) > **Windows**.
2. Under **Scene List**, make sure `Scenes/NightRun` is listed and ticked (**Add Open Scenes**).
3. **Player Settings**: Company Name, Product Name `NIGHT RUN`, Fullscreen Mode as you like.
4. **Build** into a new empty folder, e.g. `Desktop\NIGHT RUN Build`.
5. Run the `.exe` and play it start to finish once before submitting.

## 6. Hosting (from the brief)

- **Build**: zip the build folder, then upload to itch.io (Kind of project: Downloadable, Windows) *or* Google Drive/WeTransfer/GoFile/GitHub.
- **Project**: zip the `NIGHT RUN` folder **without** `Library`, `Temp`, `Logs`, `UserSettings` (they're huge and Unity rebuilds them), then upload to Google Drive/GitHub.
- Test both links in a private/incognito window.

## 7. Submission document checklist

The brief bans AI for this document and the playtest notes, so **you write these yourself**. Use this as a checklist only:

- [ ] Game overview
- [ ] Your name and student number
- [ ] Team roles (if any)
- [ ] Screenshots: main menu, How To Play, game in action, caught/escaped screens
- [ ] Self-testing notes (your own runs: what broke, what you changed)
- [ ] External testing notes: real testers, their real feedback
- [ ] For the 70+ band: tester quotes, photos/video of sessions, before/after iterations
- [ ] Links to the hosted build and project

**Asset credits** to list: all art by you (Piskel/Figma); sound from Pixabay / Incompetech (if used). Code: written with AI as a scripting reference (check how your lecturer wants this declared).
