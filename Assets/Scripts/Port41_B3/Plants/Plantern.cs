using UnityEngine;

public class Plantern : Plant
{
    protected GameObject lanternLight;
    protected Vector3 lightPos;

    private float _pulseTimer = 5f;
    private GridSystem lightGrid;
    private Vector2Int lightCell;
    private BoardGrid lightCenter;

    private bool IsBasePlantern => thePlantType == (int)MixData.PlantType.Plantern;

    protected override void Start()
    {
        base.Start();
        Transform lightTr = transform.Find("Light");
        if (lightTr != null)
        {
            lanternLight = lightTr.gameObject;
            lightPos = lightTr.position;
        }

        if (IsBasePlantern)
        {
            GameAPP.PlaySound(85, 0.5f, 1f);
            GetLight();
            RefreshBoardLight();
        }
    }

    public GameObject GetLight()
    {
        if (lanternLight == null)
        {
            Transform lightTr = transform.Find("Light") ?? transform.Find("light");
            if (lightTr != null)
            {
                lanternLight = lightTr.gameObject;
                lightPos = lightTr.position;
            }
        }
        if (lanternLight != null) lanternLight.SetActive(true);
        if (!IsBasePlantern && board != null) board.AddLightLevel(thePlantColumn, thePlantRow, 1);
        return lanternLight;
    }

    protected override void Update()
    {
        base.Update();
        if (IsBasePlantern)
        {
            if (thePlantHealth > 0)
            {
                RefreshBoardLight();
                if (lanternLight != null)
                {
                    lightPos = transform.position + Vector3.up * 0.5f;
                    lanternLight.transform.position = lightPos;
                }
            }
            return;
        }

        if (GameAPP.theGameStatus != 0)
        {
            return;
        }
        _pulseTimer -= Time.deltaTime;
        if (_pulseTimer <= 0f)
        {
            _pulseTimer = 5f;
            if (board != null && board.plantArray != null)
            {
                foreach (GameObject pGo in board.plantArray)
                {
                    if (pGo != null && pGo.TryGetComponent<LanternPumpkin>(out var lp))
                    {
                        if (Mathf.Abs(lp.thePlantColumn - thePlantColumn) <= 1 && Mathf.Abs(lp.thePlantRow - thePlantRow) <= 1)
                        {
                            lp.Recover(50);
                        }
                    }
                }
            }
        }
    }

    public override void Die(int reason = 0)
    {
        RemoveBoardLight();
        base.Die(reason);
    }

    private void OnDisable()
    {
        RemoveBoardLight();
    }

    private void RefreshBoardLight()
    {
        GridSystem currentGrid = board != null ? board.gridSystem ?? board.EnsureGridSystem() : null;
        Vector2Int cell = new Vector2Int(thePlantColumn, thePlantRow);
        BoardGrid center = currentGrid?.GetGrid(cell.x, cell.y);
        if (center == lightCenter) return;

        RemoveBoardLight();
        if (center == null) return;
        lightGrid = currentGrid;
        lightCell = cell;
        lightCenter = center;
        AdjustLight(1);
    }

    private void RemoveBoardLight()
    {
        if (lightCenter != null && lightGrid.GetGrid(lightCell.x, lightCell.y) == lightCenter)
            AdjustLight(-1);
        lightGrid = null;
        lightCenter = null;
    }

    private void AdjustLight(int amount)
    {
        for (int column = lightCell.x - 1; column <= lightCell.x + 1; column++)
        {
            for (int row = lightCell.y - 1; row <= lightCell.y + 1; row++)
            {
                BoardGrid cell = lightGrid.GetGrid(column, row);
                if (cell != null) cell.lightLevel += amount;
            }
        }
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        if (IsBasePlantern)
        {
            RemoveBoardLight();
            return;
        }
        EventManager.RemoveOwner(this);
        EvolutionFogSystem.UnregisterLightPlant(this);
        if (board != null)
            AoeDamage.SmallBomb(transform.position, 2.0f, LayerMask.GetMask("Zombie"), thePlantRow, Port41ContentBootstrap.GetPlantAttackDamage(this, 300), thePlantType);
    }
}
