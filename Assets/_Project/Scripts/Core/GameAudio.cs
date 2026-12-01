using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Core
{
    /// <summary>Volúmenes de música y efectos (se recuerdan entre sesiones) y reproducción de efectos de sonido.</summary>
    public static class GameAudio
    {
        private const string MusicKey = "WizardArena.MusicVolume";
        private const string SfxKey = "WizardArena.SfxVolume";
        private const int PoolSize = 12;
        private const float MinInterval = 0.04f;

        private static float music = -1f;
        private static float effects = -1f;
        private static AudioSource[] pool;
        private static int next;
        private static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        private static readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();

        public static event Action Changed;

        public static float MusicVolume
        {
            get
            {
                if (music < 0f) music = PlayerPrefs.GetFloat(MusicKey, 0.7f);
                return music;
            }
            set
            {
                music = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(MusicKey, music);
                Changed?.Invoke();
            }
        }

        public static float SfxVolume
        {
            get
            {
                if (effects < 0f) effects = PlayerPrefs.GetFloat(SfxKey, 0.8f);
                return effects;
            }
            set
            {
                effects = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(SfxKey, effects);
                Changed?.Invoke();
            }
        }

        /// <summary>Reproduce un efecto de la carpeta Resources/Sfx. Si no existe, no hace nada.</summary>
        public static void Play(string name, float volume = 1f, float pitchVariance = 0.06f)
        {
            if (SfxVolume <= 0f) return;

            if (lastPlayed.TryGetValue(name, out float last) && Time.unscaledTime - last < MinInterval) return;
            lastPlayed[name] = Time.unscaledTime;

            if (!clips.TryGetValue(name, out AudioClip clip))
            {
                clip = Resources.Load<AudioClip>("Sfx/" + name);
                clips[name] = clip;
            }
            if (clip == null) return;

            AudioSource source = NextSource();
            source.pitch = 1f + UnityEngine.Random.Range(-pitchVariance, pitchVariance);
            source.volume = volume * SfxVolume;
            source.clip = clip;
            source.Play();
        }

        private static AudioSource NextSource()
        {
            if (pool == null || pool[0] == null)
            {
                GameObject host = new GameObject("Efectos de sonido");
                UnityEngine.Object.DontDestroyOnLoad(host);
                pool = new AudioSource[PoolSize];
                for (int i = 0; i < PoolSize; i++)
                {
                    pool[i] = host.AddComponent<AudioSource>();
                    pool[i].playOnAwake = false;
                    pool[i].ignoreListenerPause = true; // los sonidos de menú suenan con el juego en pausa
                }
            }
            AudioSource source = pool[next];
            next = (next + 1) % PoolSize;
            return source;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            music = effects = -1f;
            pool = null;
            next = 0;
            clips.Clear();
            lastPlayed.Clear();
            Changed = null;
        }
    }
}
