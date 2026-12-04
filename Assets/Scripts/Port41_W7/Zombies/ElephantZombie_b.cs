public class ElephantZombie_b : ElephantZombie_a
{
    [UnityEngine.Scripting.Preserve]
    protected override void PlayEatSound2()
    {
        base.PlayEatSound2();
        if (theStatus != 1)
            AdvanceSpecialBite();
    }
}
