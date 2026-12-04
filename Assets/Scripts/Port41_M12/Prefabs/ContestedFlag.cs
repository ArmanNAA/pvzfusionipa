using UnityEngine.Rendering;
using System.Collections.Generic;
using UnityEngine;

public class ContestedFlag : MonoBehaviour
{
    private float progress;
    private float spawnTimer;

    public GameObject plantFlag;
    public GameObject zombieFlag;
    public Board board;
    public int team;
    public int theColumn;
    public int theRow;
    public List<Zombie> zombies = new List<Zombie>();
    public List<Zombie> hypnoZombies = new List<Zombie>();

    private void FixedUpdate()
    {
        if (GameAPP.theGameStatus != 0) return;
        zombies.RemoveAll(z => z == null || z.theStatus == 1 || z.isMindControlled);
        hypnoZombies.RemoveAll(z => z == null || z.theStatus == 1 || !z.isMindControlled);
        if (plantFlag != null) plantFlag.SetActive(team == 0);
        if (zombieFlag != null) zombieFlag.SetActive(team == 1);
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision != null && collision.TryGetComponent<Zombie>(out var z))
        {
            zombies.Remove(z);
            hypnoZombies.Remove(z);
        }
    }

    public void OnUpdate()
    {
        if (GameAPP.theGameStatus != 0) return;
        float dt = Time.deltaTime;
        if (zombies.Count > hypnoZombies.Count) progress -= dt;
        else if (hypnoZombies.Count > zombies.Count) progress += dt;
        team = progress >= 0f ? 0 : 1;
        spawnTimer += dt;
        if (spawnTimer >= 6f && CreateZombie.Instance != null)
        {
            spawnTimer = 0f;
            if (team == 0) CreateZombie.Instance.SetZombieWithMindControl(theColumn, theRow, 0, transform.position.x, false);
            else CreateZombie.Instance.SetZombie(theColumn, theRow, 0, transform.position.x, false);
            CreateParticle.SetParticle((int)ParticleType.Pow, transform.position, theRow);
        }
    }

    public static ContestedFlag SetFlag(Board board, int theColumn, int theRow)
    {
        if (board == null) return null;
        float x = Mouse.Instance != null ? Mouse.Instance.GetBoxXFromColumn(theColumn) : Lawnf.GetBoxXFromColumn(theColumn);
        float y = Mouse.Instance != null ? Mouse.Instance.GetLandY(x, theRow) : Lawnf.GetBoxYFromRow(theRow);
        var go = new GameObject("ContestedFlag");
        go.transform.SetParent(board.transform, false);
        go.transform.position = new Vector3(x, y, 0f);
        var flag = go.AddComponent<ContestedFlag>();
        flag.board = board;
        flag.theColumn = theColumn;
        flag.theRow = theRow;
        var sg = go.AddComponent<SortingGroup>();
        sg.sortingLayerName = $"particle{Mathf.Clamp(theRow, 0, 5)}";
        return flag;
    }
}
