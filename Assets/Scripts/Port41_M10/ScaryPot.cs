using System;
using UnityEngine;

public class ScaryPot : GridItem
{
    public int thePlantType = -1;
    public int theZombieType = -1;
    public SpriteRenderer iconSprite;
    public SpriteRenderer back;

    private bool hitScheduled;
    private bool clueReleased;
    public override bool BlocksPlanting => !clueReleased && base.BlocksPlanting;
    private Animator revealAnimator;
    private static readonly int ShowContents = Animator.StringToHash("show");

    public event Action<ScaryPot> Opened;

    protected override void Start()
    {
        base.Start();
        if (itemType == 0)
        {
            theItemType = GridItemType.ScaryPot;
            itemType = (int)GridItemType.ScaryPot;
        }

        if (iconSprite == null || TryGetComponent<MinesweeperCell>(out _)) return;
        revealAnimator = GetComponent<Animator>();
        if (thePlantType >= 0)
            SetTheSprite((MixData.PlantType)thePlantType);
        else
            SetTheSprite((ZombieType)theZombieType);
        Update();
    }

    protected override void Update()
    {
        if (board == null || revealAnimator == null || IsRetiring ||
            GameAPP.theGameStatus != (int)GameAPP.GameStatus.InGame) return;

        bool show = false;
        if (!board.boardTag.pvpScaryPot)
        {
            show = board.boardTag.allScaryPotShow;
            if (!show)
            {
                foreach (var plant in Lawnf.Get3x3Plants(theItemColumn, theItemRow))
                {
                    if (plant == null || !TypeMgr.IsPlantern(plant.thePlantType)) continue;
                    show = true;
                    break;
                }
            }
        }
        revealAnimator.SetBool(ShowContents, show);
    }

    public void SetTheSprite(MixData.PlantType type)
    {
        SetSprite((int)type >= 0 ? Round17MenuBindings.GetPlantPortrait((int)type) : null);
    }

    public void SetTheSprite(ZombieType type)
    {
        var portrait = (int)type >= 0 ? ZombiePreview.FindPortrait(GameAPP.preZombiePrefab[(int)type]) : null;
        if (portrait == null && (int)type >= 0)
            portrait = ZombiePreview.FindPortrait(GameAPP.zombiePrefab[(int)type]);
        SetSprite(portrait != null ? portrait.sprite : null);
    }

    private void SetSprite(Sprite sprite)
    {
        if (iconSprite == null) return;
        if (!ZombiePreview.HasRenderableGeometry(sprite))
        {
            iconSprite.sprite = null;
            return;
        }

        iconSprite.sprite = sprite;
        if (back == null || back.sprite == null) return;
        var icon = iconSprite.transform;
        Vector2 size = sprite.bounds.size;
        Vector2 area = Vector2.Scale(back.sprite.bounds.size, back.transform.localScale);
        if (size.x <= 0f || size.y <= 0f || area.x <= 0f || area.y <= 0f) return;

        float scale = Mathf.Min(area.x / size.x, area.y / size.y);
        icon.localScale = new Vector3(scale, scale, icon.localScale.z);
        Vector2 pivot = new Vector2(sprite.pivot.x / sprite.rect.width, sprite.pivot.y / sprite.rect.height);
        Vector2 position = (Vector2)back.transform.position + (pivot - Vector2.one * 0.5f) * 0.4f;
        icon.position = new Vector3(position.x, position.y, icon.position.z);
    }

    private void OnMouseDown()
    {
        if (M16WorldPointer.TouchCount != 0 || !M16WorldPointer.TryGetPressedLawnPointer(out _, out _)
            || (Mouse.Instance != null && Mouse.Instance.theItemOnMouse != null)
            || TryGetComponent<MinesweeperCell>(out _)) return;
        Hitted();
    }

    public void Hitted()
    {
        if (IsRetiring || hitScheduled) return;
        if (!Application.isPlaying || TryGetComponent<MinesweeperCell>(out _))
        {
            Die();
            return;
        }

        hitScheduled = true;
        var hammer = Resources.Load<GameObject>("_other/gamehammer/Hammer");
        if (hammer != null)
            Instantiate(hammer, transform.position + new Vector3(0.2f, 0.3f, 0f), Quaternion.identity, transform);
        GameAPP.PlaySound(SoundType.Swing);
        Invoke(nameof(OnHitted), 0.25f);
    }

