using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using PlaceRule;
using UnityEngine;

[Serializable]
public class BoardGrid : ISerializationCallbackReceiver
{
    public int theColumn;
    public int theRow;
    public int lightLevel;
    public int waterLevel;
    public int potNum;
    public int lilyNum;
    public int graveNum;
    public int pitNum;
    public float waterBoxY;
    public float waterBoxYDeviation;
    public float iceRoadTime;
    public float waterYOffset;
    public bool existTreasure;
    public bool lavaWater;
    public BoxType boxType;
    public List<JigsawType> jigsaws = new List<JigsawType>();

    [SerializeField]
    private List<Plant> plantList = new List<Plant>();

    private Dictionary<Layer, List<Plant>> plantsByLayer;
    private ReadOnlyCollection<Plant> plantListView;
    private Dictionary<Layer, IReadOnlyList<Plant>> plantsByLayerRo;
    private ReadOnlyDictionary<Layer, IReadOnlyList<Plant>> plantsByLayerView;

    public object Corner { get; set; }
    public int WaterLevel => waterLevel;

    public IReadOnlyList<Plant> plants
    {
        get
        {
            if (plantListView == null)
            {
                plantListView = plantList.AsReadOnly();
            }
            return plantListView;
        }
    }

    public IReadOnlyDictionary<Layer, IReadOnlyList<Plant>> PlantsByLayer
    {
        get
        {
            EnsurePlantLayers();
            return plantsByLayerView;
        }
    }

    public BoardGrid(int column, int row)
    {
        theColumn = column;
        theRow = row;
        waterBoxYDeviation = UnityEngine.Random.Range(-0.04f, 0.04f);
        EnsurePlantLayers();
    }

    public bool AddPlant(Plant plant)
    {
        if (plant == null)
        {
            return false;
        }
        if (plantList.Contains(plant))
        {
            return false;
        }
        EnsurePlantLayers();
        plantList.Add(plant);
        Layer layer = PlaceManager.GetLayer(plant);
        plantsByLayer[layer].Add(plant);
        return true;
    }

    public bool RemovePlant(Plant plant)
    {
        if (plant == null)
        {
            return false;
        }
        bool removed = plantList.Remove(plant);
        if (plantsByLayer != null)
        {
            foreach (var kv in plantsByLayer)
            {
                kv.Value.Remove(plant);
            }
        }
        return removed;
    }

    public void ClearPlants()
    {
        plantList.Clear();
        if (plantsByLayer != null)
        {
            foreach (var kv in plantsByLayer)
            {
                kv.Value.Clear();
            }
        }
    }

    public IReadOnlyList<Plant> GetPlantsOnLayer(Layer plantLayer)
    {
        EnsurePlantLayers();
        return plantsByLayerRo[plantLayer];
    }

    public bool HasPlantOnLayer(Layer plantLayer)
    {
        IReadOnlyList<Plant> list = GetPlantsOnLayer(plantLayer);
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] != null)
            {
                return true;
            }
        }
        return false;
    }

    private void EnsurePlantLayers()
    {
        if (plantsByLayer != null)
        {
            return;
        }
        plantsByLayer = new Dictionary<Layer, List<Plant>>();
        plantsByLayerRo = new Dictionary<Layer, IReadOnlyList<Plant>>();
        foreach (Layer layer in Enum.GetValues(typeof(Layer)))
        {
            var list = new List<Plant>();
            plantsByLayer[layer] = list;
            plantsByLayerRo[layer] = list.AsReadOnly();
        }
        plantsByLayerView = new ReadOnlyDictionary<Layer, IReadOnlyList<Plant>>(plantsByLayerRo);

        for (int i = 0; i < plantList.Count; i++)
        {
            Plant p = plantList[i];
            if (p != null)
            {
                Layer layer = PlaceManager.GetLayer(p.thePlantType);
                plantsByLayer[layer].Add(p);
            }
        }
    }

    public void OnBeforeSerialize() { }

    public void OnAfterDeserialize()
    {
        if (jigsaws == null) jigsaws = new List<JigsawType>();
        if (plantList == null) plantList = new List<Plant>();
        plantsByLayer = null;
        plantListView = null;
        plantsByLayerRo = null;
        plantsByLayerView = null;
    }
}
