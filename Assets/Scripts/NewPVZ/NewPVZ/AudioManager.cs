using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace NewPVZ
{
    public class AudioManager
    {
        private const int drumEnemyThreshold = 10;
        private const float drumHoldDuration = 7.5f;
        private const double drumSyncInterval = 5.0;
        private const float drumSyncTolerance = 0.02f;
        private const int maxCurrentCount = 5;

        private readonly Dictionary<SoundType, SoundDataAsset> sounds = new Dictionary<SoundType, SoundDataAsset>();
        private readonly Dictionary<MusicType, MusicDataAsset> musics = new Dictionary<MusicType, MusicDataAsset>();
        private readonly AudioSource music;
        private readonly AudioSource music_drum;
        private MusicDataAsset pendingLoop;
        private Board musicBoard;
        private bool musicPaused;
        private float drumHoldTime;
        private float drumMix;
        private float musicGain = 1f;
        private int fadeVersion;
        private double nextDrumSyncTime;
        private int lastMusicSample;
        private int lastDrumSample;
        private readonly Dictionary<SoundType, int> currentPlays = new Dictionary<SoundType, int>();
        private readonly Dictionary<SoundType, float> playTime = new Dictionary<SoundType, float>();

        internal AudioSource musicSource => music;
        public float MusicVolume => GameAPP.config != null ? GameAPP.config.musicVolume : 1f;
        public float SoundVolume => GameAPP.config != null ? GameAPP.config.soundVolume : 1f;

        public AudioManager()
        {
            LoadSounds();
            LoadMusics();
            var go = new GameObject("MusicPlayer");
            music = go.AddComponent<AudioSource>();
            music_drum = go.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music_drum.playOnAwake = false;
        }

        private void LoadSounds()
        {
            var assets = Resources.LoadAll<SoundDataAsset>("second/data/sounddata");
            if (assets == null) return;
            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] != null)
                    sounds[assets[i].soundType] = assets[i];
            }
        }

        private void LoadMusics()
        {
            var assets = Resources.LoadAll<MusicDataAsset>("second/data/musicdata");
            if (assets == null) return;
            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] != null)
                    musics[assets[i].musicType] = assets[i];
            }
        }

        private void ApplyMusicVolume()
        {
            float baseVol = MusicVolume * musicGain;
            if (music != null) music.volume = baseVol * (1f - drumMix);
            if (music_drum != null) music_drum.volume = baseVol * drumMix;
        }

        private static float GetPitch(SoundDataAsset sound)
        {
            if (sound == null || !sound.randomPitch) return 1f;
            float min = Mathf.Min(sound.minPitch, sound.maxPitch);
            float max = Mathf.Max(sound.minPitch, sound.maxPitch);
            return UnityEngine.Random.Range(min, max);
        }

        internal void PauseMusic()
        {
            musicPaused = true;
            if (music != null) music.Pause();
            if (music_drum != null) music_drum.Pause();
        }

        internal void ResumeMusic()
        {
            musicPaused = false;
            if (music != null && music.clip != null) music.UnPause();
            if (music_drum != null && music_drum.clip != null) music_drum.UnPause();
        }

        internal void StopMusic()
        {
            musicPaused = false;
            pendingLoop = null;
            musicBoard = null;
            fadeVersion++;
            if (music != null) { music.Stop(); music.clip = null; }
            if (music_drum != null) { music_drum.Stop(); music_drum.clip = null; }
        }

        public void PlayMusic(MusicType musicType, Board board = null)
        {
            if (!musics.TryGetValue(musicType, out var data) || data == null || data.musicClip == null)
            {
                Debug.LogWarning($"[NewPVZ] Missing music asset for {musicType}");
                return;
            }

            if (music != null) music.Stop();
            if (music_drum != null) { music_drum.Stop(); music_drum.clip = null; }
            pendingLoop = null;
            musicBoard = board != null ? board : Board.Instance;
            fadeVersion++;
            musicPaused = false;
            drumHoldTime = 0f;
            drumMix = 0f;
            musicGain = 1f;
            nextDrumSyncTime = 0.0;
            lastMusicSample = 0;
            lastDrumSample = 0;
            ApplyMusicVolume();

            if (data.preMusic != null && music != null)
            {
                pendingLoop = data;
                music.clip = data.preMusic;
                music.loop = false;
                music.Play();
                return;
            }

            PlayLoop(data);
        }

        private void PlayLoop(MusicDataAsset musicData)
        {
            if (musicData == null || music == null || musicData.musicClip == null) return;
            PrepareLoop(music, musicData.musicClip, musicData.startTime);

            if (musicData.musicClip_drum != null && music_drum != null)
            {
                PrepareLoop(music_drum, musicData.musicClip_drum, musicData.startTime);
                double dsp = AudioSettings.dspTime + 0.05;
                music.PlayScheduled(dsp);
                music_drum.PlayScheduled(dsp);
                nextDrumSyncTime = dsp + drumSyncInterval;
                lastMusicSample = music.timeSamples;
                lastDrumSample = music_drum.timeSamples;
            }
            else
            {
                music.Play();
            }
        }

        private static void PrepareLoop(AudioSource source, AudioClip clip, float startTime)
        {
            if (source == null || clip == null) return;
            source.clip = clip;
            source.loop = true;
            if (clip.loadState == AudioDataLoadState.Unloaded)
                clip.LoadAudioData();
            if (startTime > 0f && clip.frequency > 0 && clip.samples > 0)
            {
                int sample = Mathf.Clamp(Mathf.RoundToInt(startTime * clip.frequency), 0, clip.samples - 1);
                source.timeSamples = sample;
            }
            else
            {
                source.timeSamples = 0;
            }
        }

        public async UniTask SmoothMuteMusic(float during, CancellationToken cancellationToken = default)
        {
            int version = ++fadeVersion;
            float startVol = musicGain;
            float elapsed = 0f;
            while (elapsed < during)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await UniTask.NextFrame(cancellationToken);
                if (version != fadeVersion) return;
                elapsed += Time.deltaTime;
                musicGain = during > 0f ? Mathf.Lerp(startVol, 0f, Mathf.Clamp01(elapsed / during)) : 0f;
                ApplyMusicVolume();
            }
            if (version == fadeVersion)
            {
                musicGain = 0f;
                ApplyMusicVolume();
            }
        }

        internal void UpdateMusic()
        {
            if (musicPaused) return;
            if (pendingLoop != null && music != null && !music.isPlaying && music.clip != null &&
                music.clip.loadState != AudioDataLoadState.Loading)
            {
                var next = pendingLoop;
                pendingLoop = null;
                PlayLoop(next);
            }

            if (music_drum != null && music_drum.clip != null &&
                musicBoard != null && musicBoard.theBoardStatus == BoardStatus.InGame)
            {
                UpdateDrum();
            }

            SynchronizeDrum();
            ApplyMusicVolume();
        }

        private void UpdateDrum()
        {
            int threats = 0;
            if (musicBoard != null && musicBoard.zombies != null)
            {
                var list = musicBoard.zombies;
                for (int i = 0; i < list.Count; i++)
                {
                    var z = list[i];
                    if (z != null && z.IsThreat && z.team == Team.AI)
                    {
                        threats++;
                        if (threats >= drumEnemyThreshold) break;
                    }
                }
            }

            if (threats >= drumEnemyThreshold)
                drumHoldTime = drumHoldDuration;
            else
                drumHoldTime = Mathf.Max(0f, drumHoldTime - Time.deltaTime);

            float target = drumHoldTime > 0f ? 1f : 0f;
            float step = Time.unscaledDeltaTime * (target < drumMix ? 0.5f : 1f);
            if (Mathf.Abs(target - drumMix) > step)
                drumMix += Mathf.Sign(target - drumMix) * step;
            else
                drumMix = target;
        }

        private void SynchronizeDrum()
        {
            if (music == null || music_drum == null || music.clip == null || music_drum.clip == null)
                return;
            if (!music.isPlaying || !music_drum.isPlaying) return;

            double now = AudioSettings.dspTime;
            if (now < nextDrumSyncTime) return;
            nextDrumSyncTime = now + drumSyncInterval;

            int freq = music.clip.frequency;
            if (freq <= 0 || music.clip.samples <= 0) return;

            int musicSample = music.timeSamples;
            int drumSample = music_drum.timeSamples;
            float diffSec = Mathf.Abs(musicSample - drumSample) / (float)freq;
            if (diffSec > drumSyncTolerance && musicSample != lastMusicSample)
            {
                music_drum.timeSamples = Mathf.Clamp(musicSample, 0, music_drum.clip.samples - 1);
            }
            lastMusicSample = musicSample;
            lastDrumSample = drumSample;
        }

        public void PlaySound(SoundType soundType, float volume = 0.5f)
        {
            PlaySoundAsync(soundType, volume).Forget();
        }

        private async UniTaskVoid PlaySoundAsync(SoundType soundType, float volume)
        {
            if (!TryGetSound(soundType, out var data)) return;

            float now = Time.unscaledTime;
            if (playTime.TryGetValue(soundType, out float lastT) && Mathf.Approximately(now, lastT))
                return;

            currentPlays.TryGetValue(soundType, out int count);
            if (count > maxCurrentCount) return;

            var clip = data.clips.GetRandom();
            if (clip == null) return;

            currentPlays[soundType] = count + 1;
            playTime[soundType] = now;
            try
            {
                float pitch = GetPitch(data);
                await Play(clip, volume * SoundVolume, pitch, data.startTime);
            }
            finally
            {
                if (currentPlays.TryGetValue(soundType, out int c) && c > 0)
                    currentPlays[soundType] = c - 1;
            }
        }

        private bool TryGetSound(SoundType soundType, out SoundDataAsset soundData)
        {
            if (!sounds.TryGetValue(soundType, out soundData) || soundData == null)
                return false;
            if (soundData.clips == null || soundData.clips.Count == 0)
                return false;
            return true;
        }

        private async UniTask Play(AudioClip clip, float volume, float pitch, float startTime)
        {
            if (clip == null) return;
            var go = new GameObject("SoundPlayer");
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            PlaySource(source, clip, volume, pitch, startTime);

            float remaining = (clip.length - Mathf.Max(0f, startTime)) / Mathf.Max(0.1f, Mathf.Abs(pitch));
            await UniTask.Delay(TimeSpan.FromSeconds(Mathf.Max(0.05f, remaining)), ignoreTimeScale: true);
            if (go != null) UnityEngine.Object.Destroy(go);
        }

        private void PlaySource(AudioSource source, AudioClip clip, float volume, float pitch, float startTime)
        {
            source.clip = clip;
            source.volume = Mathf.Clamp01(volume);
            source.pitch = pitch;
            if (startTime > 0f && startTime < clip.length)
                source.time = startTime;
            source.Play();
        }
    }
}
