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

namespace GameLevel.EventNodes
{
    public sealed class EventBulletHandle
    {
        private readonly Bullet bullet;
        private readonly EventBulletLifetime lifetime;
        private readonly uint generation;

        public Bullet Value => bullet != null && lifetime != null && lifetime.Generation == generation
            && bullet.gameObject.activeInHierarchy ? bullet : null;

        public EventBulletHandle(Bullet bullet)
        {
            this.bullet = bullet;
            if (bullet == null) return;
            lifetime = bullet.GetComponent<EventBulletLifetime>();
            if (lifetime == null) lifetime = bullet.gameObject.AddComponent<EventBulletLifetime>();
            generation = lifetime.Generation;
        }
    }

    internal sealed class EventBulletLifetime : MonoBehaviour
    {
        internal uint Generation { get; private set; }

        private void OnDisable() => Generation++;
    }
}
