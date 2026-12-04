using System;
using System.Collections.Generic;
using UnityEngine;

public static class EvolutionZombieIndex
{
	[Serializable]
	public sealed class ZombieInfo
	{
		public int theZombieType;
		public string name, introduce, info;
	}

	[Serializable]
	public sealed class DetailInfo
	{
		public string type, title, text;
	}

	[Serializable]
	private sealed class ZombieFile { public List<ZombieInfo> zombies; }

	[Serializable]
	private sealed class DetailFile { public List<DetailInfo> details; }

	private static Dictionary<int, ZombieInfo> zombieEntries;
	private static List<DetailInfo> details;
	private static Dictionary<string, DetailInfo> detailsByTitle;
	private static Sprite genericZombieIcon;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetCache()
	{
		zombieEntries = null;
		details = null;
		detailsByTitle = null;
		genericZombieIcon = null;
	}

	private static void LoadZombies()
	{
		if (zombieEntries != null) return;
		var file = Resources.Load<TextAsset>("Port41Data/ZombieStrings_Port41");
		var rows = file != null ? JsonUtility.FromJson<ZombieFile>(file.text)?.zombies : null;
		zombieEntries = new Dictionary<int, ZombieInfo>();
		if (rows == null) return;
		foreach (var row in rows)
			if (row != null && row.theZombieType >= 0 && !zombieEntries.ContainsKey(row.theZombieType))
				zombieEntries.Add(row.theZombieType, row);
	}

	private static void LoadDetails()
	{
		if (details != null) return;
		var file = Resources.Load<TextAsset>("Port41Data/DetailStrings_Port41");
		var rows = file != null ? JsonUtility.FromJson<DetailFile>(file.text)?.details : null;
		details = new List<DetailInfo>();
		detailsByTitle = new Dictionary<string, DetailInfo>(StringComparer.Ordinal);
		if (rows == null) return;
		foreach (var row in rows)
		{
			if (row == null || string.IsNullOrEmpty(row.title) || detailsByTitle.ContainsKey(row.title)) continue;
			if (EnglishLocalizationManager.TryGetDetailText(row.title, out string enText) && !string.IsNullOrEmpty(enText))
			{
				row.text = enText;
			}
			details.Add(row);
			detailsByTitle.Add(row.title, row);
		}
	}

	public static bool TryGetZombie(int id, out ZombieInfo zombie)
	{
		if (EnglishLocalizationManager.TryGetZombie(id, out zombie))
		{
			return true;
		}
		LoadZombies();
		return zombieEntries.TryGetValue(id, out zombie);
	}

	public static bool TryGetDetail(string title, out DetailInfo detail)
	{
		LoadDetails();
		detail = null;
		return title != null && detailsByTitle.TryGetValue(title, out detail);
	}

	public static List<int> GetRegisteredIds() => GameAPP.zombiePrefab.GetRegisteredIds();

	private static List<int> ListEntries(int tab)
	{
		if (tab == 0) return GetRegisteredIds();
		if (tab == 1)
		{
			LoadZombies();
			var ids = new List<int>(zombieEntries.Keys);
			ids.Sort();
			return ids;
		}
		LoadDetails();
		var detailIds = new List<int>(details.Count);
		// Negative keys belong to the mechanism tab; all registered game IDs are nonnegative.
		for (int i = 0; i < details.Count; i++) detailIds.Add(~i);
		return detailIds;
	}

	private static string GetLabel(int id)
	{
		if (id < 0) return details[~id].title;
		return TryGetZombie(id, out var zombie) && !string.IsNullOrEmpty(zombie.name)
			? zombie.name : $"僵尸 {id}";
	}

	public static Sprite GetThumbnail(int id) => ResolvePortrait(id, out _);

	public static Sprite GetPortrait(int id) => ResolvePortrait(id, out _);

	private static Sprite ResolvePortrait(int id, out bool usesGenericIcon)
	{
		usesGenericIcon = false;
		if (id < 0) return null;
		Sprite portrait = ZombiePreview.FindPortrait(GameAPP.preZombiePrefab[id])?.sprite;
		if (portrait != null) return portrait;

		GameObject battlePrefab = GameAPP.zombiePrefab[id];
		if (battlePrefab == null) return null;
		portrait = ZombiePreview.FindPortrait(battlePrefab)?.sprite;
		if (portrait != null) return portrait;

		if (genericZombieIcon == null) genericZombieIcon = Resources.Load<Sprite>("image/brain");
		usesGenericIcon = genericZombieIcon != null;
		return genericZombieIcon;
	}

	public static EvolutionCardPanel Open(Transform owner)
	{
		EvolutionCardPanel panel = null;
		panel = EvolutionCardPanel.Open(owner, "僵尸与玩法图鉴", new[] { "已登记僵尸", "全部僵尸词条", "玩法与机制" },
			ListEntries, GetLabel, id =>
			{
				if (id < 0)
				{
					var detail = details[~id];
					panel.ShowDetail(detail.title, detail.text, null);
					return;
				}
				string body = TryGetZombie(id, out var zombie)
					? string.Join("\n\n", new[] { zombie.info, zombie.introduce }).Trim()
					: "该僵尸的说明尚未登记。";
				Sprite portrait = ResolvePortrait(id, out bool usesGenericIcon);
				if (usesGenericIcon)
					body = "通用僵尸图标\n\n" + body;
				panel.ShowDetail(GetLabel(id), body, portrait);
			}, GetThumbnail, "暂无可显示的词条", searchAliases: M13AlmanacBrowser.ZombieSearchAliases);
		return panel;
	}
}
