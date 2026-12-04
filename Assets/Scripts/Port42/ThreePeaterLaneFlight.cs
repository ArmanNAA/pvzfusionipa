using UnityEngine;

public class ThreePeaterLaneFlight : MonoBehaviour
{
    private const float flightDuration = 0.32f;

    private Plant owner;
    private Vector3 movementFrom;
    private Vector3 movementTo;
    private int destinationColumn;
    private int destinationRow;
    private float moving;
    private float checkTimer;

    private void Start()
    {
        owner = GetComponent<Plant>();
    }

    private bool Valid(Zombie z)
    {
        if (z == null || z.isMindControlled || z.IsAwaitingVisibleEntrance) return false;
        if (!Lawnf.ThrowLandStatus(z.theStatus)) return false;

        Transform zAnchor = z.shadow != null ? z.shadow.transform : z.transform;
        Transform oAnchor = owner.shadow != null ? owner.shadow.transform : owner.transform;
        float entrance = IOSDisplayAdapter.UsesLetterbox
            ? Mathf.Max(9.2f, CreateZombie.GetDefaultEntranceX(owner.board) + 0.05f)
            : 9.2f;
        return zAnchor.position.x > oAnchor.position.x && zAnchor.position.x < entrance;
    }

    private void LateUpdate()
    {
        if (owner == null || !owner.IsPlantActive() || owner.IsCrashedState || owner.board == null || owner.board.isScaredyDream)
            return;

        if (moving > 0f)
        {
            if (owner.thePlantColumn != destinationColumn || owner.thePlantRow != destinationRow)
            {
                moving = 0f;
                return;
            }

            moving = Mathf.Max(0f, moving - Time.deltaTime);
            float u = Mathf.Clamp01(1f - moving / flightDuration);
            float eased = u * u * (3f - 2f * u);
            transform.position = Vector3.Lerp(movementFrom, movementTo, eased);
            return;
        }

        checkTimer -= Time.deltaTime;
        if (checkTimer > 0f) return;
        if (Mouse.Instance != null && Mouse.Instance.thePlantOnGlove == owner.gameObject) return;

        checkTimer = 0.25f;

        foreach (GameObject item in owner.board.zombieArray)
        {
            if (item != null && item.TryGetComponent<Zombie>(out var z) && Valid(z) && Mathf.Abs(z.theZombieRow - owner.thePlantRow) <= 1)
                return;
        }

        int bestRow = -1;
        int bestDist = int.MaxValue;
        foreach (GameObject item in owner.board.zombieArray)
        {
            if (item == null || !item.TryGetComponent<Zombie>(out var z) || !Valid(z)) continue;
            for (int r = 0; r < owner.board.roadNum; r++)
            {
                if (r == owner.thePlantRow) continue;
                if (Mathf.Abs(r - z.theZombieRow) > 1) continue;
                int dist = Mathf.Abs(r - owner.thePlantRow);
                if (dist < bestDist && CreatePlant.Instance != null && CreatePlant.Instance.CheckBox(owner.thePlantColumn, r, owner.thePlantType))
                {
                    bestDist = dist;
                    bestRow = r;
                }
            }
        }

        if (bestRow < 0 || CreatePlant.Instance == null) return;

        Vector3 prevPos = transform.position;
        GameObject moved = CreatePlant.Instance.SetPlant(owner.thePlantColumn, bestRow, owner.thePlantType, owner.gameObject);
        if (moved == null) return;

        movementFrom = prevPos;
        movementTo = transform.position;
        destinationColumn = owner.thePlantColumn;
        destinationRow = owner.thePlantRow;
        moving = flightDuration;
        transform.position = prevPos;
    }
}
