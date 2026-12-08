using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace NightRun
{
    /// <summary>
    /// The game's single button. Space, W, Up Arrow, a left mouse click or a screen tap
    /// all count as the same "jump" press, so the game stays a true one-button game.
    ///
    /// The project uses Unity's new Input System (Project Settings > Player > Active Input Handling),
    /// so the code reads devices directly. The #else branch keeps it working if the
    /// old Input Manager is switched on instead.
    /// </summary>
    public static class OneButton
    {
        /// <summary>True on the frame the jump button goes down.</summary>
        public static bool JumpPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame))
                return true;

            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && !PointerOverUI())
                return true;

            var touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.wasPressedThisFrame && !PointerOverUI())
                return true;

            return false;
#else
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
                return true;
            return Input.GetMouseButtonDown(0) && !PointerOverUI();
#endif
        }

        /// <summary>Esc or P toggles pause. This is not part of the one-button gameplay.</summary>
        public static bool PausePressed()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            return kb != null && (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
#endif
        }

        // Stops a click on the pause button from also making the runner jump.
        static bool PointerOverUI()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }
    }
}
