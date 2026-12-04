using UnityEngine;

public class CherryUmbrella : CornUmbrella
{
    protected override void BlockEffect(Zombie target)
    {
        target.KnockBack(UmbrellaPot != null ? 3f : 2f);
        board.boardAction.CreateCherryExplode(target.Position + Vector2.up * 0.5f, target.theZombieRow,
            (CherryBombType)2, attackDamage, thePlantType);
    }

    protected override void OnAfterInitText()
    {
        var slider = GetComponentInChildren<HealthSlider>(true);
        if (slider != null) slider.RegisterText(Color.white, () => attackDamage.ToString());
    }
}
