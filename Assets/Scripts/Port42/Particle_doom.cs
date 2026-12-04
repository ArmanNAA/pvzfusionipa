using UnityEngine;
using UnityEngine.Rendering;

public class Particle_doom : Particle
{
    public GameObject sprit;
    public bool foreground;

    private void Start()
    {
        if (Owner == null)
            OnSpawned();
    }

    protected override void OnSpawned()
    {
        if (sprit != null)
            sprit.SetActive(true);
        if (!foreground) return;
        if (!TryGetComponent(out SortingGroup group))
            group = gameObject.AddComponent<SortingGroup>();
        group.enabled = true;
        group.sortingLayerName = "particle11";
        group.sortingOrder = 100;
    }

    public void HideSprite()
    {
        if (sprit == null) return;
        if (Owner != null) sprit.SetActive(false);
        else Destroy(sprit);
    }
}
