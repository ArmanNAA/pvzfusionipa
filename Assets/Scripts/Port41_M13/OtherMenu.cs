using TMPro;

public class OtherMenu : BaseMenu
{
    public TextMeshProUGUI text1;
    public TextMeshProUGUI text2;

    protected override void Awake()
    {
        base.Awake();
        var confirm = transform.Find("Image");
        if (confirm == null) return;
        if (confirm.TryGetComponent<PauseMenu_Btn>(out var legacy))
            legacy.enabled = false;
        Round17MenuBindings.Bind(confirm.gameObject, () =>
        {
            GameAPP.PlaySound(19);
            PopMenu();
        });
    }

    public void UpdateText(string text)
    {
        if (text1 != null) text1.text = text ?? string.Empty;
        if (text2 != null) text2.text = text ?? string.Empty;
    }
}
