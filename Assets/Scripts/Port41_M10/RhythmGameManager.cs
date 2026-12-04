using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;

namespace RhythmGame
{
    public class RhythmGameManager : MonoBehaviour
    {
        public static RhythmGameManager Instance;
        public AudioSource bgmSource;
        public float songStartTime;
        public float currentBGMTime;
        public List<NoteTrack> tracks = new List<NoteTrack>();
        public GameObject notePrefab;
        public RhythmLevelData currentLevel = new RhythmLevelData();
        public NoteJudgeSystem judgeSystem;
        public ComboManager comboManager = new ComboManager();
        public TextMeshPro comboText;
        public TextMeshPro comboText2;
        public Board board;
        public bool isPlaying;
        public bool isPaused;
        public bool allSet;
        public bool[] holdKeyPressed = new bool[LaneCount];

        private const int LaneCount = 4;
        private const int KeyboardPointer = -100;
        private const float HoldStartWindow = 0.20f;
        private const float StartDelay = 1f;

        private sealed class PlaybackNote
        {
            public NoteData Source;
            public float Hit;
            public float End;
            public float JudgeAt = float.PositiveInfinity;
            public float NextBeat;
            public bool Holding;
            public bool Scored;
            public FallingNote View;
            public SpriteRenderer Tail;

            public bool IsHold => Source.type == NoteType.Hold;
        }

        private readonly List<PlaybackNote> chart = new List<PlaybackNote>();
        private readonly List<PlaybackNote> active = new List<PlaybackNote>();
        private readonly int?[] owners = new int?[LaneCount];
        private readonly bool[] nativeContacts = new bool[LaneCount];
        private readonly KeyCode[] pressedKeys = new KeyCode[LaneCount];
        private readonly PlaybackNote[] held = new PlaybackNote[LaneCount];
        private readonly Stack<FallingNote> visuals = new Stack<FallingNote>();
        private int nextNote;
        private bool useDspClock;
        private bool audioStarted;
        private bool suspended;
        private bool focusLost;
        private bool appPaused;
        private double startClock;
        private double pausedAt;
        private float beatDuration;
        private float targetScale = 0.8f;
        private float targetScale2 = 0.7f;
        private Particle particle;
        private AudioSource mutedMusic;
        private AudioSource mutedDrums;
        private bool originalMute;
        private bool originalDrumMute;
        private CancellationTokenSource audioLoad;
        private AudioClip importedClip;
        private static Sprite fallbackNoteSprite;

        private double Clock => useDspClock ? AudioSettings.dspTime : Time.realtimeSinceStartupAsDouble;
        private bool CanAdvance => isActiveAndEnabled && isPlaying && !isPaused && !focusLost && !appPaused
            && M16WorldPointer.CanPlay && !TouchSkillRouter.ModalOpen && (board == null || Board.Instance == board);
        public bool TouchReady => CanAdvance && audioLoad == null;
        public float FallTime => currentLevel != null && IsFinite(currentLevel.fallTime) && currentLevel.fallTime > 0f
            ? currentLevel.fallTime : 1f;
        public float CurrentTime => currentBGMTime;
        public bool IsPaused => isPaused;

        private void Awake() => Instance = this;
        private void OnEnable() => UIModalInput.WorldInputBlocked += Suspend;
        private void Start() => AlignWithCamera();

        private void AlignWithCamera()
        {
            if (board != null) BoardViewportController.RefreshModeFraming(board);
            var cam = Camera.main;
            if (cam == null || tracks.Count == 0) return;
            if (!cam.TryGetComponent<BoardViewportController>(out var viewport) || !viewport.IsTrackingLayout)
            {
                cam.orthographicSize = 7f;
                var position = cam.transform.position;
                cam.transform.position = new Vector3(6f, -1f, position.z);
            }
            transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);
        }

