using System.Collections.Generic;
using UnityEngine;

public class ItemPool : MonoBehaviour
{
    public static ItemPool Instance { get; private set; }

    [Header("Pool Settings")]
    [Tooltip("Her renkten/tipten sahnede üretilecek prefabları buraya ekle")]
    [SerializeField] private Item[] itemPrefabs;
    [SerializeField] private int initialSizePerType = 20;

    [Header("Hierarchy")]
    [Tooltip("Havuzdaki objelerin duracağı yer.")]
    [SerializeField] private Transform poolRoot;

    private Dictionary<ItemType, Queue<Item>> poolDictionary;
    private List<ItemType> allowedItemTypes = new List<ItemType>();

    // Warn once per level when the allowed item list is empty.
    private bool missingAllowedItemsWarningShown;

    // Warn once per type when its pool first needs to expand.
    private readonly HashSet<ItemType> poolExpansionWarnings = new HashSet<ItemType>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        InitializePool();
    }

    private void InitializePool()
    {
        poolDictionary = new Dictionary<ItemType, Queue<Item>>();

        if (poolRoot == null)
        {
            poolRoot = new GameObject("PoolRoot").transform;
            poolRoot.SetParent(transform);
        }

        if (itemPrefabs == null || itemPrefabs.Length == 0)
        {
            Debug.LogError("[ItemPool] Item prefab listesi boş!");
            return;
        }

        foreach (Item prefab in itemPrefabs)
        {
            if (prefab == null)
            {
                Debug.LogError("[ItemPool] Item Prefabs listesinde boş prefab referansı var!");
                continue;
            }

            ItemType type = prefab.Type;

            if (poolDictionary.ContainsKey(type))
            {
                Debug.LogError($"[ItemPool] {type} tipi birden fazla prefab ile tanımlanmış!");
                continue;
            }

            Queue<Item> objectPool = new Queue<Item>();

            for (int i = 0; i < initialSizePerType; i++)
            {
                Item newItem = Instantiate(prefab, poolRoot);
                newItem.gameObject.SetActive(false);
                objectPool.Enqueue(newItem);
            }

            poolDictionary.Add(type, objectPool);
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Debug.Log("[ItemPool] Item havuzları hazır.");
#endif
    }

    public void SetAllowedItems(List<ItemType> newAllowedItems)
    {
        allowedItemTypes = newAllowedItems;
        missingAllowedItemsWarningShown = false;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        int count = allowedItemTypes != null ? allowedItemTypes.Count : 0;
        Debug.Log($"[ItemPool] Bu level için izin verilen ItemType sayısı: {count}");
#endif
    }

    /// <summary>
    /// Returns a random item from the level's allowed types.
    /// Falls back to all prefabs when no types are configured.
    /// </summary>
    public Item GetRandomItem()
    {
        if (itemPrefabs == null || itemPrefabs.Length == 0)
            return null;

        if (allowedItemTypes == null || allowedItemTypes.Count == 0)
        {
            if (!missingAllowedItemsWarningShown)
            {
                Debug.LogWarning(
                    "[ItemPool] Allowed Items listesi boş. " +
                    "Tüm prefab tipleri arasından seçim yapılıyor."
                );
                missingAllowedItemsWarningShown = true;
            }

            int randomIndex = Random.Range(0, itemPrefabs.Length);
            Item prefab = itemPrefabs[randomIndex];
            return prefab != null ? GetItem(prefab.Type) : null;
        }

        ItemType randomType = allowedItemTypes[Random.Range(0, allowedItemTypes.Count)];
        return GetItem(randomType);
    }

    public Item GetItem(ItemType type)
    {
        if (poolDictionary == null || !poolDictionary.TryGetValue(type, out Queue<Item> pool))
        {
            Debug.LogError($"[ItemPool] {type} tipi için havuz bulunamadı!");
            return null;
        }

        Item itemToReuse;

        if (pool.Count > 0)
        {
            itemToReuse = pool.Dequeue();
        }
        else
        {
            if (poolExpansionWarnings.Add(type))
            {
                Debug.LogWarning($"[ItemPool] {type} havuzu genişletiliyor (bu tip için ilk uyarı).");
            }

            Item prefabToSpawn = GetPrefabByType(type);
            if (prefabToSpawn == null)
            {
                Debug.LogError($"[ItemPool] {type} prefabı bulunamadı!");
                return null;
            }

            itemToReuse = Instantiate(prefabToSpawn, poolRoot);
        }

        itemToReuse.gameObject.SetActive(true);
        itemToReuse.Initialize(type);
        return itemToReuse;
    }

    public void ReturnItem(Item item)
    {
        if (item == null)
            return;

        item.gameObject.SetActive(false);
        item.transform.position = poolRoot.position;

        if (poolDictionary != null && poolDictionary.TryGetValue(item.Type, out Queue<Item> pool))
        {
            pool.Enqueue(item);
        }
        else
        {
            Destroy(item.gameObject);
        }
    }

    private Item GetPrefabByType(ItemType type)
    {
        if (itemPrefabs == null)
            return null;

        foreach (Item prefab in itemPrefabs)
        {
            if (prefab != null && prefab.Type == type)
                return prefab;
        }

        return null;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
