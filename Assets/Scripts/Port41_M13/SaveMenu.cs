using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class SaveMenu : BaseMenu
{
    public static SaveMenu Instance;
    public SurvivalLevel level;
    public TextMeshProUGUI menuTitle;
    public TheButton StartNewGameButton;
    public TheButton EnterSelectedButton;
    public TheButton DeleteSelectedButton;
    public TheButton EditSelectedButton;
    public TheButton CoverSelectedButton;
    public TheButton SaveAsNewButton;
    public TheButton ExitButton;
    public UnityEvent actionOnCreateNewLevel;
    public LevelSaveEnter selectedLevel;
    public LevelSaveEnter sampleLevel;
    public bool saveMode;

    public SaveBoardData LastRead { get; private set; }
    public event Action<SaveBoardData> BoardSnapshotRead;

    private readonly List<LevelSaveEnter> rows = new List<LevelSaveEnter>();
    private ReNameMenu renameDialog;

    protected override void Awake()
    {
        base.Awake();
        Instance = this;
        saveMode = Board.Instance != null;
        Bind(StartNewGameButton, OnStartGameButtonClicked);
        Bind(EnterSelectedButton, OnEnterSelectedButtonClicked);
        Bind(DeleteSelectedButton, OnDeleteSelectedButtonClicked);
        Bind(EditSelectedButton, OnEditSelectedButtonClicked);
        Bind(CoverSelectedButton, OnCoverSelectedButtonClicked);
        Bind(SaveAsNewButton, OnSaveAsNewButtonClicked);
        Bind(ExitButton, OnExitButtonClicked);
        Bind(transform.Find("Back")?.GetComponent<TheButton>(), OnExitButtonClicked);
        var enterText = EnterSelectedButton != null ? EnterSelectedButton.GetComponentInChildren<TextMeshProUGUI>(true) : null;
        if (enterText != null) enterText.text = "查看选中的存档";
        InitLevelSaveEnters();
    }

    public void InitLevelSaveEnters()
    {
        int previousSlot = selectedLevel != null ? selectedLevel.id : -1;
        selectedLevel = null;
        foreach (var row in rows)
        {
            row.gameObject.SetActive(false);
            if (Application.isPlaying) Destroy(row.gameObject);
            else DestroyImmediate(row.gameObject);
        }
        rows.Clear();
        if (sampleLevel != null)
        {
            sampleLevel.gameObject.SetActive(false);
            foreach (int slot in EvolutionModeSaves.Current.GetBoardSlots())
            {
                var saved = SaveMenuBtn.ReadBoard(slot);
                if (saved == null) continue;
                var row = Instantiate(sampleLevel, sampleLevel.transform.parent, false);
                row.id = slot;
                row.level = level;
                row.data = new SurvivalData { name = GetSlotName(saved, slot), boardData = saved, plants = saved.plants };
                if (row.text != null) row.text.text = $"{row.data.name}\n{saved.sceneType} · 第 {saved.theCurrentSurvivalRound} 轮";
                Bind(row, () => OnLevelEnterClicked(row));
                rows.Add(row);
                row.gameObject.SetActive(true);
                UISafeAreaAdapter.EnsureTouchTarget(row.HitGraphic);
                if (row.id == previousSlot) selectedLevel = row;
            }
        }
        if (selectedLevel == null && rows.Count > 0) selectedLevel = rows[0];
        if (menuTitle != null) menuTitle.text = rows.Count == 0 ? "暂无关卡存档" : "选择关卡存档";
        UpdateControls();
    }

    public static void InitSaveMenu(SurvivalLevel level, bool saveMode = false)
    {
        if (Instance == null) return;
        Instance.level = level;
        Instance.saveMode = saveMode;
        Instance.InitLevelSaveEnters();
    }

                    public void OnCoverSelectedButtonClicked()
    {
        if (!CanWrite || selectedLevel == null)
        {
            InGameText.Instance?.ShowText("请选择需要覆盖的存档槽位", 2f, -400f);
            return;
        }
        if (SaveMenuBtn.WriteBoard(selectedLevel.id, Board.Instance, selectedLevel.data.name, out _))
        {
            InitLevelSaveEnters();
            GameAPP.PlaySound(1);
            InGameText.Instance?.ShowText("存档覆盖成功", 2f, -400f);
        }
    }

    public void OnDeleteSelectedButtonClicked()
    {
        if (selectedLevel != null && EvolutionModeSaves.Current.SaveBoard(selectedLevel.id, new SaveBoardData()))
            InitLevelSaveEnters();
    }

    public void OnEditSelectedButtonClicked()
    {
        if (selectedLevel == null || renameDialog != null && renameDialog.gameObject.activeSelf) return;
        if (renameDialog != null) Destroy(renameDialog.gameObject);
        var prefab = Resources.Load<GameObject>("ui/prefabs/ReNameMenu");
        if (prefab == null || transform.parent == null) return;
        var dialog = Instantiate(prefab, transform.parent, false).GetComponent<ReNameMenu>();
        if (dialog == null) return;
        renameDialog = dialog;
        dialog.SetTitle("重命名存档");
        dialog.SetInputText(selectedLevel.data.name);
        dialog.gameObject.SetActive(true);
        if (dialog.input == null || dialog.activeButton == null) return;
        dialog.input.characterLimit = 40;
        int slot = selectedLevel.id;
        dialog.activeButton.clickEvent ??= new UnityEvent();
        dialog.activeButton.clickEvent.AddListener(() =>
        {
            string name = dialog.input.text?.Trim();
            var data = SaveMenuBtn.ReadBoard(slot);
            if (string.IsNullOrEmpty(name) || data == null) return;
            data.displayName = name;
            if (!EvolutionModeSaves.Current.SaveBoard(slot, data)) return;
            dialog.PopMenu();
            Destroy(dialog.gameObject);
            renameDialog = null;
            InitLevelSaveEnters();
        });
    }

    public void OnEnterSelectedButtonClicked()
    {
        if (selectedLevel == null) return;
        LastRead = SaveMenuBtn.ReadBoard(selectedLevel.id);
        if (LastRead == null) return;
        if (menuTitle != null)
            menuTitle.text = $"{selectedLevel.data.name} · 第 {LastRead.theCurrentSurvivalRound} 轮 · {LastRead.plants.Count} 株";
        BoardSnapshotRead?.Invoke(LastRead);
    }

    public void OnExitButtonClicked() => PopMenu();

    public void OnLevelEnterClicked(LevelSaveEnter enter)
    {
        if (!rows.Contains(enter)) return;
        selectedLevel = enter;
        UpdateControls();
    }

    public void OnSaveAsNewButtonClicked()
    {
        if (!CanWrite) return;
        int slot = 0;
        foreach (var row in rows)
        {
            if (row.id != slot) break;
            slot++;
        }
        if (!SaveMenuBtn.WriteBoard(slot, Board.Instance, $"存档 {slot + 1}", out _)) return;
        InitLevelSaveEnters();
        OnLevelEnterClicked(rows.Find(row => row.id == slot));
        GameAPP.PlaySound(1);
        InGameText.Instance?.ShowText("关卡保存成功", 2f, -400f);
    }

    public void OnStartGameButtonClicked() => actionOnCreateNewLevel?.Invoke();

    private bool CanWrite => saveMode && Board.Instance != null;

    private void UpdateControls()
    {
        if (StartNewGameButton != null) StartNewGameButton.gameObject.SetActive(false);
        if (EnterSelectedButton != null) EnterSelectedButton.Interactable = selectedLevel != null;
        if (DeleteSelectedButton != null) DeleteSelectedButton.Interactable = selectedLevel != null;
        if (EditSelectedButton != null) EditSelectedButton.Interactable = selectedLevel != null;
        if (CoverSelectedButton != null)
        {
            CoverSelectedButton.gameObject.SetActive(CanWrite);
            CoverSelectedButton.Interactable = selectedLevel != null;
        }
        if (SaveAsNewButton != null) SaveAsNewButton.gameObject.SetActive(CanWrite);
        foreach (var row in rows)
            if (row.outLine != null) row.outLine.SetActive(row == selectedLevel);
    }

    private static string GetSlotName(SaveBoardData saved, int slot) =>
        string.IsNullOrWhiteSpace(saved.displayName) ? $"存档 {slot + 1}" : saved.displayName;

    private static void Bind(TheButton button, UnityAction action)
    {
        if (button == null) return;
        button.theEvent ??= new UnityEvent();
        button.theEvent.AddListener(action);
    }

    protected override void OnDestroy()
    {
        if (renameDialog != null) Destroy(renameDialog.gameObject);
        BoardSnapshotRead = null;
        if (Instance == this) Instance = null;
        base.OnDestroy();
    }

        private LevelSaveEnter CreateLevelEnter(SurvivalData data, int id, string path)
    {
        if (sampleLevel == null) return null;
        var row = Instantiate(sampleLevel, sampleLevel.transform.parent, false);
        row.id = id;
        row.path = path;
        row.level = level;
        row.data = data;
        row.InitEnter();
        Bind(row, () => OnLevelEnterClicked(row));
        rows.Add(row);
        row.gameObject.SetActive(true);
        return row;
    }

        private SurvivalData SaveCurrentBoard(int id, string name)
    {
        if (Board.Instance == null) return null;
        if (!SaveMenuBtn.WriteBoard(id, Board.Instance, name, out _)) return null;
        var read = SaveMenuBtn.ReadBoard(id);
        return new SurvivalData { name = name, boardData = read, plants = read?.plants ?? new List<SavePlantData>() };
    }

        private void Start()
    {
        saveMode = Board.Instance != null;
        UpdateControls();
        if (menuTitle != null)
            menuTitle.text = rows.Count == 0 ? "暂无关卡存档" : $"选择关卡存档 ({rows.Count})";
        GameAPP.PlaySound(19);
    }
}
