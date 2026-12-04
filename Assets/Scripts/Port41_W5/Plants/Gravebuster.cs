using System.Collections;
using UnityEngine;

public class Gravebuster : Plant
{
    private Coroutine bust;
    private Transform graveMask;

    protected override void Start()
    {
        base.Start();
        if (anim != null && anim.runtimeAnimatorController != null)
            anim.SetTrigger("bust");
        else
            AnimBustUp();
    }

    public virtual void AnimBustUp()
    {
        if (bust != null || thePlantHealth <= 0) return;

        bust = StartCoroutine(Busting());
        GameAPP.PlaySound(132, 0.5f, 1f);
        Transform head = transform.Find("Gravebuster_head") ?? transform.Find("Head");
        if (head != null) head.gameObject.SetActive(true);
    }

    public IEnumerator Busting()
    {
        for (float elapsed = 0f; elapsed < 4.5f; elapsed += Time.deltaTime)
        {
            transform.position -= Vector3.up * (0.15f * Time.deltaTime);
            Transform mask = GetGrave(out _)?.transform.Find("mask");
            if (mask != graveMask)
            {
                RestoreGraveMask();
                graveMask = mask;
            }
            if (graveMask != null)
            {
                Vector3 origin = shadow != null ? shadow.transform.position : transform.position;
                graveMask.position = origin - Vector3.up * 0.8f;
            }
            yield return null;
        }

        GridItem grave = GetGrave(out int graveCount);
        if (grave == null)
        {
            DropReplacementCard();
        }
        else if (board.boardTag.isHammerZombie && graveCount <= 1)
        {
            InGameText.Instance?.ShowText("吞噬场上最后一个墓碑有概率导致无法通关", 3f, false);
            DropReplacementCard();
            if (board.theWave == board.theMaxWave)
                CreateZombie.Instance?.SetZombie(0, 0, 0, 9.9f);
        }
        else
        {
            Vector3 position = grave.transform.position + Vector3.up * 0.3f;
            grave.Die();
            board.gridSystem?.RemoveGrave(thePlantColumn, thePlantRow);
            CreateParticle.SetParticle(ParticleType.DirtSplat3, position, board.VisualRow(thePlantRow));
            if (!board.boardTag.isHammerZombie)
                AdvantureMission.TryAddCount(AdvantureLevel.Night2);
        }

        bust = null;
        Die(8);
    }

    private GridItem GetGrave(out int graveCount)
    {
        graveCount = 0;
        if (board == null || board.griditemArray == null) return null;

        GridItem match = null;
        for (int index = board.griditemArray.Length - 1; index >= 0; index--)
        {
            GameObject item = board.griditemArray[index];
            if (item == null || !item.TryGetComponent<GridItem>(out var grave)
                || grave.theItemType != GridItemType.Grave)
                continue;

            graveCount++;
            if (match == null && grave.theItemColumn == thePlantColumn && grave.theItemRow == thePlantRow)
                match = grave;
        }
        return match;
    }

    private void DropReplacementCard()
    {
        Vector3 origin = shadow != null ? shadow.transform.position : transform.position;
        Lawnf.SetDroppedCard(origin + Vector3.up, (MixData.PlantType)thePlantType, 0);
    }

    private void RestoreGraveMask()
    {
        if (graveMask != null)
        {
            graveMask.localPosition = Vector3.up * 3.6f;
            graveMask = null;
        }
    }

    public override void DieEvent(DieReason reason = DieReason.Default)
    {
        if (bust != null)
        {
            StopCoroutine(bust);
            bust = null;
        }
        RestoreGraveMask();
    }

    public override void OnMove(int originalColumn, int originalRow, int newColumn, int newRow)
    {
        RestoreGraveMask();
    }
}
