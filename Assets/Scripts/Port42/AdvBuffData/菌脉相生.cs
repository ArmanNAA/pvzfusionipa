using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using PlantType = MixData.PlantType;

namespace AdvBuffData
{
    public class 菌脉相生 : BaseBuff<AdvBuff>
    {
        private readonly HashSet<Plant> affectedPlants = new HashSet<Plant>();
        private static HashSet<PlantType> _fumePlantTypes;

        public override AdvBuff BuffType => (AdvBuff)1025;

        public override void OnBoardStart(Board board)
        {
            OnSelect(board);
        }

        public override void OnSelect(Board board)
        {
            ListenWithData(GameEvent.OnPlantShoot, OnPlantShoot);
        }

        private void OnPlantShoot(object obj)
        {
            if (obj is Plant plant && !(plant is UltimateFume))
            {
                OnPlantAttack(plant);
            }
        }

        public static void OnPlantAttack(Plant plant)
        {
            if (plant == null || !Lawnf.TravelAdvanced((AdvBuff)1025) || !IsFumePlant(plant.thePlantType))
            {
                return;
            }

            if (TravelMgr.AdvBuffData != null
                && TravelMgr.AdvBuffData.TryGetValue((AdvBuff)1025, out BaseBuff<AdvBuff> buff)
                && buff is 菌脉相生 instance)
            {
                instance.GiveBuff(plant);
            }
        }

        private static bool IsFumePlant(int plantType)
        {
            if (_fumePlantTypes == null)
            {
                var set = new HashSet<PlantType> { PlantType.FumeShroom };
                List<PlantType> mixables = PlantMixTreeManager.GetAllMixablePlants(PlantType.FumeShroom);
                if (mixables != null)
                {
                    for (int i = 0; i < mixables.Count; i++)
                    {
                        set.Add(mixables[i]);
                    }
                }
                _fumePlantTypes = set;
            }

            return _fumePlantTypes.Contains((PlantType)plantType);
        }

        private async void GiveBuff(Plant source)
        {
            Board board = Board.Instance;
            CancellationToken token = GetRuntimeToken(board);
            List<Plant> plants = Lawnf.GetPlants(source.thePlantType, board);
            var newlyAffected = new List<Plant>(plants.Count);

            for (int i = 0; i < plants.Count; i++)
            {
                Plant p = plants[i];
                if (p != null)
                {
                    affectedPlants.Add(p);
                    newlyAffected.Add(p);
                    p.ModifyDamage(PlantDamageAdder.菌脉相生, 0.02f, true, null);
                }
            }

            try
            {
                await UniTask.Delay(10000, cancellationToken: token);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            for (int i = 0; i < newlyAffected.Count; i++)
            {
                Plant p = newlyAffected[i];
                if (p != null)
                {
                    p.ModifyDamage(PlantDamageAdder.菌脉相生, -0.02f, true, null);
                }
            }
        }

        public override void EndRuntime()
        {
            base.EndRuntime();
            foreach (Plant p in affectedPlants)
            {
                if (p != null)
                {
                    p.ModifyDamage(PlantDamageAdder.菌脉相生, 0f, false, null);
                }
            }
            affectedPlants.Clear();
        }
    }
}
