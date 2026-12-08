using UnityEngine;

namespace NightRun
{
    /// <summary>
    /// Scrolls the city skyline (Background NoRooftop) slowly behind the rooftops so it looks far away.
    /// Four copies are laid side by side and moved along as the camera passes them,
    /// so the skyline never runs out, even on ultrawide screens.
    /// </summary>
    public class ParallaxBackground : MonoBehaviour
    {
        [Tooltip("0 = fixed to the camera, 1 = moves like the rooftops. Small = far away.")]
        public float scrollFactor = 0.12f;

        SpriteRenderer[] copies;
        float width;

        public void Init(string spritePath)
        {
            Sprite sprite = Art.Get(spritePath);
            if (sprite == null) return;
            width = sprite.bounds.size.x;   // 1920 px / 96 PPU = 20 units, exactly one 16:9 screen

            copies = new SpriteRenderer[4];
            for (int i = 0; i < copies.Length; i++)
                copies[i] = Art.Spawn(spritePath, transform, Vector3.zero, -100, "Skyline " + i);
        }

        /// <summary>Tints the skyline (each level has its own colour).</summary>
        public void SetTint(Color tint)
        {
            if (copies == null) return;
            foreach (var sr in copies) sr.color = tint;
        }

        /// <summary>Called by NightRunGame after the camera has moved.</summary>
        public void Follow(float cameraX, float cameraY)
        {
            if (copies == null) return;
            // How far the skyline has scrolled, wrapped to one image width.
            float offset = Mathf.Repeat(cameraX * scrollFactor, width);
            float baseX = cameraX - offset;
            for (int i = 0; i < copies.Length; i++)
                copies[i].transform.position = new Vector3(baseX + (i - 1) * width, cameraY, 0f);
        }
    }
}
