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
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using PlantType = MixData.PlantType;
using Towards = Corner.Towards;
using BulletType = CreateBullet.BulletType;
using Layer = PlaceRule.Layer;
using BoardTag = Board.BoardTag;
using RhythmLevelData = RhythmGame.RhythmLevelData;
using EvolutionConfig = PlantEvolution.PlantEvolutionConfigLoader.EvolutionConfig;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.EventNodes;
using GameLevel.OnLine;

namespace GameLevel
{
    public class AskFightZombieLevelData : ChallengeLevelData
    {
        private const string QuestionSpritePath = "zombies/_levelzombie/pickaxezombie/pickaxe_a/piackaxe/Zombie_questionmark";
        private static Sprite cachedQuestionSprite;

        private static Sprite QuestionSprite
        {
            get
            {
                if (cachedQuestionSprite == null)
                    cachedQuestionSprite = Resources.Load<Sprite>(QuestionSpritePath);
                return cachedQuestionSprite;
            }
        }

        protected override ChallengeLevel Level => (ChallengeLevel)200;
        public override int MaxWave => 40;
        public override List<PlantType> PreselectCards => Enumerable.Repeat((PlantType)210, 5).ToList();
        public override string Name => "问号大战";
        public override PlantType PlantUnlockedIfPassedThisLevel => (PlantType)210;
        public override SceneType SceneType => (SceneType)2;
        public override List<ZombieType> SpawnZombies => new List<ZombieType>
        {
            (ZombieType)105, (ZombieType)110, (ZombieType)215
        };

        public AskFightZombieLevelData() { }

        public static SpriteRenderer BeAsk(Plant plant)
        {
            if (plant == null) return null;
            int type = plant.thePlantType;
            if (type == 210 || type == 245 || type == 250 || type == 256 || type == 993 || type == 994) return null;
            var existing = plant.transform.Find("QuestionMark");
            if (existing != null) return existing.GetComponent<SpriteRenderer>();
            if (Lawnf.IsUltiPlant(plant.thePlantType))
                TravelMgr.Instance?.data?.SetDamage((PlantType)plant.thePlantType, 1.25f);
            foreach (var renderer in plant.GetComponentsInChildren<Renderer>(true))
                renderer.forceRenderingOff = true;
            var host = new GameObject("QuestionMark", typeof(SpriteRenderer));
            host.transform.SetParent(plant.transform, false);
            host.transform.position = plant.transform.position + new Vector3(0f, 0.7f, 0f);
            var qSr = host.GetComponent<SpriteRenderer>();
            qSr.sprite = QuestionSprite;
            return qSr;
        }

        public override void OnAnimUIOver(Board board)
        {
            base.OnAnimUIOver(board);
            InGameText.Instance?.ShowText("使用绘画向日葵会定期在前方种植随机植物\n可以点击绘画向日葵拿起画笔为植物绘制贴图\n绘画向日葵生产问号后，如果你在30秒内没有画出植物，植物将被回收", 20f, -400f);
        }

        public override void OnBoardAwake(Board board)
        {
            base.OnBoardAwake(board);
            if (board == null) return;
            board.boardTag.enableAllTravelPlant = true;
            board.boardTag.isSuperRandom = true;
            board.boardTag.disableSelectCard = true;
            if (TravelMgr.Instance != null)
            {
                TravelMgr.Instance.GetNormalBuff(1000);
                TravelMgr.Instance.GetNormalBuff(1018);
                TravelMgr.Instance.GetNormalBuff(18);
            }
        }

        public override void ReinforcePlant(Plant plant)
        {
            base.ReinforcePlant(plant);
            var marker = BeAsk(plant);
            if (marker != null) marker.color = SetQuality(plant);
        }

        public override void ReinforceZombie(Zombie zombie)
        {
            base.ReinforceZombie(zombie);
            if (zombie == null) return;
            Lawnf.SetZombieHealth(zombie, UnityEngine.Random.Range(0.5f, 5f));
            foreach (var renderer in zombie.GetComponentsInChildren<Renderer>(true))
                renderer.forceRenderingOff = true;
            var marker = new GameObject("ZombieQuestionMark", typeof(SpriteRenderer));
            marker.transform.SetParent(zombie.transform, false);
            marker.transform.position = zombie.transform.position + new Vector3(0f, 1.2f, 0f);
            var sr = marker.GetComponent<SpriteRenderer>();
            sr.sprite = QuestionSprite;
            sr.color = Color.yellow;
        }

        private Color SetQuality(Plant plant)
        {
            if (plant == null) return Color.white;
            int roll = UnityEngine.Random.Range(0, 4);
            float mult = roll switch { 1 => 1.15f, 2 => 1.25f, 3 => 1.75f, _ => 1.35f };
            plant.ModifyDamage(5, mult - 1f, true);
            return roll switch { 1 => Color.green, 2 => Color.cyan, 3 => Color.yellow, _ => Color.white };
        }
}
}
