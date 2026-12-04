using UnityEngine;

public class BucketPolevaulterZombie : PolevaulterZombie
{
    [SerializeField]
    [HideInInspector]
    private float polePlantWeight;

    private Transform bucketDrop;
    private Transform upperPole;
    private Transform lowerPole;
    private Transform poleHand;
    private Vector3 poleTip;
    private Pose animatedUpperPole;
    private Pose animatedLowerPole;
    private bool polePlantRequested;
    private bool polePlanted;
    private Vector3 poleAnchor;
    private Vector3 poleOffset;
    private Quaternion poleTurn;

    protected override void Awake()
    {
        base.Awake();
        bucketDrop = transform.Find("FAF");
        upperPole = transform.Find("Zombie_polevaulter_pole");
        lowerPole = transform.Find("Zombie_polevaulter_pole2");
        poleHand = transform.Find("Zombie_polevaulter_innerhand");
        if (lowerPole != null && lowerPole.TryGetComponent<SpriteRenderer>(out var lowerRenderer) && lowerRenderer.sprite != null)
        {
            poleTip = new Vector3(lowerRenderer.sprite.bounds.min.x, 0f, 0f);
        }
    }

    public void PlantPole()
    {
        polePlantRequested = true;
    }

    protected override void OnAnimatorMove()
    {
        base.OnAnimatorMove();
        if ((polePlantRequested || polePlanted) && upperPole != null && lowerPole != null)
        {
            animatedUpperPole = new Pose(upperPole.localPosition, upperPole.localRotation);
            animatedLowerPole = new Pose(lowerPole.localPosition, lowerPole.localRotation);
        }
    }

    protected override void JumpFail()
    {
    }

    protected virtual void FirstArmorBroken()
    {
        Lawnf.ChangeSprite(theFirstArmorHealth, theFirstArmorMaxHealth, theFirstArmor);
    }

    protected override int FirstArmorTakeDamage(int theDamage)
    {
        int surplus = base.FirstArmorTakeDamage(theDamage);
        if (theFirstArmor != null)
        {
            FirstArmorBroken();
        }
        return surplus;
    }

    protected override void FirstArmorFall()
    {
        if (bucketDrop != null && theFirstArmor != null)
        {
            bucketDrop.position = theFirstArmor.transform.position;
        }
        base.FirstArmorFall();
    }

    protected override void LoseHeadEvent()
    {
        base.LoseHeadEvent();
        if (theFirstArmor != null)
        {
            FirstArmorTakeDamage(theFirstArmorHealth);
        }
    }
}
