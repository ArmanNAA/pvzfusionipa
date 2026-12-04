using UnityEngine;

public class SuperPumpkin : BloverPumpkin
{
    protected LittleFly littleFly;

    protected override void Start()
    {
        base.Start();
        this.SetAttributeCountdown(10f);
        Invoke(nameof(CreateFly), 0f);
    }

    public override void AttributeEvent()
    {
        if (board == null || board.createPlant == null) return;
        this.SetAttributeCountdown(30f);
        int column = Random.Range(Mathf.Max(0, thePlantColumn - 1), Mathf.Min(board.boxType.GetLength(0) - 1, thePlantColumn + 1) + 1);
        int row = Random.Range(Mathf.Max(0, thePlantRow - 1), Mathf.Min(board.roadNum - 1, thePlantRow + 1) + 1);
        var summoned = board.createPlant.SetPlant(column, row, (int)MixData.PlantType.CactusBlover);
        if (summoned != null)
            CreateParticle.SetParticle(11, summoned.transform.position, row);
    }

    public virtual GameObject GetFly() => Resources.Load<GameObject>("plants/pumpkin/superpumpkin/LittleFly");

    public void DelaySummon(float time)
    {
        if (GameAPP.theGameStatus == 0)
            Invoke(nameof(CreateFly), Mathf.Max(0f, time));
    }

    public virtual void CreateFly()
    {
        if (board == null || littleFly != null) return;
        GameObject prefab = GetFly();
        if (prefab == null) return;
        var position = shadow.transform.position + new Vector3(-.5f, Random.Range(1.3f, 1.5f), 0f);
        var instance = Instantiate(prefab, position, Quaternion.identity, board.transform);
        if (!instance.TryGetComponent(out littleFly))
        {
            Destroy(instance);
            return;
        }
        littleFly.theFlyRow = thePlantRow;
        littleFly.parentPlant = this;
        littleFly.fromType = (MixData.PlantType)thePlantType;
    }

    public override void OnMove(int originalColumn, int originalRow, int newColumn, int newRow)
    {
        base.OnMove(originalColumn, originalRow, newColumn, newRow);
        if (littleFly != null) littleFly.theFlyRow = newRow;
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        if (littleFly != null) littleFly.Die();
        base.DieEventMustExecute(reason);
    }
}
