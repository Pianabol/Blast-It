
using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class SpecialPoolSetup
{
    public SpecialItemType type;
    public SpecialItem prefab;

    [Min(0)]
    public int initialSize = 4;
}

public class SpecialItemPool : MonoBehaviour
{
    public static SpecialItemPool Instance { get; private set; }

    [Header("Pool Settings")]
    [SerializeField]
    private List<SpecialPoolSetup> poolSetups = new();

    [Header("Hierarchy")]
    [SerializeField]
    private Transform poolRoot;

    private readonly Dictionary<SpecialItemType, Queue<SpecialItem>>
        pools = new();

    private readonly Dictionary<SpecialItemType, SpecialItem>
        prefabs = new();

    // Prevent accidental double returns to the pool.
    private readonly HashSet<SpecialItem> activeItems = new();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (poolRoot == null)
        {
            GameObject root = new GameObject("SpecialItemPoolRoot");
            poolRoot = root.transform;
            poolRoot.SetParent(transform, false);
        }

        InitializePools();
    }

    private void InitializePools()
    {
        foreach (SpecialPoolSetup setup in poolSetups)
        {
            if (setup.type == SpecialItemType.None ||
                setup.prefab == null)
            {
                Debug.LogWarning(
                    "[SpecialItemPool] Invalid pool setup.",
                    this
                );
                continue;
            }

            if (pools.ContainsKey(setup.type))
            {
                Debug.LogWarning(
                    $"[SpecialItemPool] Duplicate type: {setup.type}",
                    this
                );
                continue;
            }

            Queue<SpecialItem> pool = new();

            pools.Add(setup.type, pool);
            prefabs.Add(setup.type, setup.prefab);

            for (int i = 0; i < setup.initialSize; i++)
            {
                SpecialItem item = CreateItem(setup.prefab);
                pool.Enqueue(item);
            }
        }

        Debug.Log(
            $"[SpecialItemPool] Initialized {pools.Count} pools."
        );
    }

    private SpecialItem CreateItem(SpecialItem prefab)
    {
        SpecialItem item = Instantiate(prefab, poolRoot);

        item.gameObject.SetActive(false);

        return item;
    }

    public SpecialItem GetItem(SpecialItemType type)
    {
        if (!pools.TryGetValue(
                type,
                out Queue<SpecialItem> pool))
        {
            Debug.LogError(
                $"[SpecialItemPool] Unregistered type: {type}"
            );
            return null;
        }

        SpecialItem item;

        if (pool.Count > 0)
        {
            item = pool.Dequeue();
        }
        else
        {
            // Expand only when necessary.
            item = CreateItem(prefabs[type]);

            Debug.LogWarning(
                $"[SpecialItemPool] Expanded {type} pool."
            );
        }

        item.Initialize(type);
        activeItems.Add(item);

        item.gameObject.SetActive(true);

        return item;
    }

    public void ReturnItem(SpecialItem item)
    {
        if (item == null)
            return;

        // Ignore duplicate or invalid returns.
        if (!activeItems.Remove(item))
        {
            Debug.LogWarning(
                "[SpecialItemPool] Item is not checked out.",
                item
            );
            return;
        }

        SpecialItemType type = item.Type;

        item.gameObject.SetActive(false);
        item.transform.localScale = Vector3.one;
        item.transform.position = poolRoot.position;

        if (pools.TryGetValue(
                type,
                out Queue<SpecialItem> pool))
        {
            pool.Enqueue(item);
        }
        else
        {
            Debug.LogError(
                $"[SpecialItemPool] Cannot return type: {type}"
            );

            Destroy(item.gameObject);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
