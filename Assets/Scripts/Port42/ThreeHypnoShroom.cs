using UnityEngine;

public class ThreeHypnoShroom : Plant
{
    public GameObject[] heads = new GameObject[3];
    internal void SetAttributeCount(int count)
    {
        EvoCompatExtensions.SetAttributeCount(this, count);
        ReplaceSprite();
    }

    protected override void Start()
    {
        base.Start();
        ReplaceSprite();
    }

    public override bool OnEat(Zombie zombie)
    {
        if (isCrashed || heads == null || this.GetAttributeCount() >= heads.Length) return false;
        if (zombie == null || zombie.theStatus == (int)ZombieStatus.Dying || zombie.beforeDying || zombie.isMindControlled)
            return false;

        SetAttributeCount(this.GetAttributeCount() + 1);
        zombie.SetMindControl();
        if (zombie.isMindControlled)
        {
            SummonZombie(zombie, -1);
            SummonZombie(zombie, 1);
        }

        if (this.GetAttributeCount() >= heads.Length)
            Die();
        return true;
    }

    private void SummonZombie(Zombie source, int rowOffset)
    {
        if (source == null || board == null || CreateZombie.Instance == null) return;

        Vector3 pos = source.transform.position;
        GameObject obj = CreateZombie.Instance.SetZombieWithMindControl(0, source.theZombieRow, source.theZombieType, pos.x, true);
        if (obj == null || !obj.TryGetComponent<Zombie>(out var summoned)) return;

        int targetRow = source.theZombieRow + rowOffset;
        if (targetRow < 0 || targetRow >= board.roadNum) return;

        int col = Mathf.Clamp(summoned.GetColumn(), 0, board.columnNum - 1);
        bool sourceWater = board.GetBoxType(col, source.theZombieRow) == BoxType.Water;
        bool targetWater = board.GetBoxType(col, targetRow) == BoxType.Water;
        if (sourceWater == targetWater)
            summoned.ChangeRow(targetRow);
    }

    protected virtual void ReplaceSprite()
    {
        if (heads == null) return;
        for (int i = 0; i < heads.Length; i++)
        {
            if (heads[i] != null)
                heads[i].SetActive(i >= this.GetAttributeCount());
        }
    }
}
