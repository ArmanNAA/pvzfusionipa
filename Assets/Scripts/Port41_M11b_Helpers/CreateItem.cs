using ZenGarden;
using UnityEngine;

public class CreateItem : MonoBehaviour
{
    private static CreateItem _instance;
    public static CreateItem Instance
    {
        get
        {
            if (_instance == null && Board.Instance != null
                && !Board.Instance.TryGetComponent<CreateItem>(out _instance))
                _instance = Board.Instance.gameObject.AddComponent<CreateItem>();
            return _instance;
        }
        set { _instance = value; }
    }

    private void Awake() { _instance = this; }

    public GameObject SetCoin(int theColumn, int theRow, int theItemType, int theMoveType, Vector3 pos = default, bool freeSet = false)
    {
        var type = (ItemType)theItemType;
        switch (type)
        {
            case ItemType.DiamondCoin:
            case ItemType.SilverCoin:
            case ItemType.GoldCoin:
            case ItemType.SmallSilverCoin:
            case ItemType.SmallGoldCoin:
                return SetFieldMoney(theColumn, theRow, type, pos, freeSet);
        }

        if (CreateCoin.Instance == null) return null;
        GameObject coin = CreateCoin.Instance.SetCoin(theColumn, theRow, theItemType, theMoveType, pos);
        if (coin == null) return null;
        if (!freeSet && pos == default && Mouse.Instance != null)
        {
            float x = Mouse.Instance.GetBoxXFromColumn(theColumn);
            float y = Mouse.Instance.GetLandY(x, theRow);
            coin.transform.position = new Vector3(x, y, 0f);
        }
        else if (pos != default) coin.transform.position = pos;
        SetLayer(coin);
        return coin;
    }

    private GameObject SetFieldMoney(int column, int row, ItemType type, Vector3 position, bool freeSet)
    {
        Board board = Board.Instance;
        if (board == null) return null;

        GameObject prefab = GameAPP.coinPrefab[(int)type];
        if (prefab == null && type == ItemType.DiamondCoin) prefab = Resources.Load<GameObject>("items/money/Diamond");
        if (prefab == null) prefab = Resources.Load<GameObject>("garden/GardenCoin");
        if (prefab == null) return null;

        if (!freeSet && position == default && Mouse.Instance != null)
        {
            float x = Mouse.Instance.GetBoxXFromColumn(column);
            position = new Vector3(x, Mouse.Instance.GetLandY(x, row), 0f);
        }

        GameObject drop = Instantiate(prefab, position, Quaternion.identity, board.transform);
        if (!drop.TryGetComponent<CoinMoney>(out var money)) money = drop.AddComponent<CoinMoney>();
        money.theCoinType = (int)type;
        // The PC money item collects after landing even when automatic sun collection is disabled.
        money.theMoveType = 1;
        switch (type)
        {
            case ItemType.DiamondCoin:
                money.moneyPrice = 1000;
                break;
            case ItemType.GoldCoin:
                money.moneyPrice = 300;
                break;
            case ItemType.SmallSilverCoin:
                money.moneyPrice = 25;
                break;
            default:
                money.moneyPrice = 100;
                break;
        }
        if (type == ItemType.SmallSilverCoin || type == ItemType.SmallGoldCoin)
            drop.transform.localScale *= 0.75f;
        SetLayer(drop);
        return drop;
    }

    private void SetLayer(GameObject coin)
    {
        if (coin == null) return;
        int offset = (Board.Instance != null ? Board.Instance.theTotalNumOfCoin * 5 : 0) + 20;
        CreateCoin.ApplyUiSortingLayer(coin, offset);
    }

    public static MoneyInGarden SetMoney(Vector2 position, ItemType theItemType, Transform parent, float scale = 0.6f)
    {
        GameObject prefab = GameAPP.coinPrefab[(int)theItemType] ?? Resources.Load<GameObject>("garden/GardenCoin");
        if (prefab == null) return null;
        GameObject go = Object.Instantiate(prefab, new Vector3(position.x, position.y, 0f), Quaternion.identity, parent);
        go.transform.localScale = Vector3.one * scale;
        if (!go.TryGetComponent<MoneyInGarden>(out MoneyInGarden mig))
            mig = go.AddComponent<MoneyInGarden>();
        mig.theCoinType = theItemType;
        return mig;
    }
}
