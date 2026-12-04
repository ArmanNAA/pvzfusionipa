using System.Collections.Generic;
using UnityEngine;

public class BigSunShroom : Producer, ISunCollector
{
    protected override void Start()
    {
        base.Start();
        if (board != null && !board.TryGetComponent<BigSunShroomSunRouter>(out _))
            board.gameObject.AddComponent<BigSunShroomSunRouter>();
    }

    public void ChargeBySun(CoinSun sun)
    {
        if (sun == null) return;
        sun.target = shoot != null ? shoot : transform;
        sun.action = SunAction;
    }

    public void OnCollectSun(int value) => SunAction(value);

    private void SunAction(int value)
    {
        if (this == null || thePlantHealth <= 0 || value <= 0) return;
        this.AddAttributeCount((int)(1.3f * value));
        UpdateText();
    }

    protected override void ProduceSun()
    {
        var factory = CreateItem.Instance;
        if (factory == null || board == null || board != Board.Instance) return;

        GameAPP.PlaySound(Random.Range(3, 5), 0.3f, 1f);
        factory.SetCoin(thePlantColumn, thePlantRow, (int)ItemType.NormalSun, 2);
        if (this.GetAttributeCount() <= 25) return;

        do
        {
            if (factory.SetCoin(thePlantColumn, thePlantRow, (int)ItemType.NormalSun, 2) == null) break;
            this.AddAttributeCount(-25);
        }
        while (this.GetAttributeCount() >= 25);
        UpdateText();
    }

    protected override void OnAfterInitText()
    {
        GetComponentInChildren<HealthSlider>(true)?.RegisterText(Color.white, () => this.GetAttributeCount().ToString());
    }
}

// Legacy sun drops are parented to the board before CreateCoin registers them in coinArray.
internal sealed class BigSunShroomSunRouter : MonoBehaviour
{
    private readonly HashSet<GameObject> observedCoins = new HashSet<GameObject>();
    private Board board;
    private int observedCoinCount;
    private bool childrenChanged;

    private void Awake()
    {
        board = GetComponent<Board>();
        observedCoinCount = board.theTotalNumOfCoin;
        foreach (GameObject coin in board.coinArray)
            if (coin != null) observedCoins.Add(coin);
    }

    private void OnTransformChildrenChanged() => childrenChanged = true;

    private void LateUpdate()
    {
        if (!childrenChanged || board != Board.Instance || GameAPP.theGameStatus != 0) return;
        childrenChanged = false;
        if (observedCoinCount == board.theTotalNumOfCoin) return;

        observedCoinCount = board.theTotalNumOfCoin;
        observedCoins.RemoveWhere(coin => coin == null);
        foreach (GameObject drop in board.coinArray)
        {
            if (drop == null || !observedCoins.Add(drop) || !drop.TryGetComponent<Coin>(out var coin)
                || !coin.enabled || coin.theMoveType != 0) continue;

            Vector2 position = drop.transform.position;
            int column = board.SceneLayout?.NearestColumn(position.x) ?? Lawnf.GetColumnFromX(position.x);
            int row = board.SceneLayout?.NearestRow(position) ?? Lawnf.GetRowFromY(position.y);
            BigSunShroom collector = null;
            foreach (Plant plant in Lawnf.GetRangePlants(column, row, 2, 2))
                if (plant is BigSunShroom shroom && shroom.board == board && shroom.thePlantHealth > 0)
                    collector = shroom;
            if (collector == null) continue;

            int amount = (ItemType)coin.theCoinType switch
            {
                ItemType.NormalSun => coin.sunPrice,
                ItemType.BigSun => 50,
                ItemType.SmallSun => 15,
                ItemType.LittleSun => 5,
                ItemType.BlueSun => Lawnf.TravelAdvanced(1002) ? 50 : 35,
                ItemType.SmallBlueSun => Lawnf.TravelAdvanced(1002) ? 25 : 20,
                _ => 0
            };
            if (amount <= 0) continue;

            var sun = drop.GetComponent<CoinSun>();
            if (sun != null && (sun.action != null || sun.theMoveType != 0)) continue;
            if (sun == null) sun = drop.AddComponent<CoinSun>();
            sun.theCoinType = coin.theCoinType;
            sun.BindGardenDrop(board, amount, null);
            collector.ChargeBySun(sun);
        }
    }
}
