using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DroppedCard : CardUI
{
    private const float WorldScale = 0.0075f;
    private TextMeshProUGUI text;
    internal int usedTimes;
    private int maxUsedTimes;
    private float flashTime;
    private Vector2 velocity;
    private float minY;
    private bool isLand;
    private float existTime;
    public int movingWay;
    public float lifeTime = 15f;
    public bool fromPumpiner;
    public bool fallByBoss;
    internal bool AllowsSpecialSeed { get; set; }

    public void Fall()
    {
        fallByBoss = true;
        disabled = true;
        isLand = false;
        isSelected = false;
        existTime = 0f;
        velocity.y = 0f;
        ConveyManager.Instance?.cardsOnBelt.Remove(this);
    }
    public void Fall(Vector3 pos) { transform.position = pos; }

    protected override void Awake()
    {
        base.Awake();
        text = GetComponentInChildren<TextMeshProUGUI>(true);
        velocity = new Vector2(UnityEngine.Random.Range(-0.8f, 0.8f), 2.5f);
        minY = transform.position.y - 0.8f;
    }

    protected override void Start() => RefreshIcon();

    internal void ConfigureWorldPickup(int seedType, int seedCost)
    {
        theSeedType = seedType;
        theSeedCost = seedCost;
        minY = transform.position.y - 0.8f;
        // The source packet is authored in UI pixels. Keep the physical collider
        // and its visual packet aligned on the same small world-space rectangle.
        transform.localScale = Vector3.one * WorldScale;
        if (!TryGetComponent<Canvas>(out var canvas)) canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingLayerName = "UI";
        canvas.sortingOrder = 950;
        if (transform.Find("Cost")?.GetComponent<TMP_Text>() is TMP_Text cost) cost.text = seedCost.ToString();
        RefreshIcon();
    }

    private void RefreshIcon()
    {
        var icon = transform.Find("Icon")?.GetComponent<Image>();
        if (icon == null) return;
        var portrait = Round17MenuBindings.GetPlantPortrait(theSeedType);
        if (portrait != null) icon.sprite = portrait;
        icon.gameObject.SetActive(true);
        icon.enabled = true;
        icon.color = Color.white;
        icon.preserveAspect = true;
        icon.rectTransform.sizeDelta = new Vector2(400f, 400f);
        icon.rectTransform.localScale = Vector3.one * 0.2f;
    }

    public override void PickUp()
    {
        if (fallByBoss) return;
        base.PickUp();
        isLand = true;
    }

    internal void Consume()
    {
        isAvailable = false;
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    public void PositionUpdate()
    {
        if (isLand || movingWay != 0) return;
        float dt = Time.deltaTime;
        velocity.y -= 9.8f * dt;
        transform.Translate(velocity * dt, Space.World);
        if (transform.position.y <= minY)
        {
            Vector3 p = transform.position;
            p.y = minY;
            transform.position = p;
            isLand = true;
        }
    }

    public void PositionUpdate2()
    {
        if (isLand) return;
        float dt = Time.deltaTime;
        transform.Translate(Vector3.down * (2.5f * dt), Space.World);
        if (transform.position.y <= minY)
        {
            Vector3 p = transform.position;
            p.y = minY;
            transform.position = p;
            isLand = true;
        }
    }

    protected override void Update()
    {
        if (Board.Instance == null || GameAPP.theGameStatus != 0) return;
        if (fallByBoss)
        {
            if (Mouse.Instance != null && Mouse.Instance.theCardOnMouse == this)
                Mouse.Instance.ClearItemOnMouse(true);
            float dt = Time.deltaTime;
            velocity.y -= 9.8f * dt;
            transform.Translate(velocity * dt, Space.World);
            existTime += dt;
            if (existTime > 5f) Destroy(gameObject);
            return;
        }
        if (!isPickUp)
        {
            if (movingWay == 1) PositionUpdate2();
            else PositionUpdate();
        }

        existTime += Time.deltaTime;
        if (!isPickUp && lifeTime > 0f && existTime >= lifeTime)
        {
            if (Mouse.Instance != null && Mouse.Instance.theCardOnMouse == this)
                Mouse.Instance.ClearItemOnMouse(true);
            Destroy(gameObject);
            return;
        }
        if (lifeTime > 5f && existTime >= lifeTime - 5f)
        {
            flashTime += Time.deltaTime;
            float a = 0.55f + 0.45f * Mathf.Cos(flashTime * Mathf.PI * 2f);
            var cg = GetComponent<CanvasGroup>();
            if (cg != null) cg.alpha = a;
        }
        if (text != null && maxUsedTimes > 0)
            text.text = Mathf.Max(0, maxUsedTimes - usedTimes).ToString();
    }
}




