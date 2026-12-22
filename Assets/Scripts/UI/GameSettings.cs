using System;
using UnityEngine;

namespace Ghost
{
    public static class GameSettings
    {
        const string MasterKey = "MasterVolume";
        const string MusicKey = "MusicVolume";
        const string SfxKey = "SfxVolume";
        const string FullscreenKey = "Fullscreen";

        public static float Master { get; private set; } = 1f;
        public static float Music { get; private set; } = 0.7f;
        public static float Sfx { get; private set; } = 0.9f;
        public static bool Fullscreen { get; private set; } = true;
        public static event Action Changed;

        static bool loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            loaded = false;
            Changed = null;
        }

        public static void Load()
        {
            if (loaded) return;
            loaded = true;
            Master = PlayerPrefs.GetFloat(MasterKey, 1f);
            Music = PlayerPrefs.GetFloat(MusicKey, 0.7f);
            Sfx = PlayerPrefs.GetFloat(SfxKey, 0.9f);
            Fullscreen = PlayerPrefs.GetInt(FullscreenKey, 1) == 1;
            Apply();
        }

        public static void SetMaster(float value)
        {
            Load();
            Master = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(MasterKey, Master);
            Apply();
        }

        public static void SetMusic(float value)
        {
            Load();
            Music = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(MusicKey, Music);
            Apply();
        }

        public static void SetSfx(float value)
        {
            Load();
            Sfx = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(SfxKey, Sfx);
            Apply();
        }

        public static void SetFullscreen(bool value)
        {
            Load();
            Fullscreen = value;
            PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0);
            Apply();
        }

        static void Apply()
        {
            AudioListener.volume = Master;
            Screen.fullScreen = Fullscreen;
            Changed?.Invoke();
        }
    }
}
