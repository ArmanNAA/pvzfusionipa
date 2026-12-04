using Cysharp.Threading.Tasks;
using UnityEngine;

public class BloverPot : Pot
{
    protected override void Awake()
    {
        base.Awake();
        isPot = true;
        isShort = true;
        Transform sh = transform.Find("Shoot");
        if (sh == null) sh = transform.Find("shoot");
        if (sh == null && transform.Find("Shadow") == null)
        {
            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(transform, false);
        }
    }

    protected override async void Start()
    {
        base.Start();
        var token = this.GetCancellationTokenOnDestroy();
        do
        {
            if (this == null || thePlantHealth <= 0) return;
            if (board != null && board == Board.Instance && GameAPP.theGameStatus == 0)
                FeedCell();
        }
        while (!await UniTask.Delay(1000, cancellationToken: token).SuppressCancellationThrow());
    }

    private void FeedCell()
    {
        int column = thePlantColumn;
        int row = thePlantRow;
        bool consumedPlant = false;
        foreach (var plant in Lawnf.Get1x1Plants(column, row))
        {
            if (plant != null && plant != this && plant.thePlantHealth > 0 && plant.isFly)
            {
                plant.Die((int)DieReason.ByShovel);
                consumedPlant = true;
            }
        }

        if (!consumedPlant || this == null || board != Board.Instance) return;

        foreach (var plant in Lawnf.Get1x1Plants(column, row))
        {
            if (plant == null || plant.thePlantHealth <= 0 || plant.isFly) continue;

            plant.ModifyTempDamage(PlantDamageAdder.BloverPot, 0.2f, 30f, stack: false);
            plant.Recover(300);
        }
    }
}
