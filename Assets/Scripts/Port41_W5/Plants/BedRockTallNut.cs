using System.Collections.Generic;
using UnityEngine;

public class BedRockTallNut : WallNut
{
    protected override void Awake()
    {
        base.Awake();
        isNut = true;
        Transform sh = transform.Find("Shoot");
        if (sh == null) sh = transform.Find("shoot");
        if (sh == null && transform.Find("Shadow") == null)
        {
            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(transform, false);
        }
    }

    protected override void Start()
    {
        base.Start();
    }

    protected override void ReplaceSprite()
    {
        // The prefab provides a fixed visual and a Shadow, with no three-stage crack sprites.
    }
}
