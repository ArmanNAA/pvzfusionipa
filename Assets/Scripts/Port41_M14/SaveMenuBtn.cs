using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SaveMenuBtn : UIBtn, IPointerClickHandler, IPointerUpHandler
{
    public TextMeshProUGUI theName;
    public int id;
    public int buttonNumber;
    public bool saveMode;

    public SaveBoardData LoadedBoard { get; private set; }

    private int lastActivationFrame = -1;

    private void OnEnable()
    {
        if (id >= 0) ShowSave(EvolutionModeSaves.Current.LoadBoard(id));
    }

    public bool ActivateSlot()
    {
        if (id < 0 || !isActiveAndEnabled || !UIModalInput.CanReceive(this)
            || lastActivationFrame == Time.frameCount)
            return false;
        lastActivationFrame = Time.frameCount;
        if (saveMode)
        {
            if (!WriteBoard(id, Board.Instance, null, out var snapshot)) return false;
            ShowSave(snapshot);
        }
        else
        {
            LoadedBoard = ReadBoard(id);
            if (LoadedBoard == null) return false;
        }
        clickEvent?.Invoke();
        return true;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (RetinaPointerInput.IsTap(eventData, this, eventData.pressPosition))
            ActivateSlot();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (RetinaPointerInput.CommitOnPointerUp(eventData, this, eventData.pressPosition))
            ActivateSlot();
    }

    protected override void OnMouseUpAsButton()
    {
        var graphic = GetComponent<Graphic>();
        if (graphic == null || graphic.canvas == null || !graphic.raycastTarget)
            ActivateSlot();
    }

    internal static SaveBoardData ReadBoard(int slot)
    {
        var data = EvolutionModeSaves.Current.LoadBoard(slot);
        return data.isBoardSaved ? data : null;
    }

    internal static bool WriteBoard(int slot, Board board, string name, out SaveBoardData snapshot)
    {
        snapshot = null;
        if (board == null || slot < 0) return false;
        var candidate = SaveBoardData.Capture(board);
        candidate.displayName = name;
        if (!EvolutionModeSaves.Current.SaveBoard(slot, candidate)) return false;
        snapshot = candidate;
        return true;
    }

    private void ShowSave(SaveBoardData data)
    {
        if (theName == null) return;
        theName.text = data.isBoardSaved ? $"{data.sceneType} · 第 {data.theCurrentSurvivalRound} 轮" : "空存档";
    }
}
