using UnityEngine;

public class BilliardRod : MonoBehaviour
{
    private int rodLevel;

    public float force;
    public Transform sprites;
    public LineRenderer line;
    private bool charging;
    private int? contact;
    private BilliardManager owner;
    private BilliardManager Manager => owner != null ? owner : BilliardManager.Instance;
    public int? AimingPointer => contact;

    private void Awake()
    {
        if (line == null) line = GetComponent<LineRenderer>();
        if (sprites == null && transform.childCount > 0) sprites = transform.GetChild(0);
    }

    public void OnUpdate()
    {
        if (!CanContinue())
        {
            CancelAim();
            return;
        }
        if (!contact.HasValue)
        {
            if (M16WorldPointer.TryGetPressedLawnPointer(out int id, out var point)) BeginAim(id, point);
            else PositionUpdate();
            return;
        }
        int current = contact.Value;
        if (!M16WorldPointer.TryRead(current, out var position, out var phase) || phase == TouchPhase.Canceled)
            CancelAim();
        else if (phase == TouchPhase.Ended) EndAim(current, position);
        else UpdateAim(current, position);
    }

    internal void Bind(BilliardManager manager) => owner = manager;

    public bool BeginAim(int pointerId, Vector2 screen)
    {
        if (contact.HasValue || !CanContinue() || !M16WorldPointer.CanBeginOnLawn(pointerId, screen)
            || !AimAt(screen, pointerId, 2f)) return false;
        contact = pointerId;
        charging = true;
        force = 2f;
        return true;
    }

    public bool UpdateAim(int pointerId, Vector2 screen)
    {
        if (contact != pointerId || !charging) return false;
        if (!CanContinue()) { CancelAim(); return false; }
        if (!AimAt(screen, pointerId, force)) return false;
        ForceUpdate();
        return true;
    }

    public bool EndAim(int pointerId, Vector2 screen)
    {
        if (contact != pointerId || !charging) return false;
        if (!CanContinue() || !M16WorldPointer.CanBeginOnLawn(pointerId, screen) || !AimAt(screen, pointerId, force))
        {
            CancelAim();
            return false;
        }
        contact = null;
        charging = false;
        HitBall();
        if (line != null) line.enabled = false;
        return true;
    }

    internal void CancelAim()
    {
        contact = null;
        charging = false;
        force = 0f;
        if (line != null) line.enabled = false;
    }

    private bool CanContinue() => isActiveAndEnabled && M16WorldPointer.CanPlay && !TouchSkillRouter.ModalOpen
        && Manager != null && Manager.CanAim;

    public void ForceUpdate()
    {
        force = Mathf.Clamp(force + 14f * Time.deltaTime, 2f, 22f);
    }

    public void PositionUpdate()
    {
        if (!charging && Input.touchCount == 0 && !Application.isMobilePlatform
            && M16WorldPointer.CanBeginOnLawn(M16WorldPointer.MouseId, Input.mousePosition))
            AimAt(Input.mousePosition, M16WorldPointer.MouseId, force);
    }

    private bool AimAt(Vector2 screen, int pointerId, float aimForce)
    {
        var white = Manager != null ? Manager.whiteBall : null;
        if (white == null || !M16WorldPointer.TryToWorld(Camera.main, screen, transform.position.z, out var world))
            return false;

        Vector3 start = white.transform.position;
        Vector2 offset = world - (Vector2)start;
        if (offset.sqrMagnitude <= 1e-10f) return false;
        // Mouse points toward the shot. A captured touch pulls the cue back.
        Vector2 direction = pointerId == M16WorldPointer.MouseId ? offset.normalized : -offset.normalized;
        float setback = 0.7f + 0.8f * Mathf.Clamp01(aimForce / 22f);
        float heading = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.SetPositionAndRotation(start - (Vector3)(direction * setback), Quaternion.Euler(0f, 0f, heading));
        if (line != null)
        {
            line.enabled = true;
            line.positionCount = 2;
            line.startWidth = line.endWidth = 0.3f;
            Vector3 end = start + (Vector3)(direction * offset.magnitude);
            line.SetPosition(0, line.useWorldSpace ? start : line.transform.InverseTransformPoint(start));
            line.SetPosition(1, line.useWorldSpace ? end : line.transform.InverseTransformPoint(end));
        }
        return true;
    }

    public void HitBall()
    {
        var white = Manager != null ? Manager.whiteBall : null;
        if (white != null)
        {
            float charge = Mathf.Clamp01((force > 0f ? force : 10f) / 22f);
            white.Hit(transform.position, charge * (1f + 0.5f * rodLevel));
        }
        force = 0f;
    }

    private void OnEnable() => UIModalInput.WorldInputBlocked += CancelAim;
    private void OnDisable()
    {
        UIModalInput.WorldInputBlocked -= CancelAim;
        CancelAim();
    }
    private void OnApplicationFocus(bool focused) { if (!focused) CancelAim(); }
    private void OnApplicationPause(bool paused) { if (paused) CancelAim(); }

    public bool Upgrade()
    {
        if (rodLevel != 0) return false;
        var nut = ZombiePreview.FindPortrait(GameAPP.prePlantPrefab[(int)MixData.PlantType.ObsidianWallNut])
            ?? ZombiePreview.FindPortrait(GameAPP.plantPrefab[(int)MixData.PlantType.ObsidianWallNut]);
        if (nut == null) return false;

        rodLevel = 1;
        if (sprites != null && sprites.childCount > 0
            && sprites.GetChild(0).TryGetComponent<SpriteRenderer>(out var renderer))
            renderer.sprite = nut.sprite;
        InGameText.Instance?.ShowText("球杆力度大幅增加", 5f, -400f);
        return true;
    }
}
