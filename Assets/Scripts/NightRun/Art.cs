using System.Collections.Generic;
using UnityEngine;

namespace NightRun
{
    /// <summary>
    /// Loads Caio's sprites from Assets/Resources/NightRun/ by path, e.g. Art.Get("Character/Character_02").
    /// Using Resources means no sprite has to be dragged into an Inspector slot by hand.
    /// Sprites are cached, so each one is only loaded from disk once.
    /// </summary>
    public static class Art
    {
        const string Root = "NightRun/";
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        public static Sprite Get(string path)
        {
            if (cache.TryGetValue(path, out Sprite sprite)) return sprite;

            sprite = Resources.Load<Sprite>(Root + path);
            if (sprite == null)
            {
                // Most likely cause: the PNG is missing, renamed, or was not imported as a Sprite.
                Debug.LogError("[NIGHT RUN] Missing sprite: Assets/Resources/" + Root + path +
                               ".png  (check the file name, then use NIGHT RUN > Reimport Art)");
            }
            cache[path] = sprite;
            return sprite;
        }

        /// <summary>Creates a GameObject with a SpriteRenderer showing the given sprite.</summary>
        public static SpriteRenderer Spawn(string path, Transform parent, Vector3 position, int sortingOrder, string name = null)
        {
            var go = new GameObject(name ?? path);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Get(path);
            sr.sortingOrder = sortingOrder;
            return sr;
        }
    }
}