        public void StartRhythmGame(RhythmLevelData levelData)
        {
            StopRhythmGame();
            if (levelData == null)
            {
                Debug.LogError("Rhythm game requires a chart.");
                return;
            }

            Instance = this;
            if (board == null) board = GetComponentInParent<Board>();
            currentLevel = levelData;
            chart.Clear();
            float offset = IsFinite(levelData.audioOffset) ? levelData.audioOffset : 0f;
            float bpm = IsFinite(levelData.bpm) && levelData.bpm > 0f ? levelData.bpm : 160f;
            beatDuration = 60f / bpm;
            if (levelData.notes != null)
            {
                foreach (var source in levelData.notes)
                {
                    if (source == null || source.track < 0 || source.track >= LaneCount) continue;
                    float hit = source.time + offset;
                    float end = source.type == NoteType.Hold ? source.endTime + offset : hit;
                    if (!IsFinite(hit) || !IsFinite(end) || (source.type == NoteType.Hold && end <= hit)) continue;
                    chart.Add(new PlaybackNote { Source = source, Hit = hit, End = end });
                }
                chart.Sort((a, b) => a.Hit.CompareTo(b.Hit));
            }

            comboManager = new ComboManager();
            judgeSystem ??= new NoteJudgeSystem();
            holdKeyPressed = new bool[LaneCount];
            nextNote = 0;
            allSet = false;
            isPlaying = true;
            isPaused = false;
            audioStarted = false;
            currentBGMTime = 0f;
            targetScale = 0.8f;
            targetScale2 = 0.7f;
            useDspClock = AudioSettings.dspTime > 0d;
            pausedAt = Clock;
            startClock = pausedAt + StartDelay;
            suspended = true;

            if (bgmSource == null) bgmSource = gameObject.AddComponent<AudioSource>();
            bgmSource.playOnAwake = false;
            bgmSource.loop = false;
            bgmSource.spatialBlend = 0f;
            bgmSource.clip = ResolveMusicClip(levelData);
            mutedMusic = GameAPP.music != bgmSource ? GameAPP.music : null;
            mutedDrums = GameAPP.musicDrum != bgmSource ? GameAPP.musicDrum : null;
            if (mutedMusic != null)
            {
                originalMute = mutedMusic.mute;
                mutedMusic.mute = true;
            }
            if (mutedDrums != null)
            {
                originalDrumMute = mutedDrums.mute;
                mutedDrums.mute = true;
            }

            string file = FindMusicFile(levelData.musicName);
            if (file != null) LoadStageMusic(file).Forget();
            AlignWithCamera();
            for (int lane = 0; lane < tracks.Count; lane++)
            {
                var track = tracks[lane];
                if (track == null) continue;
                track.trackIndex = lane;
                track.RefreshLine();
            }
            UpdateComboText();
        }

        private async UniTask LoadStageMusic(string path)
        {
            using var load = CancellationTokenSource.CreateLinkedTokenSource(this.GetCancellationTokenOnDestroy());
            audioLoad = load;
            try
            {
                var clip = await LoadMusicFile(path, load.Token);
                if (clip == null) return;
                if (!isPlaying || audioLoad != load)
                {
                    Destroy(clip);
                    return;
                }
                importedClip = clip;
                bgmSource.clip = clip;
            }
            catch (OperationCanceledException) { }
            finally
            {
                if (audioLoad == load) audioLoad = null;
            }
        }

        internal static AudioClip ResolveMusicClip(RhythmLevelData level)
        {
            if (level == null) return null;
            var clip = GameAPP.GetMusicClip(level.musicType);
            if (clip == null && !string.IsNullOrWhiteSpace(level.musicName))
                clip = Resources.Load<AudioClip>(level.musicName);
            return clip;
        }

        internal static bool IsMusicFile(string path) =>
            !string.IsNullOrWhiteSpace(path) && MusicFileType(path) != AudioType.UNKNOWN;

        internal static string FindMusicFile(string name)
        {
            if (!IsMusicFile(name) || Path.GetFileName(name) != name) return null;
            string root = SaveInfo.GetDataPath();
            string path = Path.Combine(root, name);
            if (File.Exists(path)) return path;
            path = Path.Combine(root, "RhythmCharts", name);
            return File.Exists(path) ? path : null;
        }

        private static AudioType MusicFileType(string path)
        {
            return Path.GetExtension(path)?.ToLowerInvariant() switch
            {
                ".ogg" => AudioType.OGGVORBIS,
                ".wav" => AudioType.WAV,
                ".mp3" => AudioType.MPEG,
                _ => AudioType.UNKNOWN,
            };
        }

