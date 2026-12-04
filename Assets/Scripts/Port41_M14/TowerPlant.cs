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

public class TowerPlant : Plant
{
    private GameObject levelIcon;

    public float attackSpeed = 1f;

    public float basicDamage = 1f;

    public Towards towards = Towards.right;
    public TowerUpgradeType upgradeType;
    public int Damage => (int)(attackDamage * basicDamage);
    public BulletMoveWay TowardsMoveWay => towards == Towards.left ? BulletMoveWay.Left : BulletMoveWay.MoveRight;

    public TowerPlant()
    {
    }

    protected override void Awake()
    {
        base.Awake();
        SetSpeed(1f);
    }
    protected void AddDamage(float value)
    {
        basicDamage += value;
    }
    public virtual void AnimShoot()
    {
    }
    protected virtual bool CheckGrave()
    {
        if (board?.griditemArray == null) return false;
        foreach (var entry in board.griditemArray)
        {
            if (entry == null || !entry.TryGetComponent<GridItem>(out var item)
                || item.theItemType != GridItemType.Grave || item.theItemRow != thePlantRow)
                continue;
            if (towards == Towards.left ? item.theItemColumn <= thePlantColumn : item.theItemColumn >= thePlantColumn)
                return true;
        }
        return false;
    }

    protected virtual bool CheckZombie(Zombie zombie)
    {
        if (zombie == null || zombie.theStatus == 1 || zombie.isMindControlled) return false;
        if (zombie.theZombieRow != thePlantRow) return false;
        float zx = zombie.transform.position.x;
        float px = transform.position.x;
        return towards == Towards.left ? zx < px : zx > px;
    }
    public virtual string GetUniqueText()
    {
        return "";
    }
    protected virtual GameObject SearchZombie()
    {
        if (board?.zombieArray == null) return null;
        for (int i = 0; i < board.zombieArray.Count; i++)
        {
            var go = board.zombieArray[i];
            if (go == null) continue;
            var z = go.GetComponent<Zombie>();
            if (z != null && CheckZombie(z))
                return go;
        }
        return null;
    }
    public void SetSpeed(float value)
    {
        attackSpeed = value;
        if (anim != null)
        {
            var pars = anim.parameters;
            for (int i = 0; i < pars.Length; i++)
            {
                if (pars[i].name == "attackSpeed")
                {
                    anim.SetFloat("attackSpeed", attackSpeed);
                    break;
                }
            }
        }
    }
    public void SetTowards(Towards towards)
    {
        this.towards = towards;
        float yDeg = towards == Towards.left ? 180f : 0f;
        transform.rotation = Quaternion.Euler(0f, yDeg, 0f);
        var hs = GetComponentInChildren<HealthSlider>(true);
        if (hs != null) hs.transform.rotation = Quaternion.identity;
    }
    public virtual void Shoot()
    {
        if (anim != null)
            anim.SetTrigger("shoot");
        else
            AnimShoot();
    }

    protected virtual bool Shootable()
    {
        return SearchZombie() != null || CheckGrave();
    }

    protected override void Update()
    {
        base.Update();
        if (board != null && this.IsPlantActive())
            ShootUpdate();
    }

    protected virtual void ShootUpdate()
    {
        if (GameAPP.theGameStatus != 0 || thePlantAttackInterval <= 0f) return;
        thePlantAttackCountDown -= Time.deltaTime * attackSpeed;
        if (thePlantAttackCountDown > 0f) return;

        thePlantAttackCountDown = thePlantAttackInterval * UnityEngine.Random.Range(0.95f, 1.05f);
        if (Shootable())
            Shoot();
    }

    public void OpenUpgradeMenu()
    {
        if (board == null || Board.Instance != board || !board.boardTag.isTowerDefence
            || GameAPP.theGameStatus != (int)GameAPP.GameStatus.InGame || UIModalInput.BlocksWorldInput
            || TowerUpgradeMenu.Instance != null) return;
        if (UIResourcesLoader.Push<TowerUpgradeMenu>(UIType.TowerUpgradeMenu, out var menu) != null)
            menu.plant = this;
    }

    public virtual void Upgrade(TowerUpgradeType towerUpgradeType)
    {
        upgradeType = towerUpgradeType;
        string path = towerUpgradeType == TowerUpgradeType.Upgraded ? "Image/LevelUpIcon" : "Items/UpgradeArrow";
        var prefab = Resources.Load<GameObject>(path) ?? Resources.Load<GameObject>("image/LevelUpIcon");
        if (levelIcon != null)
        {
            if (Application.isPlaying) UnityEngine.Object.Destroy(levelIcon);
            else UnityEngine.Object.DestroyImmediate(levelIcon);
        }
        if (prefab != null)
        {
            var pos = transform.position + new Vector3(0f, 0.5f, 0f);
            levelIcon = UnityEngine.Object.Instantiate(prefab, pos, Quaternion.identity, transform);
            if (levelIcon != null && TypeMgr.IsNut(thePlantType))
            {
                levelIcon.transform.localScale *= 0.5f;
                levelIcon.transform.position += new Vector3(0f, 1.0f, 0f);
            }
        }
        SetSpeed(attackSpeed);
    }
        public virtual void Upgrade() { Upgrade(TowerUpgradeType.Upgraded); }

}
