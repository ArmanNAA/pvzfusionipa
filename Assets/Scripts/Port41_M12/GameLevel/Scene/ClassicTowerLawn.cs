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

namespace GameLevel.Scene
{
    public class ClassicTowerLawn : GameScene
    {
        public override MusicType MusicType => (MusicType)2;
        public override string Name => "经典塔防：白天";
        public override ZombieType SceneLeader => (ZombieType)212;
        public override SceneType SceneType => (SceneType)44;

        public ClassicTowerLawn()
        {
        }
        public override void SceneSetting(Board board) =>
            board.ApplySceneLayout(SceneManager.CreateLayout(SceneType, board.gameObject));
    }
}
