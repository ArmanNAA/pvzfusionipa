using System.Collections.Generic;
using PlantType = MixData.PlantType;
using BulletType = CreateBullet.BulletType;
using UnityEngine;

public class NutCannon : MonoBehaviour
{
    private readonly Queue<PlantType> magazine = new Queue<PlantType>();
    private float shootCooldown;
    private int? aimPointer;

    public Transform cannonPos;
    public Transform shoot;
    public Transform wait;
    public bool auto;

    private NutCannon_bullet GetBullet(PlantType theSeedType)
    {
        var go = new GameObject($"NutCannonBullet_{(int)theSeedType}");
        if (cannonPos != null) go.transform.SetParent(cannonPos, false);
        go.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        var nb = go.AddComponent<NutCannon_bullet>();
        nb.thePlantType = theSeedType;
        return nb;
    }

    public void Shoot()
    {
        if (shootCooldown > 0f) return;
        shootCooldown = 0.35f;
        PlantType next = magazine.Count > 0 ? magazine.Dequeue() : PlantType.WallNut;
        var b = GetBullet(next);
        if (b != null)
        {
            b.transform.position = shoot != null ? shoot.position : transform.position;
            b.transform.localScale = Vector3.one;
        }
        if (CreateBullet.Instance != null)
        {
            Vector3 p = shoot != null ? shoot.position : transform.position;
            CreateBullet.Instance.SetBullet(p.x, p.y, 2, (int)BulletType.NormalTrack, 0);
        }
        magazine.Enqueue(next);
        GameAPP.PlaySound(3);
    }

    private void Start()
    {
        magazine.Clear();
        magazine.Enqueue(PlantType.WallNut);
        magazine.Enqueue(PlantType.TallNut);
        var next = GetBullet(PlantType.WallNut);
        if (next != null && wait != null)
        {
            next.transform.SetParent(wait, false);
            next.transform.localPosition = Vector3.zero;
            next.transform.localScale = Vector3.one * 0.7f;
        }
    }

    private void Update()
    {
        var view = Camera.main;
        if (view == null || !M16WorldPointer.CanPlay || TouchSkillRouter.ModalOpen)
        {
            aimPointer = null;
            return;
        }
        if (shootCooldown > 0f) shootCooldown -= Time.deltaTime;

        if (aimPointer.HasValue)
        {
            int id = aimPointer.Value;
            if (!M16WorldPointer.TryRead(id, out var screen, out var phase)
                || phase == TouchPhase.Ended || phase == TouchPhase.Canceled
                || !view.pixelRect.Contains(screen) || !M16WorldPointer.CanBeginOnLawn(id, screen))
                aimPointer = null;
            else if (M16WorldPointer.TryToWorld(view, screen, 0f, out var aim))
                AimAt(aim);
        }
        else if (M16WorldPointer.TryGetPressedLawnPointer(out int pressedId, out var pressedScreen)
            && view.pixelRect.Contains(pressedScreen) && M16WorldPointer.TryToWorld(view, pressedScreen, 0f, out var pressedAim))
        {
            aimPointer = pressedId;
            AimAt(pressedAim);
            if (!auto) Shoot();
        }
        else if (auto && M16WorldPointer.TouchCount == 0
            && M16WorldPointer.CanBeginOnLawn(M16WorldPointer.MouseId, Input.mousePosition)
            && M16WorldPointer.TryToWorld(view, Input.mousePosition, 0f, out var mouseAim))
        {
            AimAt(mouseAim);
        }
        if (auto) Shoot();
    }

    private void OnDisable() => aimPointer = null;

    private void AimAt(Vector2 world)
    {
        Vector2 direction = world - (Vector2)transform.position;
        if (direction.sqrMagnitude <= 0.01f) return;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Clamp(angle, -60f, 60f));
    }
}
