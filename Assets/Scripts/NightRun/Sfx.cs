using System.Collections.Generic;
using UnityEngine;

namespace NightRun
{
    /// <summary>
    /// Optional sound. Drop audio files into Assets/Resources/NightRun/Audio/ with these exact names
    /// (any of .wav / .mp3 / .ogg) and they play automatically:
    ///   stumble, caught, escaped, click, recover   (sound effects, e.g. from Pixabay)
    ///   menu                                             (calm looping track for the menus, e.g. from Incompetech)
    ///   music                                            (fast looping track for gameplay, e.g. from Incompetech)
    /// If a file is not there, nothing plays and nothing breaks.
    /// </summary>
    public static class Sfx
    {
        static AudioSource effects, music;
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

        public static void Init(GameObject host)
        {
            effects = host.AddComponent<AudioSource>();
            effects.playOnAwake = false;
            effects.volume = EffectsVolume;

            music = host.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.loop = true;
            music.volume = MusicVolume;
        }

        // Overall volumes, turned down after playtesting (they were too loud).
        const float MusicVolume = 0.3f, PausedMusicVolume = 0.08f, EffectsVolume = 0.4f;

        /// <summary>Turns the music right down (pause screen) or back up.</summary>
        public static void MusicQuiet(bool quiet)
        {
            if (music != null) music.volume = quiet ? PausedMusicVolume : MusicVolume;
        }

        public static void Play(string name, float volume = 1f)
        {
            AudioClip clip = Load(name);
            if (effects != null && clip != null) effects.PlayOneShot(clip, volume);
        }

        public static void Music(string name)
        {
            AudioClip clip = Load(name);
            if (music == null || clip == null || music.clip == clip) return;
            music.clip = clip;
            music.Play();
        }

        static AudioClip Load(string name)
        {
            if (!clips.TryGetValue(name, out AudioClip clip))
            {
                clip = Resources.Load<AudioClip>("NightRun/Audio/" + name); // null if the file isn't there
                clips[name] = clip;
            }
            return clip;
        }
    }
}
