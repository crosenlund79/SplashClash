using System;
using System.Collections.Generic;
using FrogBox.AudioVolume;
using UnityEngine;

namespace SplashClash
{
    public enum Sfx
    {
        Spray, WideBurst, Cannon, SlugHit, PressureBlast, Patter, HitBody, Bonk, Throw, ChargeFull, BurstSmall, BurstMedium, BurstLarge, BurstXXL,
        Boing, Trip, Yelp, Soaked, BubblePop, Respawn, Refill, Empty, Select, Step, StepWet, Jump, Land, Ability, Inflate, Deflate, Sprinkler, Barrel, Ready,
        Countdown, Go, FinalTick, Whistle, Victory, Defeat, Click, Hover, Headshot, Ragdoll, HitMarker,
        GunPistol, GunRapid, GunRifle, GunLong, GunDrench, PumpUp, Reload, ReloadDone, Swap, StreamHit, SplashHit, DirectHit, PowerHit, MarkDirect, MarkPower, Cloth, ShakeOff, Drop, Cheer, ZoneMove, ZoneGain, Score,
        MarkStream, MarkSplash
    }

    /// <summary>
    /// Pooled one-shots. Clips are found by name in Resources/Audio/Sfx (Name_0, Name_1, ...), so replacing a sound is a matter of
    /// replacing files. Volumes go through the FrogBox audio-volume module.
    /// </summary>
    public sealed class AudioManager : MonoBehaviour
    {
        static AudioManager s_i;
        const int Voices = 28;
        AudioClip[][] _clips;
        readonly float[] _last = new float[Enum.GetValues(typeof(Sfx)).Length];
        readonly List<AudioSource> _pool = new List<AudioSource>();
        AudioSource _ambience; readonly AudioSource[] _ui = new AudioSource[4];
        int _next, _nextUi;
        static readonly Dictionary<Sfx, float> s_gap = new Dictionary<Sfx, float> { { Sfx.Patter, 0.05f }, { Sfx.Spray, 0.03f }, { Sfx.Step, 0.04f }, { Sfx.StepWet, 0.04f }, { Sfx.HitMarker, 0.07f }, { Sfx.MarkStream, 0.055f }, { Sfx.MarkSplash, 0.08f }, { Sfx.Refill, 0.06f }, { Sfx.StreamHit, 0.045f }, { Sfx.Cloth, 0.08f }, { Sfx.Drop, 0.12f }, { Sfx.GunRapid, 0.035f }, { Sfx.GunRifle, 0.05f }, { Sfx.Cheer, 0.4f } };

        void Awake()
        {
            s_i = this;
            var names = Enum.GetNames(typeof(Sfx));
            _clips = new AudioClip[names.Length][];
            for (int i = 0; i < names.Length; i++)
            {
                var l = new List<AudioClip>();
                for (int k = 0; k < 6; k++) { var c = Resources.Load<AudioClip>("Audio/Sfx/" + names[i] + "_" + k); if (c == null) break; l.Add(c); }
                if (l.Count == 0) Debug.LogWarning("[SplashClash] No clip for sound " + names[i]);
                _clips[i] = l.ToArray();
            }
            for (int i = 0; i < Voices; i++)
            {
                var go = new GameObject("Voice " + i); go.transform.SetParent(transform, false);
                var a = go.AddComponent<AudioSource>();
                a.playOnAwake = false; a.spatialBlend = 0.9f; a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = 4f; a.maxDistance = 38f; a.dopplerLevel = 0f; a.spread = 40f;
                _pool.Add(a);
            }
            for (int i = 0; i < _ui.Length; i++) { _ui[i] = gameObject.AddComponent<AudioSource>(); _ui[i].spatialBlend = 0f; _ui[i].playOnAwake = false; _ui[i].ignoreListenerPause = true; }
            _ambience = gameObject.AddComponent<AudioSource>(); _ambience.spatialBlend = 0f; _ambience.loop = true;
            Refresh(default);
            FrogBoxAudio.VolumeChanged += Refresh;
        }

        void Refresh(FrogBoxAudioChannel _) { if (_ambience) _ambience.volume = 0.35f * FrogBoxAudio.GetSourceScale(FrogBoxAudioChannel.Ambience); }
        /// <summary>Every arena has its own background bed: Ambience_0, Ambience_1, Ambience_2.</summary>
        public static void Ambience(int arena)
        {
            if (s_i == null) return;
            var clip = Resources.Load<AudioClip>("Audio/Sfx/Ambience_" + arena);
            if (clip == null) clip = Resources.Load<AudioClip>("Audio/Sfx/Ambience_0");
            if (clip == null || clip == s_i._ambience.clip) return;
            s_i._ambience.clip = clip; s_i._ambience.Play();
        }

        void OnDestroy() { FrogBoxAudio.VolumeChanged -= Refresh; if (s_i == this) s_i = null; }

        static AudioClip Pick(Sfx s) { var l = s_i._clips[(int)s]; return l.Length == 0 ? null : l[UnityEngine.Random.Range(0, l.Length)]; }

        static bool Allowed(Sfx s)
        {
            if (s_i == null || World.Headless) return false;
            float gap;
            if (!s_gap.TryGetValue(s, out gap)) gap = 0.02f;
            if (Time.unscaledTime - s_i._last[(int)s] < gap) return false;
            s_i._last[(int)s] = Time.unscaledTime;
            return true;
        }

        public static void Play(Sfx s, Vector3 at, float volume = 1f, float pitch = 1f)
        {
            if (volume <= 0.01f || !Allowed(s)) return;
            var clip = Pick(s);
            if (clip == null) return;
            AudioSource src = null;
            for (int i = 0; i < Voices; i++) { var a = s_i._pool[(s_i._next + i) % Voices]; if (!a.isPlaying) { src = a; s_i._next = (s_i._next + i + 1) % Voices; break; } }
            if (src == null) { if (volume < 0.6f) return; src = s_i._pool[s_i._next]; s_i._next = (s_i._next + 1) % Voices; }
            src.transform.position = at;
            src.clip = clip; src.pitch = pitch * UnityEngine.Random.Range(0.94f, 1.06f);
            src.volume = volume * FrogBoxAudio.GetSourceScale(FrogBoxAudioChannel.Sfx);
            src.Play();
        }

        public static void PlayUi(Sfx s, float volume = 1f, float pitch = 1f)
        {
            if (!Allowed(s)) return;
            var clip = Pick(s);
            if (clip == null) return;
            // Several sources, so a pitched tick never bends a sound that is still ringing.
            var ui = s_i._ui[s_i._nextUi = (s_i._nextUi + 1) % s_i._ui.Length]; ui.pitch = pitch;
            ui.PlayOneShot(clip, volume * FrogBoxAudio.GetSourceScale(FrogBoxAudioChannel.Ui));
        }
    }
}
