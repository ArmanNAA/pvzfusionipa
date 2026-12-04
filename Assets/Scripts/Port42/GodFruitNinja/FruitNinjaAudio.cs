using System;
using UnityEngine;

namespace GodFruitNinja
{
    public sealed class FruitNinjaAudio : MonoBehaviour
    {
        public const int VoiceLimit = 18;
        public const int ManualReserve = 6;
        public const float FleshVolume = 0.72f;

        private readonly AudioSource[] voices = new AudioSource[VoiceLimit];
        private readonly float[] started = new float[VoiceLimit];
        private readonly float[] ends = new float[VoiceLimit];
        private readonly bool[] foreground = new bool[VoiceLimit];
        private readonly bool[] manualVoices = new bool[VoiceLimit];
        private readonly float[] requestedVolumes = new float[VoiceLimit];

        private AudioClip flesh;
        private AudioClip flesh2;
        private int frame = -1;
        private int frameNotes;
        private int bodySerial;
        private bool paused;

        public int PlayedVoices { get; private set; }
        public int StolenVoices { get; private set; }

        public void Initialize()
        {
            flesh = Clip(SoundType.MelonImpact);
            flesh2 = Clip(SoundType.MelonImpact2) ?? flesh;

            for (int i = 0; i < VoiceLimit; i++)
            {
                if (voices[i] != null) continue;
                var go = new GameObject("切瓜音源" + i);
                go.transform.SetParent(transform, false);
                var src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                src.loop = false;
                voices[i] = src;
            }
        }

        private static AudioClip Clip(SoundType type)
        {
            return GameAPP.GetSoundClip(type) ?? Resources.Load<AudioClip>(
                type == SoundType.MelonImpact2 ? "sound/melonimpact2" : "sound/melonimpact");
        }

        public void SetPaused(bool value)
        {
            if (paused == value) return;
            paused = value;
            if (!paused) return;

            for (int i = 0; i < VoiceLimit; i++)
            {
                if (voices[i] != null) voices[i].Stop();
                ends[i] = 0f;
                requestedVolumes[i] = 0f;
            }
        }

        public void Slice(FruitSliceFeedback feedback, int manualCount)
        {
            if (paused) return;

            int currentFrame = Time.frameCount;
            if (currentFrame != frame)
            {
                frame = currentFrame;
                frameNotes = 0;
            }

            bool manual = feedback.Source == SliceSource.Manual;
            float delay = manual ? 0f : Mathf.Min(0.032f, frameNotes * 0.008f);
            frameNotes++;

            float pitchOffset = manual
                ? Mathf.Clamp(manualCount - 1, 0, 8) * 0.018f
                : Mathf.Clamp((feedback.Scale - 1f) * 0.14f, -0.15f, 0.2f);
            float pitch = Mathf.Clamp(1.04f + pitchOffset, 0.75f, 1.25f);
            float volume = Mathf.Clamp01(feedback.Strength * FleshVolume);
            bool prominent = manual || feedback.Source == SliceSource.GoldRain || feedback.Source == SliceSource.Tactical;

            AudioClip clip = (bodySerial++ & 1) == 0 ? flesh : (flesh2 ?? flesh);
            Play(clip, volume, pitch, manual, delay, prominent);
            Rebalance();
        }

        private void Play(AudioClip clip, float volume, float pitch, bool manual, float delay, bool prominent)
        {
            if (clip == null || paused) return;

            float now = Time.unscaledTime;
            int minSlot = manual ? 0 : ManualReserve;
            int chosen = -1;

            for (int i = minSlot; i < VoiceLimit; i++)
            {
                AudioSource src = voices[i];
                if (src == null) continue;
                if (!src.isPlaying && now >= ends[i])
                {
                    chosen = i;
                    break;
                }
            }

            if (chosen < 0)
            {
                int searchStart = manual ? 0 : ManualReserve;
                float bestScore = float.MaxValue;
                for (int i = searchStart; i < VoiceLimit; i++)
                {
                    if (manualVoices[i] && !manual) continue;
                    float score = started[i] + (foreground[i] ? 0.25f : 0f);
                    if (score < bestScore)
                    {
                        bestScore = score;
                        chosen = i;
                    }
                }
                if (chosen < 0) chosen = searchStart;
                StolenVoices++;
            }

            AudioSource voice = voices[chosen];
            if (voice == null) return;
            if (voice.isPlaying) voice.Stop();

            voice.clip = clip;
            voice.pitch = pitch;
            voice.priority = manual ? 64 : (prominent ? 96 : 128);
            voice.volume = volume * GameAPP.gameSoundVolume;

            started[chosen] = now + delay;
            ends[chosen] = now + delay + Mathf.Max(0.05f, clip.length / Mathf.Max(0.25f, pitch));
            foreground[chosen] = prominent;
            manualVoices[chosen] = manual;
            requestedVolumes[chosen] = volume;
            PlayedVoices++;

            if (delay <= 0.01f)
                voice.Play();
            else
                voice.PlayScheduled(AudioSettings.dspTime + delay);
        }

        private void Update()
        {
            Rebalance();
        }

        private void Rebalance()
        {
            float now = Time.unscaledTime;
            int activeBg = 0;
            for (int i = 0; i < VoiceLimit; i++)
            {
                AudioSource src = voices[i];
                if (src == null) continue;
                if (!src.isPlaying && now >= ends[i])
                {
                    requestedVolumes[i] = 0f;
                    continue;
                }
                if (!foreground[i]) activeBg++;
            }

            float duck = activeBg <= 2 ? 1f : Mathf.Max(0.22f, 0.94f - (activeBg - 2) * 0.08f);
            float master = GameAPP.gameSoundVolume;
            for (int i = 0; i < VoiceLimit; i++)
            {
                AudioSource src = voices[i];
                if (src == null || requestedVolumes[i] <= 0f) continue;
                float factor = foreground[i] ? 1f : duck;
                src.volume = requestedVolumes[i] * factor * master;
            }
        }
    }
}
