using UnityEngine;
using UnityEngine.Rendering;
public class Weapon_laser_light : PlayerWeapon
{
    protected override int GetBulletType() => 11;

    public Weapon_laser weapon_Laser;
    public Zombie zombie;
    private LineRenderer lineRenderer;
    private SortingGroup sortingGroup;

    private void Awake()
    {
        if (!TryGetComponent<LineRenderer>(out lineRenderer))
            lineRenderer = gameObject.AddComponent<LineRenderer>();
        if (!TryGetComponent<SortingGroup>(out sortingGroup))
            sortingGroup = gameObject.AddComponent<SortingGroup>();
        sortingGroup.sortingLayerName = "particle0";
        lineRenderer.positionCount = 2;
    }

    public override void OnUpdate()
    {
        if (lineRenderer == null) return;
        bool active = zombie != null && zombie.theStatus != 1 && weapon_Laser != null;
        if (!active) { lineRenderer.enabled = false; return; }
        lineRenderer.enabled = true;
        Vector3 start = weapon_Laser.player != null && weapon_Laser.player.center != null
            ? weapon_Laser.player.center.position
            : weapon_Laser.transform.position;
        Vector3 end = zombie.shadow != null ? zombie.shadow.transform.position + Vector3.up * 0.5f : zombie.transform.position;
        lineRenderer.SetPosition(0, start);
        lineRenderer.SetPosition(1, end);
    }
}
