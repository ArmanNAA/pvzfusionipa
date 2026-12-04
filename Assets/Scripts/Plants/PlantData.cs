using UnityEngine;

public class PlantData : MonoBehaviour
{
	public struct PlantData_
	{
		public float attackInterval;

		public float produceInterval;

		public float attackDamage;

		public float plantHealth;

		public float coolDownTime;

		public float cardPrice;
	}

	public static PlantData_[] plantData = new PlantData_[8192];

	public static void InitPlantData()
	{
		if (plantData.Length < 8192)
		{
			System.Array.Resize(ref plantData, 8192);
		}
		PlantDataAsset[] assets = Resources.LoadAll<PlantDataAsset>("data/plants");
		if (assets != null)
		{
			for (int i = 0; i < assets.Length; i++)
			{
				PlantDataAsset asset = assets[i];
				if (asset == null || !asset.HasStats) continue;
				int id = asset.PlantTypeId;
				if (id >= 0 && id < plantData.Length)
				{
					plantData[id] = asset.CreateRuntimeData();
				}
			}
		}
		plantData[0] = new PlantData_
		{
			attackInterval = 1.5f,
			produceInterval = 0f,
			attackDamage = 20f,
			plantHealth = 300f,
			coolDownTime = 7.5f,
			cardPrice = 100f
		};
		plantData[1] = new PlantData_
		{
			attackInterval = 0f,
			produceInterval = 25f,
			attackDamage = 0f,
			plantHealth = 300f,
			coolDownTime = 7.5f,
			cardPrice = 50f
		};
		plantData[2] = new PlantData_
		{
			attackInterval = 0f,
			produceInterval = 0f,
			attackDamage = 0f,
			plantHealth = 300f,
			coolDownTime = 50f,
			cardPrice = 150f
		};
		plantData[3] = new PlantData_
		{
			attackInterval = 0f,
			produceInterval = 0f,
			attackDamage = 0f,
			plantHealth = 4000f,
			coolDownTime = 30f,
			cardPrice = 50f
		};
		plantData[4] = new PlantData_
		{
			attackInterval = 0f,
			produceInterval = 0f,
			attackDamage = 0f,
			plantHealth = 300f,
			coolDownTime = 30f,
			cardPrice = 25f
		};
		Port41ContentBootstrap.ApplyManifestPlantData();
	}
}