        internal static async UniTask<AudioClip> LoadMusicFile(string path, CancellationToken token)
        {
            var type = MusicFileType(path);
            if (type == AudioType.UNKNOWN || !File.Exists(path)) return null;
            using var request = UnityWebRequestMultimedia.GetAudioClip(new Uri(Path.GetFullPath(path)).AbsoluteUri, type);
            try
            {
                await request.SendWebRequest().WithCancellation(token);
                return DownloadHandlerAudioClip.GetContent(request);
            }
            catch (UnityWebRequestException ex)
            {
                Debug.LogWarning(ex.Message);
                return null;
            }
        }

        private void Update()
        {
            if (!isPlaying) return;
            if (!TouchReady)
            {
                Suspend();
                return;
            }
            if (!UpdateMusicTime()) return;

            SpawnNotes();
            HandleInput();
            UpdateNotes();
            ComboUpdate();

            if (allSet && active.Count == 0 && chart.Count > 0)
                StopRhythmGame(true);
        }

        private bool UpdateMusicTime()
        {
            double now = Clock;
            if (suspended)
            {
                startClock += Math.Max(0d, now - pausedAt);
                songStartTime = (float)startClock;
                suspended = false;
                if (audioStarted && bgmSource != null) bgmSource.UnPause();
            }
            if (!audioStarted)
            {
                if (now < startClock) return false;
                startClock = now;
                songStartTime = (float)now;
                if (bgmSource != null && bgmSource.clip != null) bgmSource.Play();
                audioStarted = true;
            }
            if (bgmSource != null && mutedMusic != null) bgmSource.volume = mutedMusic.volume;
            currentBGMTime = (float)(now - startClock);
            return true;
        }

        private void SpawnNotes()
        {
            while (nextNote < chart.Count && chart[nextNote].Hit - FallTime <= currentBGMTime)
            {
                var note = chart[nextNote++];
                note.View = GetVisual(note);
                PositionVisual(note);
                active.Add(note);
            }
            allSet = nextNote == chart.Count;
        }

        private void HandleInput()
        {
            for (int lane = 0; lane < LaneCount; lane++)
            {
                if (nativeContacts[lane] && owners[lane] is int owner)
                {
                    if (!M16WorldPointer.TryRead(owner, out _, out var phase) || phase == TouchPhase.Canceled)
                        ReleaseLane(lane, owner, true);
                    else if (phase == TouchPhase.Ended)
                        ReleaseLane(lane, owner, false);
                }

                var pressed = pressedKeys[lane];
                if (pressed != KeyCode.None && (!GameAPP.GetKey(pressed) || Input.GetKeyUp(pressed)))
                    EndLane(lane, KeyboardPointer - lane);
            }

            for (int index = 0; index < M16WorldPointer.TouchCount; index++)
            {
                var touch = M16WorldPointer.GetTouch(index);
                if (touch.phase == TouchPhase.Began) TryBeginAt(touch.fingerId, touch.position);
            }
            if (M16WorldPointer.TryGetMouseDown(out var position))
                TryBeginAt(M16WorldPointer.MouseId, position);

            var settings = GameAPP.config?.rhythmSettings;
            for (int lane = 0; lane < LaneCount; lane++)
            {
                var track = GetTrack(lane);
                var fallbackKey = track != null ? track.keyCode : KeyCode.None;
                var key = settings?.GetLaneKey(lane, fallbackKey) ?? fallbackKey;
                if (key != KeyCode.None && GameAPP.GetKeyDown(key) && BeginLane(lane, KeyboardPointer - lane))
                    pressedKeys[lane] = key;
            }
        }

        private void TryBeginAt(int pointerId, Vector2 screen)
        {
            if (!M16WorldPointer.CanBeginOnLawn(pointerId, screen)
                || !M16WorldPointer.TryToWorld(Camera.main, screen, transform.position.z, out var world)) return;

            for (int lane = 0; lane < LaneCount; lane++)
            {
                var track = GetTrack(lane);
                if (track == null || !track.gameObject.activeInHierarchy) continue;
                var collider = track.GetComponent<Collider2D>();
                if (pointerId == M16WorldPointer.MouseId && collider != null)
                {
                    if (!collider.OverlapPoint(world)) continue;
                }
                else
                {
                    var center = track.transform.position;
                    float width = collider != null ? collider.bounds.extents.x : 0f;
                    float height = collider != null ? collider.bounds.extents.y : 0f;
                    if (Mathf.Abs(world.x - center.x) > Mathf.Max(1.1f, width)
                        || Mathf.Abs(world.y - center.y) > Mathf.Max(0.65f, height)) continue;
                }
                if (BeginLane(lane, pointerId)) nativeContacts[lane] = true;
                return;
            }
        }

