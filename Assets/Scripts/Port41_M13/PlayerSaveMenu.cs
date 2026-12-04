using System.IO;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class PlayerSaveMenu : BaseMenu
{
    [Serializable]
    public class PlayerData
    {
        public TheButton button;
        public string name;
        [NonSerialized] public string id;
    }

    public const string defaultName = "Player";
    public GameObject sampleName;
    public RectTransform content;
    public PlayerData currentSelect;
    public List<PlayerData> allPlayers = new List<PlayerData>();

    private readonly List<TheButton> dynamicallyCreatedButtons = new List<TheButton>();
    private TheButton defaultButton;
    private ReNameMenu renameDialog;

    protected override void Awake()
    {
        base.Awake();
        if (sampleName != null) defaultButton = sampleName.GetComponent<TheButton>();
        RefreshPlayerList();
    }

    public void RefreshPlayerList()
    {
        var profiles = EvolutionSaveProfiles.Current;
        string selected = currentSelect?.id ?? profiles.SelectedId;

        foreach (TheButton button in dynamicallyCreatedButtons)
        {
            if (button == null) continue;
            button.gameObject.SetActive(false);
            Destroy(button.gameObject);
        }
        dynamicallyCreatedButtons.Clear();
        allPlayers.Clear();
        foreach (var profile in profiles.Profiles)
        {
            var row = new PlayerData { id = profile.id, name = profile.name };
            if (defaultButton != null)
            {
                row.button = profile.id == EvolutionSaveProfiles.DefaultId
                    ? defaultButton : Instantiate(defaultButton, defaultButton.transform.parent, false);
                if (row.button != defaultButton)
                {
                    dynamicallyCreatedButtons.Add(row.button);
                    row.button.transform.SetSiblingIndex(defaultButton.transform.GetSiblingIndex() + dynamicallyCreatedButtons.Count);
                }
                BindButton(row);
            }
            allPlayers.Add(row);
        }
        currentSelect = allPlayers.Find(row => row.id == selected) ??
            allPlayers.Find(row => row.id == profiles.SelectedId);
        UpdateButtonsSelectionState();

        var gridRect = defaultButton != null ? defaultButton.transform.parent as RectTransform : null;
        if (gridRect == null) return;
        var scrollRect = gridRect.GetComponentInParent<ScrollRect>();
        if (scrollRect == null || scrollRect.content == null) return;

        LayoutRebuilder.ForceRebuildLayoutImmediate(gridRect);
        var scrollContent = scrollRect.content;
        float gridTop = scrollContent.InverseTransformPoint(gridRect.TransformPoint(0f, gridRect.rect.yMax, 0f)).y;
        float topInset = Mathf.Max(0f, scrollContent.rect.yMax - gridTop);
        scrollContent.sizeDelta = new Vector2(scrollContent.sizeDelta.x,
            Mathf.Max(800f, topInset + LayoutUtility.GetPreferredHeight(gridRect) + 32f));
    }

    public void CreatePlayerData()
    {
        var profile = EvolutionSaveProfiles.Current.AddProfile();
        if (profile == null) return;
        currentSelect = new PlayerData { id = profile.id };
        RefreshPlayerList();
    }

    public void DeletePlayerData()
    {
        if (currentSelect == null || !EvolutionSaveProfiles.Current.Remove(currentSelect.id)) return;
        currentSelect = null;
        RefreshPlayerList();
    }

    public void OK()
    {
        if (currentSelect == null) return;
        bool selected = SaveInfo.Instance != null ? SaveInfo.Instance.SelectLocalPlayer(currentSelect.id)
            : EvolutionSaveProfiles.Current.Select(currentSelect.id);
        if (selected) PopMenu();
    }

    public void ResetName()
    {
        if (currentSelect == null || transform.parent == null) return;
        if (renameDialog != null)
        {
            if (renameDialog.gameObject.activeSelf) return;
            Destroy(renameDialog.gameObject);
        }

        var prefab = Resources.Load<GameObject>("ui/prefabs/ReNameMenu");
        if (prefab == null || !prefab.TryGetComponent<ReNameMenu>(out _)) return;
        renameDialog = Instantiate(prefab, transform.parent, false).GetComponent<ReNameMenu>();
        renameDialog.transform.SetAsLastSibling();
        renameDialog.gameObject.SetActive(true);
        renameDialog.SetTitle("重命名");
        renameDialog.SetInputText(currentSelect.name);
        if (renameDialog.input != null) renameDialog.input.characterLimit = 40;
        if (renameDialog.activeButton == null || renameDialog.input == null) return;

        string profileId = currentSelect.id;
        var dialog = renameDialog;
        dialog.activeButton.clickEvent ??= new UnityEvent();
        dialog.activeButton.clickEvent.AddListener(() =>
        {
            if (!EvolutionSaveProfiles.Current.Rename(profileId, dialog.input.text)) return;
            dialog.PopMenu();
            Destroy(dialog.gameObject);
            renameDialog = null;
            RefreshPlayerList();
        });
    }

    private void BindButton(PlayerData player)
    {
        var button = player.button;
        var text = button.GetComponentInChildren<TextMeshProUGUI>(true);
        if (text != null) text.text = player.name;
        button.theEvent ??= new UnityEvent();
        button.theEvent.RemoveAllListeners();
        button.theEvent.AddListener(() =>
        {
            currentSelect = player;
            UpdateButtonsSelectionState();
        });
        UISafeAreaAdapter.EnsureTouchTarget(button.HitGraphic);
    }

    private void UpdateButtonsSelectionState()
    {
        foreach (var player in allPlayers)
            if (player.button != null && player.button.HitGraphic != null)
                player.button.HitGraphic.color = player == currentSelect
                    ? new Color(0.8f, 1f, 0.82f) : Color.white;
    }

    protected override void OnDestroy()
    {
        if (renameDialog != null) Destroy(renameDialog.gameObject);
        base.OnDestroy();
    }

        private void ClearDynamicButtons()
    {
        foreach (TheButton button in dynamicallyCreatedButtons)
        {
            if (button == null) continue;
            button.gameObject.SetActive(false);
            Destroy(button.gameObject);
        }
        dynamicallyCreatedButtons.Clear();
    }

        private void CreateButton(PlayerData playerData)
    {
        if (playerData == null || defaultButton == null) return;
        var clone = Instantiate(defaultButton, defaultButton.transform.parent, false);
        dynamicallyCreatedButtons.Add(clone);
        clone.transform.SetSiblingIndex(defaultButton.transform.GetSiblingIndex() + dynamicallyCreatedButtons.Count);
        playerData.button = clone;
        BindButton(playerData);
    }

        private string GetPath(string name)
    {
        string safe = string.IsNullOrWhiteSpace(name) ? defaultName : name.Trim();
        string baseDir = Path.Combine(Application.persistentDataPath, "Players");
        if (!Directory.Exists(baseDir)) Directory.CreateDirectory(baseDir);
        return Path.Combine(baseDir, safe);
    }

        private void NewPlayerData(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return;
        var p = EvolutionSaveProfiles.Current.AddProfile();
        if (p != null)
        {
            EvolutionSaveProfiles.Current.Rename(p.id, name.Trim());
            currentSelect = new PlayerData { id = p.id, name = name.Trim() };
        }
        RefreshPlayerList();
    }

        private void OnPlayerButtonClicked(PlayerData clickedPlayerData)
    {
        if (clickedPlayerData == null) return;
        currentSelect = clickedPlayerData;
        UpdateButtonsSelectionState();
        GameAPP.PlaySound(19);
        Debug.Log($"[PlayerSaveMenu] Selected player: {clickedPlayerData.name}");
    }

        private void RemovePlayerData(string name)
    {
        var target = allPlayers.Find(p => p != null && string.Equals(p.name, name, StringComparison.Ordinal));
        if (target != null && EvolutionSaveProfiles.Current.Remove(target.id))
        {
            currentSelect = null;
            GameAPP.PlaySound(29);
            RefreshPlayerList();
        }
    }

        private void RenamePlayerData(string oldName, string newName)
    {
        if (string.IsNullOrWhiteSpace(oldName) || string.IsNullOrWhiteSpace(newName)) return;
        var target = allPlayers.Find(p => p != null && string.Equals(p.name, oldName, StringComparison.Ordinal));
        if (target != null && EvolutionSaveProfiles.Current.Rename(target.id, newName.Trim()))
        {
            GameAPP.PlaySound(26);
            RefreshPlayerList();
            InGameText.Instance?.ShowText($"已重命名为 {newName.Trim()}", 2f, -400f);
        }
    }

        private void SetupDefaultPlayerButton()
    {
        if (defaultButton == null) return;
        var existing = allPlayers.Find(p => p != null && p.id == EvolutionSaveProfiles.DefaultId);
        if (existing != null)
        {
            existing.button = defaultButton;
            BindButton(existing);
        }
        UpdateButtonsSelectionState();
    }
}
