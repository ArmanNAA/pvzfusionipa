using System.Collections.Generic;
using UnityEngine;
using PlantType = MixData.PlantType;

public class MixBomb : Plant
{
    private static readonly Dictionary<int, (int Left, int Right, int Result)> Recipes =
        new Dictionary<int, (int, int, int)>
        {
            { 14, (1030, 1030, 1161) },
            { 25, (1098, 1164, 1169) },
            { 5, (5, 5, 1174) },
            { 19, (15, 15, 1175) },
            { 28, (32, 32, 1132) },
            { 1027, (3, 3, 1266) },
            { 1070, (6, 6, 1300) },
            { 26, (26, 26, 1342) },
            { 990, (990, 990, 977) },
            { 17, (1060, 1060, 1487) }
        };

    private bool resolved;

    protected override void Awake()
    {
        if (transform.Find("Shadow") == null)
        {
            var anchor = new GameObject("Shadow");
            anchor.transform.SetParent(transform, false);
        }
        base.Awake();
        this.SetAttributeCountdown(2f);
    }

    public virtual void AnimExplode() => AttributeEvent();

    public override void AttributeEvent()
    {
        if (resolved || board == null || GameAPP.theGameStatus != 0) return;
        resolved = true;
        Vector3 position = shadow != null ? shadow.transform.position : transform.position;
        Die((int)DieReason.ByMix);
        CreateParticle.SetParticle(ParticleType.RandomCloud, position + Vector3.up * .5f, thePlantRow);

        bool fused = false;
        foreach (var middle in Lawnf.Get1x1Plants(thePlantColumn, thePlantRow))
        {
            if (middle == null || middle == this || middle.board != board || middle.thePlantHealth <= 0 ||
                !Recipes.TryGetValue(middle.thePlantType, out var recipe)) continue;
            Plant left = Lawnf.GetCertainPlant(thePlantColumn - 1, thePlantRow, recipe.Left);
            Plant right = Lawnf.GetCertainPlant(thePlantColumn + 1, thePlantRow, recipe.Right);
            if (left == null || right == null || left.board != board || right.board != board ||
                left.thePlantHealth <= 0 || right.thePlantHealth <= 0)
            {
                InGameText.Instance?.ShowText(
                    $"从左到右摆放 {Lawnf.GetName(recipe.Left)}、{Lawnf.GetName(middle.thePlantType)}、{Lawnf.GetName(recipe.Right)}", 5f);
                continue;
            }

            Vector3 cardPosition = middle.shadow != null ? middle.shadow.transform.position : middle.transform.position;
            if (Lawnf.SetDroppedCard(cardPosition + Vector3.up, (PlantType)recipe.Result, 0) == null)
                continue;
            fused = true;
            left.Die();
            right.Die();
            middle.Die();
            GameAPP.PlaySound(125, .5f, 1f);
        }

        if (!fused) Lawnf.SetDroppedCard(position + Vector3.up, PlantType.MixBomb, 0);
    }
}