        public bool BeginLane(int lane, int pointerId)
        {
            if (lane < 0 || lane >= LaneCount || !TouchReady || owners[lane].HasValue
                || Array.IndexOf(owners, (int?)pointerId) >= 0 || !UpdateMusicTime()) return false;
            SpawnNotes();
            owners[lane] = pointerId;
            holdKeyPressed[lane] = true;
            SetTrackSprite(lane, true);

            float judgeAt = PressJudgeTime;
            PlaybackNote tap = null;
            foreach (var note in active)
            {
                if (note.Source.track != lane || note.Scored || note.Holding || !float.IsPositiveInfinity(note.JudgeAt))
                    continue;
                if (note.IsHold)
                {
                    if (Mathf.Abs(currentBGMTime - note.Hit) > HoldStartWindow) continue;
                    StartHold(note);
                    return true;
                }
                if (tap == null && Mathf.Abs(judgeAt - note.Hit) <= NoteJudgeSystem.HitWindow)
                    tap = note;
            }
            if (tap != null) PressNote(tap, judgeAt);
            return true;
        }

        private float PressJudgeTime => currentBGMTime + (GameAPP.config?.rhythmSettings?.ClickDelaySeconds ?? 0f);

        private void PressNote(PlaybackNote note, float judgeAt)
        {
            note.JudgeAt = judgeAt;
            if (note.JudgeAt <= currentBGMTime) JudgePress(note);
        }

        private void StartHold(PlaybackNote note)
        {
            note.Holding = true;
            note.NextBeat = note.Hit + beatDuration;
            held[note.Source.track] = note;
            var track = GetTrack(note.Source.track);
            if (track != null) track.currentHoldNote = note.View;
            PressNote(note, PressJudgeTime);
        }

        public void EndLane(int lane, int pointerId)
        {
            if (lane < 0 || lane >= LaneCount || owners[lane] != pointerId) return;
            bool canceled = nativeContacts[lane] && M16WorldPointer.TryRead(pointerId, out _, out var phase)
                && phase == TouchPhase.Canceled;
            ReleaseLane(lane, pointerId, canceled);
        }

        private void ReleaseLane(int lane, int pointerId, bool canceled)
        {
            if (owners[lane] != pointerId) return;
            owners[lane] = null;
            nativeContacts[lane] = false;
            pressedKeys[lane] = KeyCode.None;
            holdKeyPressed[lane] = false;
            SetTrackSprite(lane, false);
            var note = held[lane];
            if (note == null) return;
            if (!TouchReady) return;
            UpdateMusicTime();
            if (canceled || judgeSystem.JudgeHoldReleasedEarly(currentBGMTime, note.End))
            {
                OnHoldNoteFailed(note.View);
                Recycle(note);
            }
            else
            {
                ScoreHoldBeats(note, currentBGMTime);
                CompleteHold(note);
            }
        }

        private void UpdateNotes()
        {
            // Iteration order is chart order, even when several notes are due in one frame.
            for (int index = 0; index < active.Count;)
            {
                var note = active[index];
                if (GameAPP.developerMode && currentBGMTime >= note.Hit && !note.Scored
                    && float.IsPositiveInfinity(note.JudgeAt))
                {
                    if (note.IsHold)
                    {
                        note.Holding = true;
                        note.NextBeat = note.Hit + beatDuration;
                    }
                    note.JudgeAt = note.Hit;
                }

                if (!note.Scored && currentBGMTime >= note.JudgeAt)
                {
                    JudgePress(note);
                    if (!note.IsHold) continue;
                }

                if (note.Holding)
                {
                    int lane = note.Source.track;
                    if (!GameAPP.developerMode && (held[lane] != note || !IsHoldKeyPressed(lane)))
                    {
                        OnHoldNoteFailed(note.View);
                        Recycle(note);
                        continue;
                    }
                    ScoreHoldBeats(note, currentBGMTime);
                    if (currentBGMTime >= note.End)
                    {
                        CompleteHold(note);
                        continue;
                    }
                }
                else if (float.IsPositiveInfinity(note.JudgeAt)
                    && currentBGMTime > note.Hit + (note.IsHold ? HoldStartWindow : NoteJudgeSystem.HitWindow))
                {
                    OnNoteMissed(note.View);
                    Recycle(note);
                    continue;
                }

                PositionVisual(note);
                index++;
            }
        }

