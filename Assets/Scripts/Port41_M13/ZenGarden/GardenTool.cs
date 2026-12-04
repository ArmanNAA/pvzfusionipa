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
using RhythmLevelData = RhythmGame.RhythmLevelData;
using EvolutionConfig = PlantEvolution.PlantEvolutionConfigLoader.EvolutionConfig;
using RouteConfig = PlantEvolution.PlantEvolutionConfigLoader.RouteConfig;
using StageConfig = PlantEvolution.PlantEvolutionConfigLoader.StageConfig;
using NumberField = GameLevel.EventNodes.EventDataEditorWindow.NumberField;
using AlmanacDataLoader = AlmanacData.AlmanacDataLoader;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.EventNodes;
using GameLevel.OnLine;
using GameLevel.Abyss;
using GameLevel.RogueShooting;
using Core.RightMenu;
using RhythmGame;
using RhythmGameEditor;
using ZenGarden;
using OpenBLive.Runtime;
using AutoChess;
using UI;
using ButtonState = MainMenu.ButtonState;
using Product = HoverGardenPanel.Product;
using TaskType = TreasureTask.TaskType;
using ItemGainEffect = TravelRogueManager.ItemGainEffect;

namespace ZenGarden
{
    public class GardenTool : MonoBehaviour
    {
        public GardenToolType type;
        private RectTransform parent;
        private Collider2D _collider2D;
        private Vector3 originalPosition;
        private RectTransform rectTransform;
        public GardenUI manager;
        public GardenPlant plantOnWheel;
        internal virtual bool IsAvailable => true;

        internal virtual bool CanUseOn(GardenPlant plant)
        {
            if (plant == null || plant.data == null) return false;
            return type switch
            {
                GardenToolType.Glove or GardenToolType.WheelBarrow or GardenToolType.Magnifier or GardenToolType.MoneySign => true,
                GardenToolType.Fertilizer => plant.data.growStage < 2 && plant.CanReceiveCare(type),
                GardenToolType.WateringCan or GardenToolType.BugSpray or GardenToolType.Phonograph => plant.CanReceiveCare(type),
                _ => false
            };
        }

        public GardenTool()
        {
        }
        private void Awake()
        {
            _collider2D = GetComponent<Collider2D>();
            rectTransform = transform as RectTransform;
            if (transform.parent != null) parent = transform.parent as RectTransform;
            originalPosition = transform.localPosition;
        }
private AnimTool CreateAnim(GardenToolType gardenToolType, GardenUI manager, Vector2 position)
        {
            string res = gardenToolType switch
            {
                GardenToolType.WateringCan => "garden/tools/WateringCan",
                GardenToolType.Fertilizer => "garden/tools/fertilizer",
                GardenToolType.BugSpray => "garden/tools/BugSpray",
                GardenToolType.Phonograph => "garden/tools/Phonograph",
                _ => null
            };
            if (string.IsNullOrEmpty(res)) return null;
            var prefab = Resources.Load<GameObject>(res);
            if (prefab == null) return null;
            var go = Instantiate(prefab, position, Quaternion.identity, manager != null ? manager.transform : null);
            return go.TryGetComponent<AnimTool>(out var animTool) ? animTool : go.AddComponent<AnimTool>();
        }
private void CreatePreview(GardenPlant plant)
        {
            if (plant == null || plant.data == null || manager == null) return;
            if (manager.plantPreview != null) Destroy(manager.plantPreview);
            var go = CreatePlant.SetPlantInAlmamac(plant.transform.position, (int)plant.data.thePlantType);
            if (go != null)
            {
                if (go.TryGetComponent<SortingGroup>(out var sg)) sg.sortingOrder = 100;
                foreach (var sr in Lawnf.GetChilds(go.transform))
                    if (sr != null && sr.TryGetComponent<SpriteRenderer>(out var r)) r.color = new Color(1f, 1f, 1f, 0.55f);
                manager.plantPreview = go;
            }
        }
private void InputUpdate()
        {
            if (manager == null || manager.toolOnMouse != this || Camera.main == null) return;
            Vector3 wp = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            wp.z = 0f;
            transform.position = wp;
        }
private void OnMouseEnter()
        {
            CursorChange.SetClickCursor();
        }
private void OnMouseExit()
        {
            CursorChange.SetDefaultCursor();
        }
public virtual void PickUp()
        {
            GameAPP.PlaySound(19);
            if (_collider2D != null) _collider2D.enabled = false;
            if (transform.childCount > 0) transform.GetChild(0).gameObject.SetActive(false);
            if (manager != null) manager.toolOnMouse = this;
        }
public void PutDown()
        {
            GameAPP.PlaySound(20);
            if (_collider2D != null) _collider2D.enabled = true;
            if (rectTransform != null) transform.localPosition = originalPosition;
            if (transform.childCount > 0) transform.GetChild(0).gameObject.SetActive(true);
            if (manager != null && manager.toolOnMouse == this) manager.toolOnMouse = null;
        }
        private void Start()
        {
            if (manager == null) manager = GardenUI.Instance;
        }
                                protected virtual void Update()
        {
            if (manager == null || manager.toolOnMouse != this) return;
            if (Input.touchCount > 0) return;
            InputUpdate();
            if (plantOnWheel != null)
                plantOnWheel.transform.position = transform.position;
        }
public virtual void Use(GardenPlant plant, Vector2 position = default)
        {
            if (!CanUseOn(plant))
            {
                PutDown();
                return;
            }
            if (type == GardenToolType.MoneySign)
            {
                PutDown();
                if (manager != null) manager.ConfirmSale(plant);
                return;
            }
            if (type == GardenToolType.Magnifier)
            {
                plant.EnableInfo();
                GameAPP.PlaySound(SoundType.Bleep);
                return;
            }
            if (type == GardenToolType.Glove)
            {
                if (manager != null)
                {
                    manager.plantOnGlove = plant;
                    plant.SetColor(1f, 1f, 1f, 0.6f);
                    CreatePreview(plant);
                }
                PutDown();
                return;
            }
            if (type == GardenToolType.WheelBarrow)
            {
                if (manager != null)
                {
                    manager.plantOnWheel = plant;
                    plant.onWheelBarrow = true;
                    CreatePreview(plant);
                }
                PutDown();
                return;
            }
            UseCare(plant, position);
        }

        protected void UseCare(GardenPlant plant, Vector2 position,
            Action<GardenPlant, GardenToolType> applyCare = null)
        {
            var animTool = CreateAnim(type, manager, position == default ? (Vector2)plant.transform.position : position);
            GameAPP.PlaySound(6);
            if (animTool != null)
            {
                animTool.plant = plant;
                animTool.applyCare = applyCare;
                return;
            }

            if (applyCare != null) applyCare(plant, type);
            else AnimTool.ApplyCare(plant, type);
        }
    }
}
