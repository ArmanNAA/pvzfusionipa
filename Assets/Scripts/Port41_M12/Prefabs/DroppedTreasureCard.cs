using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class DroppedTreasureCard : MonoBehaviour, IClickable
{
    public MixData.PlantType thePlantType;
    public RectTransform shadow;
    public List<Sprite> sprites = new List<Sprite>();
    public Image image;
    private bool collected;
    public int Priority => 5;
    public bool OnClick(Mouse mouse) => TryCollect();

    private void Start()
    {
        var sprite = ModeInventorySources.PlantPortrait((int)thePlantType);
        if (image != null && sprite != null) image.sprite = sprite;
    }

    private void Update()
    {
        if (TreasureData.autoCollect) TryCollect();
    }

    public void Clicked() => TryCollect();

    private bool TryCollect()
    {
        if (collected || !M16WorldPointer.CanPlay) return false;
        var board = GetComponentInParent<Board>();
        var manager = TreasureManager.Instance;
        if (board == null || board != Board.Instance || board.over || manager == null
            || manager.board != board || manager.Settled) return false;

        collected = true;
        manager.GetCard(new TreasureCardData(thePlantType, TreasureData.Durbility, TreasureData.Durbility));
        Destroy(gameObject);
        return true;
    }

    private void OnMouseDown() => Clicked();
}