        private void JudgePress(PlaybackNote note)
        {
            note.Scored = true;
            ApplyTapResult(note.View, judgeSystem.Judge(note.JudgeAt, note.Hit));
            if (!note.IsHold) Recycle(note);
        }

        private void ScoreHoldBeats(PlaybackNote note, float now)
        {
            if (!note.Scored || now >= note.End || now < note.NextBeat) return;
            OnHoldBeatJudge(note.View, note.NextBeat);
            note.NextBeat += beatDuration;
        }

        private void CompleteHold(PlaybackNote note)
        {
            if (!note.Scored) JudgePress(note);
            OnHoldNoteComplete(note.View, note.End);
            Recycle(note);
        }

        public void OnNoteClicked(FallingNote note, float clickTime)
        {
            var playback = active.Find(item => item.View == note);
            if (playback != null && !playback.Scored)
            {
                playback.JudgeAt = clickTime;
                JudgePress(playback);
            }
        }

        public void OnNoteMissed(FallingNote note) => RegisterResult(JudgeResult.Miss);
        public bool IsHoldKeyPressed(int lane) =>
            holdKeyPressed != null && lane >= 0 && lane < holdKeyPressed.Length && holdKeyPressed[lane];

        public void OnHoldNoteStart(FallingNote note, float startTime)
        {
            var playback = active.Find(item => item.View == note);
            if (playback != null && playback.IsHold && !playback.Holding) StartHold(playback);
        }

        public void OnHoldNoteComplete(FallingNote note, float endTime) => AwardHold(note);

        public void OnHoldNoteFailed(FallingNote note)
        {
            RegisterResult(JudgeResult.Miss);
            GameAPP.PlaySound(26, 0.5f, 1f);
        }

        public void OnHoldKeyReleased(int lane)
        {
            if (lane >= 0 && lane < LaneCount && owners[lane].HasValue)
                EndLane(lane, owners[lane].Value);
        }

        public void OnHoldBeatJudge(FallingNote note, float judgeTime) => AwardHold(note);

        private void AwardHold(FallingNote note)
        {
            RegisterResult(JudgeResult.Perfect);
            if (note == null) return;
            Burst(note.transform.position, 3, 3f);
        }

        private void ApplyTapResult(FallingNote note, JudgeResult result)
        {
            RegisterResult(result);
            if (note == null) return;
            Vector3 position = note.transform.position;
            var particles = ParticleManager.Instance;
            if (result == JudgeResult.Miss)
            {
                particles?.SetParticle(11, position, 11);
                GameAPP.PlaySound(26, 0.5f, 1f);
                return;
            }

            int count = result == JudgeResult.Perfect ? 3 : result == JudgeResult.Great ? 2 : 1;
            Burst(position, count, result == JudgeResult.Good ? 1f : 3f);
            GameAPP.PlaySound(97, 0.5f, 1f);
            if (particle != null && particle.gameObject.activeSelf) particle.Die();
            int judgeParticle = result == JudgeResult.Perfect ? (int)ParticleType.Perfect
                : result == JudgeResult.Great ? (int)ParticleType.Great : (int)ParticleType.Good;
            particle = particles?.SetParticle(judgeParticle, position + Vector3.up * 0.6f, 11);
            Shoot(result);
        }

        private static void Burst(Vector3 position, int count, float scale)
        {
            for (int i = 0; i < count; i++)
            {
                var effect = ParticleManager.Instance?.SetParticle(62, position, 11);
                if (effect != null) effect.transform.localScale *= scale;
            }
        }

