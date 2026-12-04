using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using RhythmGame;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace RhythmGameEditor
{
    public class RhythmGameChartEditorUI : BaseMenu
    {
        [Header("主面板")]
        [Tooltip("主面板GameObject")]
        public GameObject mainPanel;
        [Header("顶部信息")]
        [Tooltip("歌曲名称文本")]
        public TextMeshProUGUI songNameText;
        [Tooltip("BPM文本")]
        public TextMeshProUGUI bpmText;
        [Tooltip("当前时间文本")]
        public TextMeshProUGUI timeText;
        [Tooltip("节拍文本")]
        public TextMeshProUGUI beatText;
        [Tooltip("音符数量文本")]
        public TextMeshProUGUI noteCountText;
        [Tooltip("选中音符信息文本")]
        public TextMeshProUGUI selectedNoteInfoText;
        [Header("控制按钮")]
        [Tooltip("加载BGM按钮")]
        public TheButton loadBgmButton;
        [Tooltip("预设BGM按钮")]
        public TMP_Dropdown dropdown;
        [Tooltip("播放按钮")]
        public TheButton playButton;
        [Tooltip("暂停按钮")]
        public TheButton pauseButton;
        [Tooltip("停止按钮")]
        public TheButton stopButton;
        [Tooltip("保存JSON按钮")]
        public TheButton saveJsonButton;
        [Tooltip("加载JSON按钮")]
        public TheButton loadJsonButton;
        [Tooltip("复制代码按钮")]
        public TheButton copyCodeButton;
        [Tooltip("清空数据按钮")]
        public TheButton clearDataButton;
        [Tooltip("关闭按钮")]
        public TheButton closeButton;
        [Header("设置")]
        [Tooltip("吸附开关")]
        public Toggle snapToggle;
        [Tooltip("自动跟随开关")]
        public Toggle autoFollowToggle;
        [Tooltip("Hold模式开关")]
        public Toggle holdModeToggle;
        [Tooltip("BPM输入框")]
        public TMP_InputField bpmInputField;
        [Tooltip("歌曲名输入框")]
        public TMP_InputField songNameInputField;
        [Tooltip("音频偏移输入框")]
        public TMP_InputField audioOffsetInputField;
        [Header("缩放控制")]
        [Tooltip("缩放滑块")]
        public Slider zoomSlider;
        [Tooltip("缩放文本")]
        public TextMeshProUGUI zoomText;
        [Tooltip("滚动条")]
        public Scrollbar scrollScrollbar;
        [Header("子系统")]
        [Tooltip("时间轴渲染器")]
        public TimelineRendererLineRenderer timelineRenderer;
        [Tooltip("音符录制器")]
        public NoteRecorder noteRecorder;
        [Tooltip("数据管理器")]
        public RhythmEditorDataManager dataManager;
        public RhythmLevelData levelData;
        private static readonly MusicType[] PresetTracks = (MusicType[])Enum.GetValues(typeof(MusicType));
        private AudioSource audioSource;
        private AudioSource mutedMusic;
        private bool wasMuted;
        private bool recording;
        private bool paused;
        private float pausedTime;
        private NoteData currentHoldNote;
        private int selectedNoteIndex = -1;
        private CancellationTokenSource audioLoad;
        private AudioClip importedClip;

        public float AudioOffset { get => levelData.audioOffset; set => levelData.audioOffset = value; }
        public float BPM { get => levelData.bpm; set => levelData.bpm = value; }
        public List<NoteData> RecordedNotes => levelData.notes ??= new List<NoteData>();
        public string SongName { get => levelData.musicName; set => levelData.musicName = value; }

        protected override void Awake()
        {
            base.Awake();
            levelData ??= new RhythmLevelData();
            if (!TryGetComponent(out audioSource)) audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.loop = false;
        }

        private void Start()
        {
            InitializeSubSystems();
            BindUIEvents();
            audioSource.clip = RhythmGameManager.ResolveMusicClip(levelData);
            string path = RhythmGameManager.FindMusicFile(SongName);
            if (path != null) LoadAudio(path, false).Forget();
            if (Application.isMobilePlatform)
            {
                foreach (var hint in GetComponentsInChildren<TMP_Text>(true))
                    if (EnglishRuntimeTranslator.SourceText(hint) is string source && source.Contains("操作指南") && source.Contains("Delete/Backspace"))
                        hint.text = "录制中点按轨道录入音符；双击空白轨道添加，双击音符删除单条；使用滑块和滚动条查看谱面。";
            }
            UpdateUI();
        }

        private void InitializeSubSystems()
        {
            if (!IsFinite(BPM) || BPM <= 0f) BPM = 160f;
            if (noteRecorder != null)
            {
                noteRecorder.Initialize(audioSource, BPM);
                noteRecorder.enableSnap = snapToggle != null && snapToggle.isOn;
                noteRecorder.OnNoteRecorded = OnNoteRecorded;
                noteRecorder.OnPauseToggle = OnRecorderPauseToggle;
                noteRecorder.OnNoteDeleted = OnNoteDeleted;
            }
            if (timelineRenderer != null)
            {
                timelineRenderer.Initialize(audioSource, BPM);
                timelineRenderer.OnNoteSelected = OnNoteSelected;
                timelineRenderer.OnPositionClicked = OnPositionClicked;
                timelineRenderer.OnNoteDragged = OnNoteDragged;
                timelineRenderer.OnTrackTapped = (lane, _) =>
                {
                    if (!recording || paused) return false;
                    TapTrack(lane);
                    return true;
                };
                timelineRenderer.OnEmptyTrackDoubleTapped = InsertNoteAt;
                timelineRenderer.OnNoteDeleteRequested = _ => DeleteSelectedNote();
            }
        }

        private static void Bind(TheButton button, UnityAction callback)
        {
            if (button == null) return;
            button.theEvent ??= new UnityEvent();
            button.theEvent.AddListener(callback);
        }

        private void BindUIEvents()
        {
            Bind(closeButton, PopMenu);
            Bind(playButton, StartRecording);
            Bind(pauseButton, TogglePause);
            Bind(stopButton, StopRecording);
            if (stopButton != null && closeButton != null && saveJsonButton != null && noteRecorder != null)
            {
                var left = (RectTransform)closeButton.transform;
                var right = (RectTransform)saveJsonButton.transform;
                Vector2 middle = (left.anchoredPosition + right.anchoredPosition) * 0.5f;
                AddBeatButton("PreviousBeat", "上一拍", middle + Vector2.left * 75f, noteRecorder.GoBackOneBeat);
                AddBeatButton("AuditionBeat", "播放一拍", middle + Vector2.right * 75f, noteRecorder.PlayOneBeat);
            }
            Bind(saveJsonButton, SaveAsJSON);
            Bind(loadJsonButton, LoadFromJSON);
            Bind(copyCodeButton, CopyToClipboard);
            Bind(clearDataButton, ClearData);
            Bind(loadBgmButton, LoadBGM);
            if (dropdown != null)
            {
                var options = new List<string> { "预设 BGM" };
                options.AddRange(PresetTracks.Select(track => track.ToString()));
                dropdown.ClearOptions();
                dropdown.AddOptions(options);
                dropdown.onValueChanged.AddListener(SelectPreset);
            }
            if (snapToggle != null) snapToggle.onValueChanged.AddListener(value =>
            {
                if (noteRecorder != null) noteRecorder.enableSnap = value;
            });
            if (holdModeToggle != null) holdModeToggle.onValueChanged.AddListener(value =>
            {
                if (!value) DiscardIncompleteHold();
            });
            if (bpmInputField != null) bpmInputField.onEndEdit.AddListener(OnBPMChanged);
            if (songNameInputField != null) songNameInputField.onEndEdit.AddListener(OnSongNameChanged);
            if (audioOffsetInputField != null) audioOffsetInputField.onEndEdit.AddListener(OnAudioOffsetChanged);
            if (zoomSlider != null)
            {
                zoomSlider.onValueChanged.AddListener(OnZoomChanged);
                OnZoomChanged(zoomSlider.value);
            }
            if (scrollScrollbar != null) scrollScrollbar.onValueChanged.AddListener(OnScrollChanged);
        }

        private void AddBeatButton(string name, string label, Vector2 position, UnityAction step)
        {
            var button = Instantiate(stopButton, closeButton.transform.parent, false);
            button.name = name;
            var rect = (RectTransform)button.transform;
            rect.anchoredPosition = position;
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 142f);
            button.GetComponentInChildren<TMP_Text>(true).text = label;
            button.theEvent = new UnityEvent();
            Bind(button, () =>
            {
                if (audioSource.clip == null) return;
                if (recording && !paused) TogglePause();
                step();
            });
            button.Interactable = true;
            button.gameObject.SetActive(true);
        }

        private void SelectPreset(int index)
        {
            if (index <= 0 || index > PresetTracks.Length) return;
            CancelAudioLoad();
            StopRecording();
            ReleaseImportedClip();
            levelData.musicType = PresetTracks[index - 1];
            if (RhythmGameManager.IsMusicFile(SongName)) SongName = levelData.musicType.ToString();
            audioSource.clip = GameAPP.GetMusicClip(levelData.musicType);
            UpdateUI();
        }

        private void LoadBGM()
        {
            try
            {
                string root = SaveInfo.GetDataPath();
                string[] paths = new[] { root, Path.Combine(root, "RhythmCharts") }
                    .Where(Directory.Exists)
                    .SelectMany(path => Directory.EnumerateFiles(path))
                    .Where(RhythmGameManager.IsMusicFile)
                    .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
                    .ToArray();
                if (paths.Length == 0)
                {
                    InGameText.Instance?.ShowText("请将 MP3、WAV 或 OGG 文件放入谱面目录。", 3f, -400f);
                    return;
                }
                ChooseFile(paths, path => LoadAudio(path, true).Forget());
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                ShowFileError(ex);
            }
        }

        private void ChooseFile(string[] paths, Action<string> selected)
        {
            if (paths.Length == 1)
            {
                selected(paths[0]);
                return;
            }
            var prefab = Resources.Load<GameObject>("ui/prefabs/MultipleChoiceMenu");
            var menu = PushPrefab(prefab) as MultipleChoiceMenu;
            if (menu == null) return;
            menu.SetCancelable(true);
            menu.RegisterWindow(Mathf.Min(3, paths.Length));
            menu.ClearOptions();
            foreach (string path in paths)
            {
                menu.RegisterOption(Path.GetFileName(path), string.Empty, () =>
                {
                    menu.PopMenu();
                    selected(path);
                });
            }
        }

        private async UniTask LoadAudio(string path, bool setSongName)
        {
            CancelAudioLoad();
            using var load = CancellationTokenSource.CreateLinkedTokenSource(this.GetCancellationTokenOnDestroy());
            audioLoad = load;
            try
            {
                var clip = await RhythmGameManager.LoadMusicFile(path, load.Token);
                if (clip == null)
                {
                    InGameText.Instance?.ShowText("无法载入音频。", 2.5f, -400f);
                    return;
                }
                if (audioLoad != load)
                {
                    Destroy(clip);
                    return;
                }
                StopRecording();
                ReleaseImportedClip();
                importedClip = clip;
                audioSource.clip = clip;
                if (setSongName) SongName = Path.GetFileName(path);
                UpdateUI();
            }
            catch (OperationCanceledException) { }
            finally
            {
                if (audioLoad == load) audioLoad = null;
            }
        }

        private void CancelAudioLoad()
        {
            var load = audioLoad;
            audioLoad = null;
            load?.Cancel();
        }

        private void ReleaseImportedClip()
        {
            if (importedClip == null) return;
            if (audioSource != null && audioSource.clip == importedClip) audioSource.clip = null;
            Destroy(importedClip);
            importedClip = null;
        }

        private void StartRecording()
        {
            if (audioSource == null || audioSource.clip == null)
            {
                InGameText.Instance?.ShowText("请先载入音频。", 2.5f, -400f);
                return;
            }
            StopRecording();
            mutedMusic = GameAPP.music != audioSource ? GameAPP.music : null;
            if (mutedMusic != null)
            {
                wasMuted = mutedMusic.mute;
                mutedMusic.mute = true;
            }
            audioSource.time = 0f;
            audioSource.Play();
            recording = true;
            if (noteRecorder != null) noteRecorder.StartRecording();
            UpdateUI();
        }

        private void StopRecording()
        {
            recording = false;
            paused = false;
            if (audioSource != null) audioSource.Stop();
            if (noteRecorder != null)
            {
                noteRecorder.StopRecording();
                noteRecorder.StopAllCoroutines();
            }
            if (mutedMusic != null) mutedMusic.mute = wasMuted;
            mutedMusic = null;
            DiscardIncompleteHold();
            RecordedNotes.RemoveAll(note => note == null);
            RecordedNotes.Sort((a, b) => a.time.CompareTo(b.time));
            ClearNoteSelection();
            UpdateUI();
        }

        private void TogglePause()
        {
            if (!recording || audioSource == null || audioSource.clip == null) return;
            if (paused) audioSource.UnPause();
            else audioSource.Pause();
            SetPaused(!paused);
        }

        private void OnRecorderPauseToggle()
        {
            if (!recording)
            {
                if (audioSource != null) audioSource.Stop();
                return;
            }
            // NoteRecorder has already changed the AudioSource when it signals this event.
            if (paused && audioSource != null)
            {
                audioSource.time = pausedTime;
                audioSource.UnPause();
            }
            SetPaused(!paused);
        }

        private void SetPaused(bool value)
        {
            paused = value;
            if (paused) pausedTime = audioSource.time;
            if (noteRecorder != null)
            {
                if (paused) noteRecorder.StopRecording();
                else noteRecorder.StartRecording();
            }
            UpdateUI();
        }

        private void OnNoteRecorded(int trackIndex, float time, float bpm)
        {
            // The prefab maps digits and numeric keypad digits to the same four tracks.
            if (!recording || paused || trackIndex < 0 || trackIndex >= 8 || !IsFinite(time)) return;
            int lane = trackIndex % 4;
            if (holdModeToggle != null && holdModeToggle.isOn)
            {
                if (currentHoldNote == null)
                {
                    currentHoldNote = new NoteData { time = time, endTime = time, track = lane, type = NoteType.Hold };
                    RecordedNotes.Add(currentHoldNote);
                }
                else if (lane == currentHoldNote.track && time > currentHoldNote.time)
                {
                    currentHoldNote.endTime = time;
                    currentHoldNote = null;
                }
                else
                {
                    InGameText.Instance?.ShowText("请在同一轨道结束长按音符。", 2f, -400f);
                }
            }
            else
            {
                RecordedNotes.Add(new NoteData { time = time, track = lane, type = NoteType.Tap });
            }
            UpdateUI();
        }

        private void DiscardIncompleteHold()
        {
            if (currentHoldNote == null) return;
            RecordedNotes.Remove(currentHoldNote);
            currentHoldNote = null;
            ClearNoteSelection();
            UpdateUI();
        }

        private void ClearData()
        {
            currentHoldNote = null;
            RecordedNotes.Clear();
            ClearNoteSelection();
            UpdateUI();
        }

        private void OnNoteSelected(int index)
        {
            selectedNoteIndex = index >= 0 && index < RecordedNotes.Count ? index : -1;
            UpdateSelectedNoteInfo();
        }

        private void OnNoteDragged(NoteData note) => UpdateSelectedNoteInfo();

        public void TapTrack(int lane)
        {
            int clamped = Mathf.Clamp(lane, 0, 3);
            if (noteRecorder != null) noteRecorder.RecordNote(clamped);
            else OnNoteRecorded(clamped, audioSource != null ? audioSource.time : 0f, BPM);
        }

        public void InsertNoteAt(int lane, float time)
        {
            if (!IsFinite(time)) return;
            int clamped = Mathf.Clamp(lane, 0, 3);
            float t = Mathf.Max(0f, snapToggle != null && snapToggle.isOn && noteRecorder != null ? noteRecorder.SnapToBeat(time) : time);
            bool hold = holdModeToggle != null && holdModeToggle.isOn;
            float endT = hold ? t + Mathf.Max(0.1f, 60f / Mathf.Max(1f, BPM)) : 0f;
            var added = new NoteData { time = t, endTime = endT, track = clamped, type = hold ? NoteType.Hold : NoteType.Tap };
            RecordedNotes.Add(added);
            selectedNoteIndex = RecordedNotes.Count - 1;
            UpdateUI();
        }

        public void DeleteSelectedNote() => OnNoteDeleted();

        private void OnNoteDeleted()
        {
            if (selectedNoteIndex < 0 || selectedNoteIndex >= RecordedNotes.Count) return;
            if (RecordedNotes[selectedNoteIndex] == currentHoldNote) currentHoldNote = null;
            RecordedNotes.RemoveAt(selectedNoteIndex);
            ClearNoteSelection();
            UpdateUI();
        }

        private void ClearNoteSelection()
        {
            selectedNoteIndex = -1;
            if (timelineRenderer != null) timelineRenderer.ClearSelection();
        }

        private void OnPositionClicked(float time)
        {
            if (audioSource != null && audioSource.clip != null && IsFinite(time))
            {
                var clip = audioSource.clip;
                audioSource.timeSamples = Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp(time, 0f, clip.length) * clip.frequency),
                    0, Mathf.Max(0, clip.samples - 1));
                if (paused) pausedTime = audioSource.time;
            }
            ClearNoteSelection();
            UpdateSelectedNoteInfo();
        }

        private void SaveAsJSON()
        {
            var notes = RecordedNotes.Where(note => note != null && note != currentHoldNote).OrderBy(note => note.time).ToList();
            bool saved = dataManager != null && dataManager.TrySaveAsJSON(notes, SongName, BPM, AudioOffset, levelData.musicType);
            InGameText.Instance?.ShowText(saved ? "已保存谱面。" : "无法保存谱面。", 2.5f, -400f);
        }

        private void LoadFromJSON()
        {
            if (dataManager == null) return;
            try
            {
                var paths = dataManager.GetSavedCharts();
                if (paths == null || paths.Length == 0)
                {
                    InGameText.Instance?.ShowText("谱面目录中没有 JSON 文件。", 2.5f, -400f);
                    return;
                }
                Array.Sort(paths, StringComparer.OrdinalIgnoreCase);
                ChooseFile(paths, LoadChartFile);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                ShowFileError(ex);
            }
        }

        private void LoadChartFile(string path)
        {
            try
            {
                var data = dataManager.LoadFromJSON(path);
                if (data != null) LoadLevelData(data);
                else InGameText.Instance?.ShowText("无法载入谱面。", 2.5f, -400f);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException)
            {
                ShowFileError(ex);
            }
        }

        private void LoadLevelData(RhythmLevelData data)
        {
            CancelAudioLoad();
            StopRecording();
            ReleaseImportedClip();
            levelData = new RhythmLevelData
            {
                musicName = data.musicName,
                musicType = data.musicType,
                bpm = IsFinite(data.bpm) && data.bpm > 0f ? data.bpm : 160f,
                fallTime = IsFinite(data.fallTime) && data.fallTime > 0f ? data.fallTime : 1f,
                audioOffset = IsFinite(data.audioOffset) ? data.audioOffset : 0f,
            };
            if (data.notes != null)
            {
                foreach (var note in data.notes)
                {
                    if (note == null || !IsFinite(note.time) || note.track < 0 || note.track >= 4) continue;
                    if (note.type == NoteType.Hold && (!IsFinite(note.endTime) || note.endTime <= note.time)) continue;
                    RecordedNotes.Add(new NoteData { time = note.time, endTime = note.endTime, track = note.track, type = note.type });
                }
                RecordedNotes.Sort((a, b) => a.time.CompareTo(b.time));
            }

            audioSource.clip = RhythmGameManager.ResolveMusicClip(levelData);
            string path = RhythmGameManager.FindMusicFile(SongName);
            if (path != null) LoadAudio(path, false).Forget();
            ApplyBPM();
            OnScrollChanged(0f);
            if (scrollScrollbar != null) scrollScrollbar.SetValueWithoutNotify(0f);
            UpdateUI();
        }

        private void CopyToClipboard()
        {
            if (dataManager == null) return;
            var notes = RecordedNotes.Where(note => note != null && note != currentHoldNote).OrderBy(note => note.time).ToList();
            dataManager.CopyToClipboard(dataManager.GenerateCSharpCode(notes, SongName, BPM));
            InGameText.Instance?.ShowText("已复制谱面代码。", 2.5f, -400f);
        }

        public void OpenFile()
        {
            try
            {
                string directory = Path.Combine(SaveInfo.GetDataPath(), "RhythmCharts");
                Directory.CreateDirectory(directory);
                if (Application.isMobilePlatform)
                    InGameText.Instance?.ShowText(directory, 3f, -400f);
                else
                    Application.OpenURL(new Uri(Path.GetFullPath(directory)).AbsoluteUri);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                ShowFileError(ex);
            }
        }

        private static void ShowFileError(Exception exception)
        {
            Debug.LogWarning(exception.Message);
            InGameText.Instance?.ShowText("无法读取谱面目录或文件。", 2.5f, -400f);
        }

        private void OnBPMChanged(string value)
        {
            if (TryParse(value, out float result) && result > 0f)
            {
                BPM = result;
                ApplyBPM();
            }
            UpdateUI();
        }

        private void ApplyBPM()
        {
            if (noteRecorder != null) noteRecorder.SetBPM(BPM);
            if (timelineRenderer != null) timelineRenderer.bpm = BPM;
        }

        private void OnSongNameChanged(string value) { SongName = value; UpdateUI(); }

        private void OnAudioOffsetChanged(string value)
        {
            if (TryParse(value, out float result)) AudioOffset = result;
            UpdateUI();
        }

        private static bool TryParse(string value, out float number) =>
            (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out number)
                || float.TryParse(value, out number)) && IsFinite(number);

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private void OnZoomChanged(float value)
        {
            if (timelineRenderer != null) timelineRenderer.timelineZoom = Mathf.Clamp(value, 0.1f, 10f);
            if (zoomText != null) zoomText.text = $"{value:F1}x";
            UpdateScrollSize();
            if (autoFollowToggle == null || autoFollowToggle.isOn) UpdateAutoScroll();
        }

        private void OnScrollChanged(float value)
        {
            if (timelineRenderer != null) timelineRenderer.timelineScroll = value;
        }

        private void UpdateScrollSize()
        {
            if (scrollScrollbar != null && timelineRenderer != null)
                scrollScrollbar.size = Mathf.Clamp01(1f / Mathf.Max(1f, timelineRenderer.timelineZoom));
        }

        private void UpdateAutoScroll()
        {
            if (audioSource == null || audioSource.clip == null || timelineRenderer == null || scrollScrollbar == null) return;
            float length = audioSource.clip.length;
            float visible = length / Mathf.Max(1f, timelineRenderer.timelineZoom);
            float start = Mathf.Clamp(audioSource.time - visible * 0.5f, 0f, length - visible);
            float scroll = length > visible ? start / (length - visible) : 0f;
            scrollScrollbar.SetValueWithoutNotify(scroll);
            OnScrollChanged(scroll);
        }

        private void Update()
        {
            if (audioSource == null) return;
            if (recording && !paused && !audioSource.isPlaying) StopRecording();
            float time = audioSource.time;
            if (paused) pausedTime = time;
            if (timelineRenderer != null)
                timelineRenderer.UpdateTimeline(RecordedNotes, time, snapToggle != null && snapToggle.isOn);
            if (autoFollowToggle == null || autoFollowToggle.isOn) UpdateAutoScroll();
            UpdateTimeDisplay();
        }

        private void UpdateTimeDisplay()
        {
            if (audioSource == null) return;
            float time = audioSource.time;
            if (timeText != null)
                timeText.text = audioSource.clip != null ? $"{time:F2}s / {audioSource.clip.length:F2}s" : $"{time:F2}s";
            if (beatText != null) beatText.text = $"{time * BPM / 60f:F2} 拍";
        }

        private void UpdateSelectedNoteInfo()
        {
            if (selectedNoteInfoText == null) return;
            if (selectedNoteIndex < 0 || selectedNoteIndex >= RecordedNotes.Count)
            {
                selectedNoteInfoText.text = "未选中音符";
                return;
            }
            var note = RecordedNotes[selectedNoteIndex];
            string time = note.type == NoteType.Hold ? $"{note.time:F3}–{note.endTime:F3}s" : $"{note.time:F3}s";
            selectedNoteInfoText.text = $"音符 {selectedNoteIndex + 1}，轨道 {note.track + 1}，{time}";
        }

        private void UpdateUI()
        {
            if (songNameText != null) songNameText.text = string.IsNullOrEmpty(SongName) ? "未命名谱面" : SongName;
            if (bpmText != null) bpmText.text = $"BPM {BPM:G}";
            if (noteCountText != null) noteCountText.text = $"音符 {RecordedNotes.Count}";
            if (songNameInputField != null) songNameInputField.SetTextWithoutNotify(SongName ?? string.Empty);
            if (bpmInputField != null) bpmInputField.SetTextWithoutNotify(BPM.ToString("G", CultureInfo.InvariantCulture));
            if (audioOffsetInputField != null)
                audioOffsetInputField.SetTextWithoutNotify(AudioOffset.ToString("G", CultureInfo.InvariantCulture));
            if (dropdown != null)
                dropdown.SetValueWithoutNotify(importedClip != null ? 0 : Array.IndexOf(PresetTracks, levelData.musicType) + 1);
            if (playButton != null) playButton.Interactable = audioSource != null && audioSource.clip != null;
            if (pauseButton != null)
            {
                pauseButton.Interactable = recording;
                var text = pauseButton.GetComponentInChildren<TMP_Text>();
                if (text != null) text.text = paused ? "继续" : "暂停";
            }
            if (stopButton != null) stopButton.Interactable = recording;
            UpdateTimeDisplay();
            UpdateSelectedNoteInfo();
        }

        public override void OnExit()
        {
            CancelAudioLoad();
            StopRecording();
            ReleaseImportedClip();
            GameAPP.ChangeMusic(MusicType.SelectCard);
        }

        protected override void OnDestroy()
        {
            CancelAudioLoad();
            ReleaseImportedClip();
            if (mutedMusic != null) mutedMusic.mute = wasMuted;
            base.OnDestroy();
        }
    }
}
