using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NewPVZ
{
    public sealed class FusionRecipeDisplay : MonoBehaviour, IPointerEnterHandler, IEventSystemHandler, IPointerExitHandler
    {
        private InGameUI owner;
        internal IReadOnlyList<PlantFusionRecipes.Recipe> Routes { get; private set; }

        internal PlantFusionRecipes.Recipe Recipe =>
            Routes != null && Routes.Count > 0 ? Routes[0] : default;

        internal void Show(InGameUI owner, IReadOnlyList<PlantFusionRecipes.Recipe> routes)
        {
            this.owner = owner;
            Routes = routes;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            owner?.ShowFusionDetails(this, eventData);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            owner?.HideFusionDetails(this);
        }

        internal static string GetPlantName(PlantType plant)
        {
            if (EntityManager.Instance != null &&
                EntityManager.Instance.plantDatas != null &&
                EntityManager.Instance.plantDatas.TryGetValue(plant, out PlantDataAsset data) &&
                data != null &&
                !string.IsNullOrEmpty(data.displayName))
            {
                return data.displayName;
            }
            return plant.ToString();
        }

        internal static string GetMaterials(PlantFusionRecipes.Recipe recipe)
        {
            return GetPlantName(recipe.incoming) + (recipe.unordered ? " + " : " → ") + GetPlantName(recipe.existing);
        }
    }
}