        private void RegisterResult(JudgeResult result)
        {
            if (board != null && Board.Instance == board) board.thePoints += judgeSystem.GetScore(result);
            if (result == JudgeResult.Miss)
            {
                comboManager.currentCombo = 0;
                comboManager.missCount++;
            }
            else
            {
                comboManager.currentCombo++;
                comboManager.maxCombo = Mathf.Max(comboManager.maxCombo, comboManager.currentCombo);
                switch (result)
                {
                    case JudgeResult.Perfect: comboManager.perfectCount++; break;
                    case JudgeResult.Great: comboManager.greatCount++; break;
                    case JudgeResult.Good: comboManager.goodCount++; break;
                }
                targetScale = 1.6f;
                targetScale2 = 0.9f;
            }
            UpdateComboText();
        }

        private void UpdateComboText()
        {
            string count = comboManager.currentCombo.ToString();
            if (comboText != null) comboText.text = count;
            if (comboText2 != null) comboText2.text = count;
        }

        private void ComboUpdate()
        {
            float step = Time.deltaTime * 5f;
            if (comboText != null)
                comboText.transform.localScale = Vector3.Lerp(comboText.transform.localScale, Vector3.one * targetScale, step);
            if (comboText2 != null)
                comboText2.transform.localScale = Vector3.Lerp(comboText2.transform.localScale, Vector3.one * targetScale2, step);
            targetScale = Mathf.Lerp(targetScale, 0.8f, step);
            targetScale2 = Mathf.Lerp(targetScale2, 0.7f, step);
        }

        private void Shoot(JudgeResult result)
        {
            var creator = CreateBullet.Instance;
            if (creator == null || board == null || board != Board.Instance || board.roadNum <= 0) return;
            var type = result == JudgeResult.Perfect ? CreateBullet.BulletType.SuperCherry
                : result == JudgeResult.Great ? CreateBullet.BulletType.Cherry : CreateBullet.BulletType.Pea;
            int damage = result == JudgeResult.Good ? 100 : 300;
            int count = 1 + Mathf.Min(comboManager.currentCombo / 10, 5);
            float x = Lawnf.GetBoxXFromColumn(-1);
            var origin = new Vector2(x, Lawnf.GetBoxYFromRow(board.roadNum / 2));
            for (int i = 0; i < count; i++)
            {
                var nearest = Lawnf.GetNearestZombie(origin, maxDist: float.PositiveInfinity);
                int row = nearest != null && UnityEngine.Random.Range(0, 3) != 0
                    ? nearest.theZombieRow : UnityEngine.Random.Range(0, board.roadNum);
                float y = Lawnf.GetBoxYFromRow(row) + 0.7f;
                var shot = creator.SetBullet(x, y, row, (int)type, 0);
                if (shot != null && shot.TryGetComponent<Bullet>(out var bullet)) bullet.Damage = damage;
            }
        }

        private NoteTrack GetTrack(int lane) => lane >= 0 && lane < tracks.Count ? tracks[lane] : null;
        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private FallingNote GetVisual(PlaybackNote note)
        {
            FallingNote view = null;
            while (view == null && visuals.Count > 0) view = visuals.Pop();
            if (view == null)
            {
                var go = notePrefab != null ? Instantiate(notePrefab, transform) : new GameObject("FallingNote");
                go.transform.SetParent(transform, false);
                if (!go.TryGetComponent(out view)) view = go.AddComponent<FallingNote>();
                if (notePrefab == null)
                {
                    var sprite = go.AddComponent<SpriteRenderer>();
                    sprite.sprite = GetFallbackNoteSprite();
                    sprite.sortingOrder = 15;
                }
            }
            view.enabled = false;
            view.data = note.Source;
            view.trackIndex = note.Source.track;
            var tail = view.transform.Find("Hold duration");
            if (note.IsHold)
            {
                if (tail == null)
                {
                    var head = view.GetComponentInChildren<SpriteRenderer>();
                    tail = new GameObject("Hold duration", typeof(SpriteRenderer)).transform;
                    tail.SetParent(view.transform, false);
                    var sprite = tail.GetComponent<SpriteRenderer>();
                    sprite.sprite = head != null ? head.sprite : GetFallbackNoteSprite();
                    sprite.sortingLayerID = head != null ? head.sortingLayerID : 0;
                    sprite.sortingOrder = head != null ? head.sortingOrder - 1 : 14;
                    sprite.color = new Color(1f, 1f, 1f, 0.6f);
                }
                note.Tail = tail.GetComponent<SpriteRenderer>();
            }
            if (tail != null) tail.gameObject.SetActive(note.IsHold);
            view.gameObject.SetActive(true);
            GetTrack(note.Source.track)?.activeNotes.Add(view);
            return view;
        }

