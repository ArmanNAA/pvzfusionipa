using System;
using System.Collections.Generic;
using UnityEngine;

namespace NewPVZ
{
    [CreateAssetMenu(fileName = "PlantFusionRecipes", menuName = "配置文件/植物融合配方")]
    public sealed class PlantFusionRecipes : ScriptableObject
    {
        [Serializable]
        public struct Recipe
        {
            [Tooltip("手上的植物")]
            public PlantType incoming;
            [Tooltip("格内被替换的植物")]
            public PlantType existing;
            public PlantType result;
            [Tooltip("勾选后，手中植物和格内植物可以互换")]
            public bool unordered;

            internal PlantType basePlant => incoming;
            internal PlantType targetPlant => existing;

            internal bool UsesMaterial(PlantType plant) => incoming == plant || existing == plant;
        }

        public List<Recipe> recipes = new List<Recipe>();
    }
}
