using UnityEngine;
using System;
using System.Collections.Generic;

public enum FruitType
{
    Apple,      // Red
    Pear,       // Yellow
    Fig,        // Pink
    Grape,      // Green
    Strawberry  // Blue
}

public class GameManager : MonoBehaviour
{
    // ── Singleton ──
    public static GameManager Instance { get; private set; }

    // ── Events (UI and other systems subscribe to these) ──
    public event Action<FruitType> OnFruitCollected;
    public event Action<FruitType> OnBirdFed;
    public event Action OnAllFruitsCollected;
    public event Action OnAllBirdsFed;

    // ── Fruit requirements (set from the assignment checklist) ──
    public Dictionary<FruitType, int> requiredFruits = new Dictionary<FruitType, int>
    {
        { FruitType.Apple,      3 },
        { FruitType.Pear,       2 },
        { FruitType.Fig,        2 },
        { FruitType.Grape,      3 },
        { FruitType.Strawberry, 2 }
    };

    // ── Runtime inventory ──
    [HideInInspector] public Dictionary<FruitType, int> collectedFruits = new Dictionary<FruitType, int>();
    [HideInInspector] public Dictionary<FruitType, int> fedFruits       = new Dictionary<FruitType, int>();

    // ── Convenience flags ──
    public bool AllFruitsCollected { get; private set; }
    public bool AllBirdsFed       { get; private set; }

    // ── Color mapping (used by multiple systems to stay consistent) ──
    public static readonly Dictionary<FruitType, Color> FruitColors = new Dictionary<FruitType, Color>
    {
        { FruitType.Apple,      Color.red },
        { FruitType.Pear,       Color.yellow },
        { FruitType.Fig,        new Color(1f, 0.41f, 0.71f) },  // Pink
        { FruitType.Grape,      Color.green },
        { FruitType.Strawberry, Color.blue }
    };

    // ── Readable names ──
    public static readonly Dictionary<FruitType, string> FruitNames = new Dictionary<FruitType, string>
    {
        { FruitType.Apple,      "Apple" },
        { FruitType.Pear,       "Pear" },
        { FruitType.Fig,        "Fig" },
        { FruitType.Grape,      "Grape" },
        { FruitType.Strawberry, "Strawberry" }
    };

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        // Initialize counters to zero for every fruit type
        foreach (FruitType ft in Enum.GetValues(typeof(FruitType)))
        {
            collectedFruits[ft] = 0;
            fedFruits[ft]       = 0;
        }

        Debug.Log("[GameManager] Initialized — Total fruits to collect: " + GetTotalRequired());
    }


    public void CollectFruit(FruitType type)
    {
        collectedFruits[type]++;
        Debug.Log("[GameManager] Collected " + FruitNames[type] +
                  " (" + collectedFruits[type] + "/" + requiredFruits[type] + ")");

        OnFruitCollected?.Invoke(type);

        // Check if ALL fruits are now collected
        if (!AllFruitsCollected && CheckAllCollected())
        {
            AllFruitsCollected = true;
            Debug.Log("[GameManager] ★ All fruits collected! Go feed the birds!");
            OnAllFruitsCollected?.Invoke();
        }
    }

    public void FeedBird(FruitType type)
    {
        if (fedFruits[type] >= requiredFruits[type])
        {
            Debug.Log("[GameManager] Already fully fed " + FruitNames[type] + " birds!");
            return;
        }

        fedFruits[type]++;
        Debug.Log("[GameManager] Fed " + FruitNames[type] +
                  " bird (" + fedFruits[type] + "/" + requiredFruits[type] + ")");

        OnBirdFed?.Invoke(type);

        if (!AllBirdsFed && CheckAllFed())
        {
            AllBirdsFed = true;
            Debug.Log("[GameManager] ★★ All birds have been fed! Assignment complete!");
            OnAllBirdsFed?.Invoke();
        }
    }

    public int GetRemainingToCollect(FruitType type)
    {
        return Mathf.Max(0, requiredFruits[type] - collectedFruits[type]);
    }

    public int GetRemainingToFeed(FruitType type)
    {
        return Mathf.Max(0, requiredFruits[type] - fedFruits[type]);
    }

    public bool HasFruitAvailable(FruitType type)
    {
        return (collectedFruits[type] - fedFruits[type]) > 0;
    }

    int GetTotalRequired()
    {
        int total = 0;
        foreach (var kv in requiredFruits) total += kv.Value;
        return total;
    }

    bool CheckAllCollected()
    {
        foreach (FruitType ft in Enum.GetValues(typeof(FruitType)))
        {
            if (collectedFruits[ft] < requiredFruits[ft]) return false;
        }
        return true;
    }

    bool CheckAllFed()
    {
        foreach (FruitType ft in Enum.GetValues(typeof(FruitType)))
        {
            if (fedFruits[ft] < requiredFruits[ft]) return false;
        }
        return true;
    }
}