        private static Sprite GetFallbackNoteSprite()
        {
            if (fallbackNoteSprite == null)
                fallbackNoteSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1),
                    new Vector2(0.5f, 0.5f), 1f);
            return fallbackNoteSprite;
        }

        private void PositionVisual(PlaybackNote note)
        {
            if (note.View == null) return;
            var track = GetTrack(note.Source.track);
            Vector3 hit = track != null ? track.transform.position
                : new Vector3((note.Source.track - 1.5f) * 2.2f, -3.5f);
            float speed = 13f / FallTime;
            float head = note.Holding ? 0f : Mathf.Max(0f, (note.Hit - currentBGMTime) * speed);
            note.View.transform.position = hit + Vector3.up * head;
            if (note.Tail == null || note.Tail.sprite == null) return;
            float duration = note.End - (note.Holding ? currentBGMTime : note.Hit);
            float height = Mathf.Max(0f, duration * speed) / Mathf.Max(0.01f, Mathf.Abs(note.View.transform.lossyScale.y));
            note.Tail.transform.localPosition = Vector3.up * (height * 0.5f);
            var size = note.Tail.sprite.bounds.size;
            note.Tail.transform.localScale = new Vector3(0.3f, height / size.y, 1f);
        }

        private void Recycle(PlaybackNote note)
        {
            active.Remove(note);
            int lane = note.Source.track;
            var track = GetTrack(lane);
            if (held[lane] == note) held[lane] = null;
            if (track != null)
            {
                if (track.currentHoldNote == note.View) track.currentHoldNote = null;
                track.activeNotes.Remove(note.View);
            }
            if (note.View == null) return;
            note.View.gameObject.SetActive(false);
            visuals.Push(note.View);
            note.View = null;
            note.Tail = null;
        }

        private void SetTrackSprite(int lane, bool highlighted)
        {
            var track = GetTrack(lane);
            if (track == null || track.trackRenderer == null) return;
            var sprite = highlighted ? track.highlightSprite : track.trackSprite;
            if (sprite != null) track.trackRenderer.sprite = sprite;
        }

        public void PauseGame()
        {
            if (!isPlaying || isPaused) return;
            isPaused = true;
            Suspend();
        }

        public void ResumeGame() => isPaused = false;

        private void Suspend()
        {
            for (int lane = 0; lane < LaneCount; lane++)
            {
                owners[lane] = null;
                nativeContacts[lane] = false;
                pressedKeys[lane] = KeyCode.None;
                held[lane] = null;
                if (holdKeyPressed != null && lane < holdKeyPressed.Length) holdKeyPressed[lane] = false;
                SetTrackSprite(lane, false);
            }
            if (!isPlaying || suspended) return;
            pausedAt = Clock;
            suspended = true;
            if (audioStarted && bgmSource != null) bgmSource.Pause();
        }

        private void StopRhythmGame(bool completed = false)
        {
            var load = audioLoad;
            audioLoad = null;
            load?.Cancel();
            if (!isPlaying) return;
            Suspend();
            isPlaying = false;
            if (bgmSource != null) bgmSource.Stop();
            if (importedClip != null)
            {
                if (bgmSource != null) bgmSource.clip = null;
                Destroy(importedClip);
                importedClip = null;
            }
            if (mutedMusic != null) mutedMusic.mute = originalMute;
            if (mutedDrums != null) mutedDrums.mute = originalDrumMute;
            mutedMusic = mutedDrums = null;
            while (active.Count > 0) Recycle(active[active.Count - 1]);
            if (completed && board != null && board == Board.Instance && !board.droppedAwardOrOver)
            {
                board.boardTag.disableSummonZombie = true;
                GameLevel.BoardVictory.Win(board);
            }
        }

        private void OnApplicationFocus(bool focused) { focusLost = !focused; if (!focused) Suspend(); }
        private void OnApplicationPause(bool paused) { appPaused = paused; if (paused) Suspend(); }
        private void OnDisable() { UIModalInput.WorldInputBlocked -= Suspend; Suspend(); }
        private void OnDestroy() { StopRhythmGame(); if (Instance == this) Instance = null; }
    }
}
