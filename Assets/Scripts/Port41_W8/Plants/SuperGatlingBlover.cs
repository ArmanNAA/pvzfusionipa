using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class SuperGatlingBlover : SuperSnowGatling
{
    private static readonly Vector2 HostOffset = new Vector2(-0.5f, -0.5f);
    private const float FollowSpeed = 10f;
    private const float HostSearchInterval = 3f;

    private bool attachedToHost;
    private bool retiring;
    private float searchCountdown;
    private int sortingRow = -1;
    private Plant hostPlant;
    private SortingGroup followerSorting;
    private SortingGroup hostSorting;
    private static readonly Dictionary<Plant, SuperGatlingBlover> s_followed = new Dictionary<Plant, SuperGatlingBlover>();


    protected override int GetBulletType() => 0;

    protected override void Awake()
    {
        base.Awake();
        isFly = true;
        followerSorting = GetComponent<SortingGroup>();
        Transform sh = transform.Find("Shoot");
        if (sh == null) sh = transform.Find("shoot");
        if (sh == null && transform.Find("Shadow") == null)
        {
            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(transform, false);
        }
    }

    protected override void Start()
    {
        base.Start();
        SearchUpdate();
    }

    protected override void Update()
    {
        if (retiring) return;
        if (board != null && GameAPP.theGameStatus == 0)
        {
            if (attachedToHost)
            {
                if (!CanFollowHost(hostPlant) || hostPlant.board != board)
                {
                    Die();
                    return;
                }
                FollowHost();
            }
            else
            {
                searchCountdown -= Time.deltaTime;
                if (searchCountdown <= 0f) SearchUpdate();
            }
        }
        base.Update();
    }

    protected override void PlantShootUpdate()
    {
        if (!attachedToHost && timer == 0f && CanRunGatling)
            thePlantAttackCountDown += 0.5f * Time.deltaTime * EvolutionModeDirector.OdysseyAttackMultiplier;
        base.PlantShootUpdate();
    }

    private static bool CanFollowHost(Plant host)
    {
        return host != null && host.thePlantHealth > 0 && !host.isPumpkin && !(host is SuperGatlingBlover)
            && (host is SuperSnowGatling || host is SuperThreeGatling || host is SuperGatlingFume || host is BigGloom);
    }

    public bool BindHost(Plant host)
    {
        if (retiring || thePlantHealth <= 0 || !CanFollowHost(host) || host.board != board) return false;
        if (s_followed.TryGetValue(host, out var follower) && follower != null && follower != this) return false;
        ReleaseHost();
        if (!attachedToHost) RemoveFromList();
        attachedToHost = true;
        hostPlant = host;
        hostSorting = host.GetComponent<SortingGroup>();
        s_followed[host] = this;
        thePlantColumn = host.thePlantColumn;
        thePlantRow = host.thePlantRow;
        this.SetPlantStatus(PlantStatus.Raised);
        return true;
    }

    private void SearchUpdate()
    {
        if (board == null || attachedToHost) return;
        searchCountdown = HostSearchInterval;
        foreach (var host in Lawnf.GetAllPlants(board))
        {
            if (BindHost(host)) break;
        }
    }

    private void FollowHost()
    {
        thePlantColumn = hostPlant.thePlantColumn;
        thePlantRow = hostPlant.thePlantRow;
        Vector2 target = (Vector2)hostPlant.transform.position + HostOffset;
        transform.position = Vector2.MoveTowards(transform.position, target, FollowSpeed * Time.deltaTime);
        int visualRow = board.VisualRow(thePlantRow);
        int newOrder = (hostSorting != null ? hostSorting.sortingOrder : hostPlant.baseLayer) + 1;
        if (visualRow == sortingRow && newOrder == baseLayer) return;

        string layerName = $"plant{visualRow}";
        if (followerSorting != null)
        {
            followerSorting.sortingLayerName = layerName;
            followerSorting.sortingOrder = newOrder;
        }
        else
        {
            UnitVisualEffectBridge.GetOrAdd(gameObject).SetSortingLayerAndOrder(layerName, newOrder - baseLayer);
        }
        sortingRow = visualRow;
        baseLayer = newOrder;
    }

    public override void Die(int reason = 0)
    {
        if (retiring) return;
        retiring = true;
        ReleaseHost();
        base.Die(reason);
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        ReleaseHost();
        base.DieEventMustExecute(reason);
    }

    private void OnDestroy()
    {
        ReleaseHost();
    }

    private void ReleaseHost()
    {
        if (!ReferenceEquals(hostPlant, null) && s_followed.TryGetValue(hostPlant, out var follower) && follower == this)
            s_followed.Remove(hostPlant);
        hostPlant = null;
        hostSorting = null;
    }
}
