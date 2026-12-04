using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using PlantType = MixData.PlantType;

[Serializable]
public class ZombieSpawnData
{
    public ZombieType zombieType;
    public int row;
}

[Serializable]
public class OrderedSpawn
{
    public int wave;
    public List<ZombieType> zombies = new List<ZombieType>();
    public List<ZombieSpawnData> zombiesWithRow = new List<ZombieSpawnData>();
    public List<ZombieSpawnData> Zombies
    {
        get
        {
            zombiesWithRow ??= new List<ZombieSpawnData>();
            // Current iOS saves also write a type-only editor mirror.
            if (zombiesWithRow.Count == 0 && zombies != null)
            {
                foreach (var type in zombies)
                    zombiesWithRow.Add(new ZombieSpawnData { zombieType = type, row = -1 });
                zombies.Clear();
            }
            return zombiesWithRow;
        }
    }
}

[Serializable]
public class ScaryPotData
{
    public int theColumn;
    public int theRow;
    public GridItemType itemType;
    public PlantType thePlantType;
    public ZombieType theZombieType;
}

[Serializable]
public class ZombieData
{
    public ZombieType theZombieType;
    public int theAttackDamage;
    public int theMaxHealth;
    public float theSpeed;
}

public enum DieReason
{
    Default = 0,
    ByWheat = 1,
    ByMix = 2,
    ByDisMix = 3,
    ByLevelUp = 4,
    BySteal = 5,
    ByBejeweled = 6,
    ByShovel = 7,
    BySelf = 8,
    ByFreeze = 9,
    Hid = 10,
    CrashInWater = 11,
    Crash = 12,
    Wheel = 13,
}

public class MultipleChoiceOptionData
{
    public string title;
    public string text;
    public UnityAction call;
    public PlantType plantType;
    public ZombieType zombieType;

    public MultipleChoiceOptionData(string title, string text, UnityAction call, PlantType plantType = (PlantType)254, ZombieType zombieType = (ZombieType)(-1))
    {
        this.title = title;
        this.text = text;
        this.call = call;
        this.plantType = plantType;
        this.zombieType = zombieType;
    }
}

public class MaLiangRecognitionResult
{
    public sealed class Candidate
    {
        public byte kind;
        public int type;
        public bool isZombie => kind == 1;
        public PlantType plantType => isZombie ? PlantType.Nothing : (PlantType)type;
        public ZombieType zombieType => isZombie ? (ZombieType)type : ZombieType.Nothing;
        public string enumName;
        public string name;
        public float similarity;
    }

    public sealed class Appearance
    {
        public bool valid;
        internal bool hasPrecomputedStrength;
        public float strength;
        public float body;
        public float structure;
        public float density;
        public float colorPresence;
        public float healthMultiplier = 1f;
        public float damageMultiplier = 1f;
        public float speedMultiplier = 1f;

        internal void UpdateStrength(float similarity)
        {
            strength = Mathf.Clamp(1f + 4f * (0.55f * similarity + 0.2f * body
                + 0.15f * structure + 0.1f * colorPresence), 1f, 5f);
        }
    }

    public Candidate[] candidates = Array.Empty<Candidate>();
    public Appearance appearance = new Appearance();
    public bool recognized;
    public string rejectionReason = string.Empty;
    public string message = string.Empty;
    public string model = string.Empty;
    public int[] ambiguousPlantTypes = Array.Empty<int>();
    public PlantType plantType = PlantType.Nothing;
    public ZombieType zombieType = ZombieType.Nothing;
    public bool isZombie;
    public int Type => isZombie ? (int)zombieType : (int)plantType;
    public float score;
    public float similarity => score;
    public float strength => appearance.strength;

    public Candidate[] GetTopCandidates(int count)
    {
        int length = Mathf.Clamp(count, 0, candidates.Length);
        if (length == 0) return Array.Empty<Candidate>();
        var result = new Candidate[length];
        Array.Copy(candidates, result, length);
        return result;
    }

    public void SelectCandidate(Candidate candidate)
    {
        if (!appearance.valid || candidate == null || Array.IndexOf(candidates, candidate) < 0) return;
        recognized = true;
        isZombie = candidate.isZombie;
        plantType = candidate.plantType;
        zombieType = candidate.zombieType;
        score = candidate.similarity;
        if (!appearance.hasPrecomputedStrength)
            appearance.UpdateStrength(score);
    }
}

public class SpawnZombieConfig
{
    public Dictionary<ZombieType, (int minWave, int maxWave)> minWaveSpawnConfig = new Dictionary<ZombieType, (int, int)>();
}

public class CardSlotManager
{
    public int maxCardCount = 10;
    public List<CardUI> cards = new List<CardUI>();
    public void Clear() => cards.Clear();

    public void ClearAll()
    {
        for (int i = 0; i < cards.Count; i++)
        {
            if (cards[i] != null) UnityEngine.Object.Destroy(cards[i].gameObject);
        }
        cards.Clear();
    }

    public bool AddCard(CardUI card)
    {
        if (card == null)
        {
            Debug.LogWarning("[CardSlotManager] 尝试添加空卡牌");
            return false;
        }
        if (cards.Count >= maxCardCount) return false;
        return AddCardAtIndex(card, cards.Count);
    }

