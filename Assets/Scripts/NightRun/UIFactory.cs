using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NightRun
{
    /// <summary>
    /// Small helpers for building the menus and HUD in code from Caio's Piskel UI art.
    /// The canvas is designed at 1920x1080, the size the 6x UI exports were drawn for,
    /// so every image is placed at its real pixel size and scales with the window.
    /// No fonts are needed: every word on screen is part of the pixel art.
    /// </summary>
    public static class UIFactory
    {
        public static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        public static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        public static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);
        public static readonly Vector2 TopRight = new Vector2(1f, 1f);

        public static Canvas CreateCanvas(string name, int sortingOrder)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            canvas.pixelPerfect = false;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = 96f;
            return canvas;
        }

        /// <summary>An empty full-screen container. Used for each screen (menu, HUD, pause...).</summary>
        public static GameObject Group(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Stretch(go.GetComponent<RectTransform>());
            return go;
        }

        /// <summary>A Piskel image at its native pixel size.</summary>
        public static Image MakeImage(Transform parent, string spritePath, Vector2 anchor, Vector2 pivot, Vector2 position)
        {
            var go = new GameObject(spritePath, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = Art.Get(spritePath);
            img.raycastTarget = false;

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            if (img.sprite != null) rt.sizeDelta = img.sprite.rect.size;
            return img;
        }

        /// <summary>A 1920x1080 picture that fills the screen, cropping a little on other aspect ratios.</summary>
        public static Image FullScreen(Transform parent, string spritePath)
        {
            var img = MakeImage(parent, spritePath, Center, Center, Vector2.zero);
            var fitter = img.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = 16f / 9f;
            return img;
        }

        /// <summary>A plain coloured square (a Unity UI primitive, no sprite). Used for the level pips.</summary>
        public static Image Block(Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            var go = new GameObject("Block", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>A see-through black layer that dims the game and blocks clicks behind it.</summary>
        public static Image Dim(Transform parent, float alpha)
        {
            var go = new GameObject("Dim", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Stretch(go.GetComponent<RectTransform>());
            var img = go.GetComponent<Image>();
            img.color = new Color(0.03f, 0.02f, 0.08f, alpha);
            img.raycastTarget = true;
            return img;
        }

        /// <summary>
        /// A clickable Piskel button. If a hover sprite is given it swaps to it on mouse-over
        /// (Start / How To Play / Quit have hover versions); otherwise it tints slightly.
        /// </summary>
        public static Button MakeButton(Transform parent, string spritePath, string hoverPath,
                                    Vector2 anchor, Vector2 pivot, Vector2 position, UnityAction onClick)
        {
            var img = MakeImage(parent, spritePath, anchor, pivot, position);
            img.raycastTarget = true;

            var button = img.gameObject.AddComponent<Button>();
            button.targetGraphic = img;

            if (!string.IsNullOrEmpty(hoverPath))
            {
                Sprite hover = Art.Get(hoverPath);
                button.transition = Selectable.Transition.SpriteSwap;
                button.spriteState = new SpriteState { highlightedSprite = hover, pressedSprite = hover };
            }
            else
            {
                button.transition = Selectable.Transition.ColorTint;
                var colors = button.colors;
                colors.highlightedColor = new Color(0.8f, 1f, 1f);
                colors.pressedColor = new Color(0.6f, 0.8f, 0.85f);
                colors.selectedColor = Color.white;
                button.colors = colors;
            }

            // No keyboard navigation between buttons, so Space is only ever "jump".
            button.navigation = new Navigation { mode = Navigation.Mode.None };

            button.onClick.AddListener(() =>
            {
                Sfx.Play("click");
                // Clear the selection so the button doesn't stay highlighted.
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
                onClick();
            });
            return button;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
