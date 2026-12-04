using System.Linq;
using UnityEngine;

public class SnowMap : MonoBehaviour
{
    public static SnowMap Instance;
    public static bool baofengxue;
    public ParticleSystem particle;
    public bool bigSnow;

    public Board Board { get; private set; }

    public void Bind(Board board)
    {
        Board = board;
    }

    private void Awake()
    {
        Instance = this;
        Board = global::Board.Instance;
    }

    private void OnDestroy()
    {
        if (Instance != this) return;
        Instance = null;
        baofengxue = false;
    }

    private void Update()
    {
        if (particle == null || Board == null || Board.SceneLayout == null) return;
        if (EvolutionSnowSystem.IsSnowEnvironmentActive)
        {
            if (!particle.isPlaying) particle.Play();
        }
        else if (particle.isPlaying)
            particle.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    public static void BigSnow()
    {
        baofengxue = true;
        EvolutionModeDirector.SetSnowEnvironmentActive(true);
        if (Instance != null)
        {
            Instance.bigSnow = true;
            Instance.Freeze();
        }
        GameAPP.PlaySound(70);
    }

    public static void QuickSnow() => EvolutionSnowSystem.Tick(5f);

    private void Freeze()
    {
        var b = Board != null ? Board : global::Board.Instance;
        if (b == null) return;

        foreach (Plant plant in Lawnf.GetAllPlants(b))
        {
            if (plant == null || plant.thePlantHealth <= 0) continue;
            switch (plant)
            {
                case WaterSwordshroom sword:
                    sword.InfluenceByBigsnow();
                    break;
                case WaterShieldshroom shield:
                    shield.InfluenceByBigsnow();
                    break;
                case WaterLichen lichen:
                    lichen.InfluenceByBigsnow();
                    break;
                case TumbleWater tumble:
                    tumble.InfluenceByBigsnow();
                    break;
            }
        }

        for (int r = 0; r < b.roadNum; r++)
        {
            foreach (var plant in Lawnf.GetPlantsByRow(r)
                .Where(p => p != null && p.board == b).OrderByDescending(p => p.thePlantColumn))
            {
                if (FreezedPlant.FreezePlant(plant) != null) break;
            }
        }
    }
}
