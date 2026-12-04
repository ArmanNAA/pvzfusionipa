using UnityEngine;
using UnityEngine.Rendering;

public class StagePlant : MonoBehaviour
{
	private const float originalCellWidth = 80f;
	private const float originalSpriteScale = 4f;
	private const float originalBeamCenterHeight = 270f;

	private static readonly Color32[] spotlightColors = new Color32[]
	{
		new Color32(250, 250, 160, 255),
		new Color32(114, 234, 250, 255),
		new Color32(216, 126, 202, 255),
		new Color32(90, 110, 140, 255),
		new Color32(240, 90, 130, 255),
	};

	public Plant plant;

	private Transform spotlight;
	private SpriteRenderer beam;
	private SpriteRenderer glow;
	private SortingGroup plantSorting;
	private int spotlightRow;
	private int colorIndex = -1;
	private float elapsed;

	private void Awake()
	{
		TryGetComponent(out plant);
	}

	private void Start()
	{
		if (plant == null || plant.shadow == null)
		{
			return;
		}

		Sprite beamSprite = Resources.Load<Sprite>("particle/StageSpotlightBeam");
		Sprite glowSprite = Resources.Load<Sprite>("particle/StageSpotlightGlow");
		Material mat = Resources.Load<Material>("particle/StageSpotlight");
		if (beamSprite == null || glowSprite == null || mat == null)
		{
			return;
		}

		plant.TryGetComponent(out plantSorting);

		GameObject root = new GameObject("Spotlight");
		spotlight = root.transform;
		Transform parent = plant.board != null ? plant.board.transform : transform;
		spotlight.SetParent(parent, false);

		float cellWidth = Mathf.Abs(Lawnf.GetBoxXFromColumn(1) - Lawnf.GetBoxXFromColumn(0));
		float pixelSize = cellWidth / originalCellWidth;

		glow = CreateSprite(glowSprite, mat, pixelSize, 0f);
		beam = CreateSprite(beamSprite, mat, pixelSize, originalBeamCenterHeight);

		plant.ModifySpeed((PlantSpeedAdder)8, 0.5f);

		float shootBonus = 0f;
		var damageAdders = plant.GetExtraState().damageAdders;
		if (damageAdders != null && damageAdders.TryGetValue((int)PlantDamageAdder.Shooting, out float val))
		{
			shootBonus = val;
		}
		plant.ModifyDamage(PlantDamageAdder.StagePlant, 0.5f + shootBonus * 0.5f);
	}

	public void Die()
	{
		enabled = false;
		Destroy(this);
		if (plant != null)
		{
			plant.ModifySpeed((PlantSpeedAdder)8, 0f);
			plant.ModifyDamage(PlantDamageAdder.StagePlant, 0f);
		}
	}

	private SpriteRenderer CreateSprite(Sprite sprite, Material material, float pixelSize, float centerHeight)
	{
		GameObject go = new GameObject(sprite.name);
		SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
		go.transform.SetParent(spotlight, false);
		go.transform.localPosition = new Vector3(0f, centerHeight * pixelSize, 0f);
		float scale = pixelSize * sprite.pixelsPerUnit / originalSpriteScale;
		go.transform.localScale = new Vector3(scale, scale, 1f);
		sr.sprite = sprite;
		sr.sharedMaterial = material;
		return sr;
	}

	private void LateUpdate()
	{
		if (plant == null || plant.shadow == null || plant.thePlantHealth <= 0)
		{
			Die();
			return;
		}
		if (spotlight == null)
		{
			return;
		}

		spotlight.position = plant.shadow.transform.position;

		int row = plant.thePlantRow;
		if (spotlightRow != row)
		{
			spotlightRow = row;
			int visualRow = plant.board != null ? plant.board.VisualRow(row) : Mathf.Clamp(row, 0, 5);
			if (glow != null) glow.sortingLayerName = $"plant{visualRow}";
			if (beam != null) beam.sortingLayerName = $"particle{visualRow}";
		}

		if (plantSorting != null && glow != null)
		{
			glow.sortingLayerID = plantSorting.sortingLayerID;
			glow.sortingOrder = plantSorting.sortingOrder - 1;
		}

		if (GameAPP.theGameStatus == 0)
		{
			elapsed += Time.deltaTime;
		}

		int nextColor = elapsed >= 7f
			? (int)((long)(elapsed * 7f) % spotlightColors.Length)
			: 0;
		if (nextColor != colorIndex)
		{
			colorIndex = nextColor;
			Color c = spotlightColors[colorIndex];
			if (glow != null) glow.color = c;
			if (beam != null) beam.color = c;
		}
	}

	private void OnEnable()
	{
		if (spotlight != null)
		{
			spotlight.gameObject.SetActive(true);
		}
	}

	private void OnDisable()
	{
		if (spotlight != null)
		{
			spotlight.gameObject.SetActive(false);
		}
	}

	private void OnDestroy()
	{
		if (spotlight != null)
		{
			Destroy(spotlight.gameObject);
		}
	}
}
