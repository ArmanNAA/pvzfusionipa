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
using BLiveConfig = OpenBLive.Runtime.BLiveConfig;
using WorkView = HoverGardenInterface.WorkView;
using Indicator = HoverGardenInterface.Indicator;
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.OnLine;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using GameLevel.RogueShooting.CurseBuffs;
using AdvBuffData;
using ZenGarden;
using UI;

public class GardenPlayer : MonoBehaviour
{
    public List<SpriteRenderer> lowerBodys = new List<SpriteRenderer>();
    public GameObject duck;
    public Garden garden;
    public Rigidbody2D rb;
    public Animator anim;
    public float moveSpeed;

    public GardenPlayer()
    {
    }
    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        if (moveSpeed <= 0f) moveSpeed = 3.5f;
    }
    public void EnterWater()
    {
        if (duck != null) duck.SetActive(true);
        if (anim != null) anim.SetBool("water", true);
        if (transform.childCount > 0)
        {
            var c = transform.GetChild(0);
            c.localPosition = new Vector3(c.localPosition.x, -0.15f, c.localPosition.z);
        }
        GameAPP.PlaySound(71);
    }
    public void ExitWater()
    {
        if (duck != null) duck.SetActive(false);
        if (anim != null) anim.SetBool("water", false);
        if (transform.childCount > 0)
        {
            var c = transform.GetChild(0);
            c.localPosition = new Vector3(c.localPosition.x, 0f, c.localPosition.z);
        }
        GameAPP.PlaySound(71);
    }
    private void FixedUpdate()
    {
        if (GameAPP.theGameStatus != 0) return;
        if (rb != null && rb.velocity.sqrMagnitude > 0.01f)
        {
            if (anim != null) anim.SetTrigger("walking");
            if (Mathf.Abs(rb.velocity.x) > 0.05f)
                transform.rotation = Quaternion.Euler(0f, rb.velocity.x < 0f ? 180f : 0f, 0f);
        }
    }
    private Vector2? walkTarget;

    private void InputUpdate()
    {
        if (GameAPP.theGameStatus != 0 || rb == null) return;
        Vector2 keyDir = new Vector2(
            (GameAPP.GetKey(KeyCode.D) ? 1f : 0f) - (GameAPP.GetKey(KeyCode.A) ? 1f : 0f),
            (GameAPP.GetKey(KeyCode.W) ? 1f : 0f) - (GameAPP.GetKey(KeyCode.S) ? 1f : 0f));
        Vector2 dir = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")) + keyDir;
        if (dir.sqrMagnitude > 0.001f)
        {
            walkTarget = null;
        }
        else
        {
            bool hasHeldGardenItem = garden != null && (garden.toolOnMouse != null || garden.cardOnMouse != null
                || garden.propCardOnMouse != null || garden.plantOnMouse != null || garden.equipmentOnMouse != null);
            if (!hasHeldGardenItem && M16WorldPointer.TryGetPressedLawnPointer(out _, out Vector2 screen)
                && M16WorldPointer.TryToWorld(Camera.main, screen, transform.position.z, out Vector2 world))
            {
                walkTarget = world;
            }
            if (walkTarget.HasValue)
            {
                Vector2 delta = walkTarget.Value - (Vector2)transform.position;
                if (delta.sqrMagnitude <= 0.04f) walkTarget = null;
                else dir = delta.normalized;
            }
        }
        if (dir.sqrMagnitude > 1f) dir.Normalize();
        rb.AddForce(dir * (moveSpeed > 0f ? moveSpeed : 3.5f) * 10f);
    }
    private void Start()
    {
        if (garden == null) garden = UnityEngine.Object.FindFirstObjectByType<Garden>();
        if (moveSpeed <= 0f) moveSpeed = 3.5f;
    }
    private void Update()
    {
        InputUpdate();
    }
}
