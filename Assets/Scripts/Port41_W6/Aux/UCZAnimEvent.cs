using UnityEngine;

public class UCZAnimEvent : MonoBehaviour
{
    public UltimateChomperZombie zombie;

    protected virtual void Start()
    {
        var a = GetComponent<Animator>(); if (a != null) a.enabled = true;
    }
    public virtual void AnimBite()
    {
        if (zombie != null) zombie.AnimBite();
    }
    public virtual void AnimShoot()
    {
        if (zombie != null) zombie.AnimShoot();
    }
    public virtual void DestoryZombie()
    {
        CreateParticle.SetParticle(11, transform.position, Mathf.Clamp(0, 0, 5));
    }
    public virtual void PlayEatSound()
    {
        GameAPP.PlaySound(8);
    }
    public virtual void PlayFallSound()
    {
        if (GameAPP.theGameStatus != 0) return;
    }
}
