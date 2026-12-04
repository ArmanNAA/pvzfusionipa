using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

public class AlmanacMgr : MonoBehaviour
{
	[Serializable]
	public class PlantInfo
	{
		public string name;

		public string introduce;

		public string info;

		public string cost;

		public int seedType;
	}

	[Serializable]
	public class PlantData
	{
		public List<PlantInfo> plants = new List<PlantInfo>();
	}

	public int theSeedType;

	private GameObject plantName;

	private GameObject info;

	private GameObject cost;

	private void Awake()
	{
		plantName = base.transform.Find("Name").gameObject;
		info = base.transform.Find("Info").gameObject;
		cost = base.transform.Find("Cost").gameObject;
	}

	private void Start()
	{
		InitNameAndInfoFromJson();
	}

	private static Dictionary<int, PlantInfo> mainEntries;
	private static Dictionary<int, PlantInfo> evolutionEntries;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetTextCache()
	{
		mainEntries = null;
		evolutionEntries = null;
	}

	internal static void BeginVisit()
	{
		mainEntries = null;
	}

	private static Dictionary<int, PlantInfo> ParseEntries(string json)
	{
		var entries = new Dictionary<int, PlantInfo>();
		if (!string.IsNullOrWhiteSpace(json))
		{
			PlantData data = JsonUtility.FromJson<PlantData>(json);
			if (data?.plants != null)
			{
				foreach (PlantInfo entry in data.plants)
				{
					if (entry != null && !entries.ContainsKey(entry.seedType))
					{
						entries.Add(entry.seedType, entry);
					}
				}
			}
		}
		return entries;
	}

	private static Dictionary<int, PlantInfo> LoadMainEntries()
	{
		string overridePath = Path.Combine(Application.dataPath, "LawnStrings.json");
		if (File.Exists(overridePath))
		{
			try
			{
				return ParseEntries(File.ReadAllText(overridePath));
			}
			catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is ArgumentException)
			{
				Debug.LogWarning($"Unable to load the LawnStrings override: {error.Message}");
			}
		}
		return ParseEntries(Resources.Load<TextAsset>("LawnStrings")?.text);
	}

	public static bool TryGetPlantInfo(int seedType, out PlantInfo entry)
	{
		if (EnglishLocalizationManager.TryGetPlant(seedType, out entry))
		{
			return true;
		}
		mainEntries ??= LoadMainEntries();
		if (mainEntries.TryGetValue(seedType, out entry))
		{
			return true;
		}
		if (evolutionEntries == null)
		{
			evolutionEntries = ParseEntries(Resources.Load<TextAsset>("Port41Data/LawnStrings_Port41")?.text);
		}
		return evolutionEntries.TryGetValue(seedType, out entry);
	}

	public static bool TryGetLatestPlantInfo(int seedType, out PlantInfo entry)
	{
		if (EnglishLocalizationManager.TryGetPlant(seedType, out entry))
		{
			return true;
		}
		evolutionEntries ??= ParseEntries(Resources.Load<TextAsset>("Port41Data/LawnStrings_Port41")?.text);
		if (evolutionEntries.TryGetValue(seedType, out entry))
		{
			return true;
		}
		return TryGetPlantInfo(seedType, out entry);
	}

	public static string GetPlantName(int seedType)
	{
		return TryGetPlantInfo(seedType, out PlantInfo entry) && !string.IsNullOrEmpty(entry.name)
			? entry.name : $"ID {seedType}";
	}

	public static string GetLatestPlantName(int seedType)
	{
		return TryGetLatestPlantInfo(seedType, out PlantInfo entry) && !string.IsNullOrEmpty(entry.name)
			? entry.name : $"ID {seedType}";
	}

	private static readonly Regex RecipeHeading =
		new Regex(@"(?:^|\n)(?:[ \t]|<[^>]+>)*(?:融合父株|融合配方|转换配方|合成配方|配方|融合公式|合成公式|融合方式|Fusion Parents|Fusion Recipe|Recipe|Formula)(?:[ \t]|<[^>]+>)*[:：]", RegexOptions.IgnoreCase);

	public static string GetDisplayDescription(PlantInfo entry)
		=> BuildDisplayDescription(entry, GetPlantName);

	public static string GetLatestDisplayDescription(PlantInfo entry)
		=> BuildDisplayDescription(entry, GetLatestPlantName);

	private static string BuildDisplayDescription(PlantInfo entry, Func<int, string> resolveName)
	{
		string description = (entry.info ?? "") + "\n\n" + (entry.introduce ?? "");
		if (!RecipeHeading.IsMatch(entry.info ?? "") && MixData.data.TryGetParents(entry.seedType, out int a, out int b))
		{
			string label = EnglishLocalizationManager.Enabled ? "Fusion Parents: " : "融合父株：";
			string parents = label + resolveName(a) + " + " + resolveName(b);
			description = string.IsNullOrWhiteSpace(description) ? parents : description.TrimEnd() + "\n\n" + parents;
		}
		return description;
	}

	private void InitNameAndInfoFromJson()
	{
		if (!TryGetLatestPlantInfo(theSeedType, out PlantInfo entry))
		{
			return;
		}
		info.GetComponent<TextMeshPro>().text = GetLatestDisplayDescription(entry);
		plantName.GetComponent<TextMeshPro>().text = entry.name;
		plantName.transform.GetChild(0).GetComponent<TextMeshPro>().text = entry.name;
		cost.GetComponent<TextMeshPro>().text = entry.cost;
	}
}
