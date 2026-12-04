using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.Pool;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using SortingGroup = UnityEngine.Rendering.SortingGroup;
using SkeletonRenderer = Spine.Unity.SkeletonRenderer;
using PlantType = MixData.PlantType;
using Towards = Corner.Towards;
using BulletType = CreateBullet.BulletType;
using Layer = PlaceRule.Layer;
using BoardTag = Board.BoardTag;
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.OnLine;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using AdvBuffData;
using UI;
using TaskType = TreasureTask.TaskType;
using Command = MultipleChoiceMenu3.Command;
using Option = MultipleChoiceMenu3.Option;
using ItemGainEffect = TravelRogueManager.ItemGainEffect;
using System.IO;
using System.Text.RegularExpressions;

namespace GameLevel.Abyss
{
    [Serializable]
    public class AbyssData
    {
        private const int CountPerRow = 32;
        public int arrivedLevel;
        public int woodenTicket;
        public int silverTicket;
        public int goldTicket;
        public int diamondTicket;
        public List<PlantType> currentPlants = new List<PlantType>();
        public List<ZombieType> zombies = new List<ZombieType>();
        public List<PlantType> meetPlants = new List<PlantType>();
        public List<ZombieBuff> zombieBuffs = new List<ZombieBuff>();
        public List<ReinforceData> reinforceDatas = new List<ReinforceData>();
        public int RemainingCapacity => Math.Max(0, StorageSize - (currentPlants != null ? currentPlants.Count : 0));
        public int StorageSize => Mathf.Max(1, (arrivedLevel - 1) / 5 + 2) * CountPerRow;

        public AbyssData()
        {
            arrivedLevel = 1;
            currentPlants = new List<PlantType>();
            zombies = new List<ZombieType>();
            meetPlants = new List<PlantType>();
            zombieBuffs = new List<ZombieBuff>();
            reinforceDatas = new List<ReinforceData>();
            var starter = new List<PlantType>();
            for (int i = 0; i < 5; i++)
            {
                starter.Add((PlantType)1);
                starter.Add((PlantType)0);
                starter.Add((PlantType)3);
            }
            AddPlants(starter);
        }
        public void AddPlant(PlantType plantType)
        {
            if (currentPlants == null) currentPlants = new List<PlantType>();
            if (meetPlants == null) meetPlants = new List<PlantType>();
            currentPlants.Add(plantType);
            meetPlants.TryAddUnique(plantType);
            currentPlants = currentPlants.OrderBy(p => p).ToList();
        }
        public void AddPlants(List<PlantType> plants)
        {
            if (plants == null) return;
            if (currentPlants == null) currentPlants = new List<PlantType>();
            if (meetPlants == null) meetPlants = new List<PlantType>();
            foreach (var p in plants)
            {
                currentPlants.Add(p);
                meetPlants.TryAddUnique(p);
            }
            currentPlants = currentPlants.OrderBy(p => p).ToList();
        }
        public void GetTicket(Quality quality, int count)
        {
            if (quality == Quality.diamond) diamondTicket += count;
            else if (quality == Quality.gold) goldTicket += count;
            else if (quality == Quality.silver) silverTicket += count;
            else woodenTicket += count;
        }
        public bool UseTicket(Quality quality, int count)
        {
            if (quality == Quality.diamond)
            {
                if (diamondTicket < count) return false;
                diamondTicket -= count;
                return true;
            }
            if (quality == Quality.gold)
            {
                if (goldTicket < count) return false;
                goldTicket -= count;
                return true;
            }
            if (quality == Quality.silver)
            {
                if (silverTicket < count) return false;
                silverTicket -= count;
                return true;
            }
            if (woodenTicket < count) return false;
            woodenTicket -= count;
            return true;
        }
    }
}
