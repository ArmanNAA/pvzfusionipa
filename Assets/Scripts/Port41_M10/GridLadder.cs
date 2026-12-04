public class GridLadder : GridItem
{
    public bool red;
    public override bool BlocksPlanting => false;

    protected override void Start()
    {
        base.Start();
        if (itemType == 0)
        {
            theItemType = GridItemType.Ladder;
            itemType = (int)GridItemType.Ladder;
        }
    }
}
