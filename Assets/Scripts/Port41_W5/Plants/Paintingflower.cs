using Cysharp.Threading.Tasks;
using UnityEngine;

public class Paintingflower : TwinFlower
{
    public GameObject pen;

    protected override void Awake()
    {
        base.Awake();
        attributeCountdown = 5f;
    }

    public override void AttributeEvent()
    {
        attributeCountdown = 1f;
        if (board == null || thePlantColumn + 1 >= board.columnNum || Lawnf.Get1x1Plants(thePlantColumn + 1, thePlantRow).Count != 0) return;
        var go = board.createPlant.SetPlant(thePlantColumn + 1, thePlantRow, (int)MixData.PlantType.Present, isFreeSet: true);
        if (go == null || !go.TryGetComponent<Present>(out var present)) return;
        present.AnimEvent();
        var created = Lawnf.Get1x1Plants(thePlantColumn + 1, thePlantRow);
        if (created.Count == 0) return;
        anim?.SetTrigger("Summon");
        anim?.SetTrigger("Blink");
        TrackPlant(created[0]);
        attributeCountdown = Lawnf.TravelAdvanced(11002) ? 30f : 90f;
    }

    public override bool OnClicked(Mouse mouse)
    {
        if (mouse == null || board == null) return false;
        mouse.BeginPlantTarget(this, pen);
        anim?.SetTrigger("Blink");
        return true;
    }

    public override void SetTargetByMouse(Mouse mouse)
    {
        foreach (Plant plant in Lawnf.Get1x1Plants(mouse.theMouseColumn, mouse.theMouseRow))
        {
            if (plant.thePlantType == thePlantType) continue;
            StartDrawPlant(plant);
            break;
        }
    }

    public void StartDrawPlant(Plant plant)
    {
        if (GameAPP.theGameStatus != (int)GameAPP.GameStatus.InGame || plant == null ||
            plant.board == null || UIModalInput.BlocksWorldInput) return;
        if (GameLevel.MaLiangModeInput.FindVisual(plant.gameObject) == null) return;

        var host = InGameUI.Instance;
        var drawing = host != null && host.isActiveAndEnabled
            ? host.PushPrefab(Resources.Load<GameObject>("ui/prefabs/MaLiangMenu")) as MaLiangMenu
            : UIResourcesLoader.Push<MaLiangMenu>(UIType.MaLiangMenu, out _);
        if (drawing == null) return;

        drawing.SetDrawingOnly(true);
        drawing.PauseBattle(plant.board);
        drawing.OnDrawingSubmitted += sprite =>
        {
            if (plant == null || plant.board == null)
            {
                GameLevel.MaLiangModeInput.ReleaseDrawing(sprite);
                return;
            }
            if (!plant.board.TryGetComponent<GameLevel.MaLiangModeInput>(out var session))
                session = plant.board.gameObject.AddComponent<GameLevel.MaLiangModeInput>();
            session.ReplaceDrawing(plant.gameObject, sprite);
        };
    }
    public async void TrackPlant(Plant plant)
    {
        if (plant == null) return;
        var token = plant.GetCancellationTokenOnDestroy();
        if (await UniTask.Delay(25000, cancellationToken: token).SuppressCancellationThrow()) return;
        if (plant == null || plant.transform.Find("MaLiang sprite") != null) return;
        plant.Die();
        InGameText.Instance?.ShowText("你没有按向日葵要求完成画作，植物已被收回", 3f, -400f);
    }
}
