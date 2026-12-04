using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NewPVZ
{
    public sealed class PlantHealthView : MonoBehaviour
    {
        [SerializeField] private GameObject fillObject;
        [SerializeField] private Image healthFill;
        [SerializeField] private TextMeshProUGUI fillText;
        [SerializeField] private TextMeshProUGUI healthText;

        private int mode = -1;
        private int shownHealth = -1;
        private int shownMaxHealth = -1;

        internal void Follow(Transform anchor, PlantType type)
        {
            if (anchor == null) return;
            PlaceLayer layer = PlantPlacementRules.GetPlaceLayer(type);
            Vector3 pos = anchor.position;
            transform.position = pos;
            Vector3 local = transform.localPosition;
            if (layer == PlaceLayer.Pumpkin)
                local.y -= 0.15f;
            local.z = 0f;
            transform.localPosition = local;
        }

        internal void Hide()
        {
            if (gameObject.activeSelf)
                gameObject.SetActive(false);
        }

        internal void UpdateText(int type, float current, float maximum)
        {
            if (!gameObject.activeSelf)
                gameObject.SetActive(true);

            int cur = Mathf.CeilToInt(Mathf.Max(0f, current));
            int max = Mathf.CeilToInt(Mathf.Max(1f, maximum));
            if (mode == type && shownHealth == cur && shownMaxHealth == max)
                return;

            mode = type;
            shownHealth = cur;
            shownMaxHealth = max;

            if (type == 2)
            {
                if (fillObject != null) fillObject.SetActive(true);
                if (healthText != null) healthText.gameObject.SetActive(false);
                if (healthFill != null) healthFill.fillAmount = Mathf.Clamp01(current / Mathf.Max(1f, maximum));
                if (fillText != null) fillText.SetText("{0}/{1}", cur, max);
            }
            else
            {
                if (fillObject != null) fillObject.SetActive(false);
                if (healthText != null)
                {
                    healthText.gameObject.SetActive(true);
                    healthText.SetText("{0}", cur);
                }
            }
        }
    }
}