    public void OnHitted()
    {
        if (TryGetComponent<MinesweeperCell>(out var cell) && cell.IsFlagged)
        {
            InGameText.Instance?.ShowText("该格子已被标记，若想扫雷请移除上方的植物", 5f, -400f);
            return;
        }
        if (!IsRetiring) Die();
    }

    public override void Die()
    {
        if (TryGetComponent<MinesweeperCell>(out var cell))
        {
            cell.ManualReveal();
            return;
        }
        base.Die();
    }

    internal void RevealMinesweeperClue()
    {
        if (clueReleased) return;
        clueReleased = true;
        if (Application.isPlaying)
        {
            GameAPP.PlaySound(SoundType.VaseBreaking);
            ScatterFragments();
        }
        // The cell and its hitbox remain available for chording after the vase opens.
        foreach (var sprite in GetComponentsInChildren<SpriteRenderer>(true))
            sprite.enabled = false;
        if (board != null && thePlantType >= 0)
            ReleasePlant();
    }

    protected override void DieEvent()
    {
        if (Application.isPlaying)
        {
            GameAPP.PlaySound((int)SoundType.VaseBreaking);
            ScatterFragments();
        }

        if (board != null)
        {
            if (thePlantType >= 0 && GameAPP.plantPrefab[thePlantType] != null)
                ReleasePlant();
            else if (theZombieType >= 0 && board.createZombie != null && GameAPP.zombiePrefab[theZombieType] != null)
            {
                float x = transform.position.x;
                if (theItemType == GridItemType.ScaryPot_hypnoZombie)
                    board.createZombie.SetZombieWithMindControl(0, theItemRow, theZombieType, x);
                else
                    board.createZombie.SetZombie(0, theItemRow, theZombieType, x);
            }
        }
        if (Application.isPlaying) ScaryPotLevel.ScheduleGloveUnlock(board);
        ScaryPotLevel.TryHandleVictory(board);
        Opened?.Invoke(this);
    }

    private void ReleasePlant()
    {
        if (TryGetComponent<MinesweeperCell>(out _))
        {
            board.createPlant?.SetPlant(theItemColumn, theItemRow, thePlantType, isFreeSet: true);
            return;
        }

        Action<Plant> afterPlant = null;
        if (theItemType == GridItemType.ScaryPot_obsidian)
            afterPlant = ReinforcePlant;
        Lawnf.SetDroppedCard(transform.position, (MixData.PlantType)thePlantType, 0, afterPlant);
    }

    private static void ReinforcePlant(Plant plant)
    {
        if (plant == null) return;
        plant.thePlantMaxHealth = Mathf.Max(1000, plant.thePlantMaxHealth);
        plant.Recover(plant.thePlantMaxHealth);
        plant.Timers[(int)PlantTimer.IronCurtain] = 3f;
    }

    private void ScatterFragments()
    {
        foreach (var source in GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (!source.name.StartsWith("Vase_chunk", StringComparison.Ordinal) || !ZombiePreview.HasRenderableGeometry(source.sprite))
                continue;
            var fragment = new GameObject(source.name);
            fragment.transform.SetParent(board != null ? board.transform : null);
            fragment.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
            var scale = source.transform.lossyScale;
            // Preserve the art scale even when the board uses a parent transform.
            if (fragment.transform.parent != null)
            {
                var parentScale = fragment.transform.parent.lossyScale;
                if (Mathf.Abs(parentScale.x) > 0.001f && Mathf.Abs(parentScale.y) > 0.001f && Mathf.Abs(parentScale.z) > 0.001f)
                    scale = new Vector3(scale.x / parentScale.x, scale.y / parentScale.y, scale.z / parentScale.z);
            }
            fragment.transform.localScale = scale;
            var renderer = fragment.AddComponent<SpriteRenderer>();
            renderer.sprite = source.sprite;
            renderer.sharedMaterial = source.sharedMaterial;
            renderer.color = source.color;
            renderer.sortingLayerID = source.sortingLayerID;
            renderer.sortingOrder = source.sortingOrder;
            var body = fragment.AddComponent<Rigidbody2D>();
            body.velocity = new Vector2(UnityEngine.Random.Range(-1.75f, 1.75f), UnityEngine.Random.Range(1.5f, 3f));
            body.angularVelocity = UnityEngine.Random.Range(-120f, 120f);
            Destroy(fragment, 0.65f);
        }
    }
}