    public bool AddCardAtIndex(CardUI card, int index)
    {
        if (card == null) return false;
        int clamped = Mathf.Clamp(index, 0, cards.Count);
        cards.Insert(clamped, card);
        return true;
    }

    public bool RemoveCard(CardUI card)
    {
        if (card == null) return false;
        bool removed = cards.Remove(card);
        if (removed) ShiftCardsForward();
        return removed;
    }

    public void ShiftCardsForward()
    {
        cards.RemoveAll(c => c == null);
    }

    public void SetMaxCardCount(int count)
    {
        maxCardCount = UnityEngine.Mathf.Max(1, count);
    }

    public bool DeleteCard(CardUI card)
    {
        if (card == null) return false;
        bool removed = cards.Remove(card);
        if (removed)
        {
            card.gameObject.SetActive(false);
            ShiftCardsForward();
            UnityEngine.Object.Destroy(card.gameObject);
        }
        return removed;
    }

    public void SynchronizeCards(System.Collections.Generic.IList<CardUI> newCards)
    {
        cards.Clear();
        if (newCards == null) return;
        for (int i = 0; i < newCards.Count; i++)
            if (newCards[i] != null) cards.Add(newCards[i]);
    }

}

public class MaLiangDrawingSprite : MonoBehaviour
{
    public int RequestRevision { get; private set; }
    public int BeginRequest() => ++RequestRevision;
}

public class NutCannon_bullet : MonoBehaviour
{
    public PlantType thePlantType;

    private float maxX;
    private float minX;
    private float maxY;
    private float minY;
    private int damage = 120;
    private float moveSpeed = 10f;
    private bool launched;
    private BoxCollider2D col;
    private Rigidbody2D rb;

    private void Start()
    {
        if (transform.childCount > 0)
            col = transform.GetChild(0).GetComponent<BoxCollider2D>();
        if (col == null) col = GetComponent<BoxCollider2D>();
        if (col != null) col.isTrigger = true;

        rb = GetComponent<Rigidbody2D>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody2D>();
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.isKinematic = true;

        var board = Board.Instance;
        if (board != null)
        {
            minX = board.SceneLayout != null ? board.SceneLayout.Bounds.xMin - 2f : -10f;
            maxX = board.SceneLayout != null ? board.SceneLayout.Bounds.xMax + 2f : 12f;
            if (Mouse.Instance != null)
            {
                minY = Mouse.Instance.GetLandY(transform.position.x, -1) - 0.5f;
                maxY = Mouse.Instance.GetLandY(transform.position.x, Mathf.Max(0, board.roadNum - 1));
            }
            if (board.boardTag.rogueShooting)
            {
                damage = Mathf.Max(120, damage * 10);
            }
        }
        launched = true;
    }

    public void Launch()
    {
        launched = true;
    }

    private void FixedUpdate()
    {
        if (!launched || GameAPP.theGameStatus != 0) return;

        Vector3 euler = transform.eulerAngles;
        if (euler.z > 180f) euler.z -= 360f;
        Vector2 dir = Lawnf.GetVectorFromQuaternion(transform.rotation);
        if (dir.sqrMagnitude < 1e-5f) dir = Vector2.right;
        if (rb != null) rb.velocity = dir.normalized * moveSpeed;

        Vector3 pos = transform.position;
        if ((pos.y > maxY && dir.y > 0f) || (pos.y < minY && dir.y < 0f))
        {
            Vector3 e = transform.eulerAngles;
            transform.eulerAngles = new Vector3(e.x, e.y, -e.z);
        }
        if (pos.x < minX || pos.x > maxX)
            Die();
    }

    private void Die()
    {
        Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!launched || collision == null) return;
        if (!BulletHitFilter.TryResolveZombie(collision, out var zombie) || zombie.isMindControlled || zombie.theStatus == 1)
            return;

        zombie.TakeDamage(4, damage);
        if (col != null) Physics2D.IgnoreCollision(col, collision);
        GameAPP.PlaySound(UnityEngine.Random.Range(0, 3), 0.5f, 1f);

        Vector3 e = transform.eulerAngles;
        transform.eulerAngles = new Vector3(e.x, e.y, -e.z);
        float zAngle = Mathf.Repeat(transform.eulerAngles.z, 360f);
        if (zAngle > 30f && zAngle < 330f)
            transform.eulerAngles = new Vector3(e.x, e.y, zAngle < 180f ? 30f : 330f);

        var board = zombie.board ?? Board.Instance;
        if (board != null && board.boardAction != null)
        {
            int typeId = (int)thePlantType;
            if (typeId == 1003)
                board.boardAction.CreateCherryExplode(zombie.Position, zombie.theZombieRow, damage: damage, fromType: typeId);
            else if (typeId == 1147)
            {
                if (zombie.CurrentAllHealth < zombie.TotalAllHealth / 2)
                    zombie.SetMindControl(0);
            }
            else if (typeId == 1189)
                zombie.SetFreeze(4f);
            else if (typeId == 1235)
                board.boardAction.CreateFireLine(zombie.theZombieRow, damage: damage, fromType: typeId);
            else if (typeId == 1236)
                board.boardAction.SetDoom(zombie.Column, zombie.theZombieRow, false, damage: damage, fromType: typeId);
        }
    }
}

