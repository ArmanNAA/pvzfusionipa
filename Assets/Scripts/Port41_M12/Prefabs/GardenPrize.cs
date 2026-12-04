using System;
using System.Collections.Generic;
using UnityEngine;
using PlantType = MixData.PlantType;

namespace ZenGarden
{
    public class GardenPrize : MonoBehaviour, IClickable
    {
        public PlantType plantType = (PlantType)(-1);
        private float existTime;
        private bool collected;

        public int Priority => 5;

        private void Awake()
        {
            GameAPP.PlaySound(30, 0.5f, 1.0f);
        }

        private void Update()
        {
            if (GameAPP.theGameStatus != 0) return;
            existTime += Time.deltaTime;
            if (existTime >= 15f)
            {
                Destroy(gameObject);
            }
        }

        public bool OnClick(Mouse mouse)
        {
            Active();
            return true;
        }

        public void Active()
        {
            if (collected) return;
            var data = GardenUI.Data;
            if (data == null)
            {
                Destroy(gameObject);
                return;
            }

            PlantType chosen = plantType;
            if ((int)chosen < 0)
            {
                var candidates = new List<PlantType>();
                foreach (PlantType pt in Enum.GetValues(typeof(PlantType)))
                {
                    if ((int)pt >= 0 && Lawnf.IsBasicPlant((int)pt) && !TypeMgr.IsPot(pt))
                        candidates.Add(pt);
                }
                chosen = candidates.Count > 0
                    ? candidates[UnityEngine.Random.Range(0, candidates.Count)]
                    : PlantType.Peashooter;
            }

            if (data.TryAddPlantData(out var created, chosen))
            {
                collected = true;
                data.Save("GardenPrize");
                GameAPP.PlaySound(30, 0.6f, 1.0f);
                CreateParticle.SetParticle(11, transform.position, 5);
                InGameText.Instance?.ShowText($"你为你的花园找到了一株植物：{Lawnf.GetName((int)created.thePlantType)}", 3f, -400f);
                Destroy(gameObject);
            }
            else
            {
                GameAPP.PlaySound(26, 0.5f, 1.0f);
                InGameText.Instance?.ShowText("花园放不下更多的植物了", 3f, -400f);
            }
        }
    }
}
