
using System;
using System.Collections.Generic;
using UnityEngine;

public class VFXManager : MonoBehaviour
{
    public static VFXManager Instance { get; private set; }

    [Serializable]
    private class VFXEntry
    {
        public VFXType type;
        public PooledVFX prefab;

        [Min(0)] public int initialSize = 4;
        [Min(1)] public int maxSize = 10;
    }

    private class VFXPool
    {
        public PooledVFX prefab;
        public int maxSize;
        public int totalCreated;

        public readonly Queue<PooledVFX> available = new();
        public readonly HashSet<PooledVFX> active = new();
    }

    [Header("Pool Parent")]
    [SerializeField] private Transform poolRoot;

    [Header("Registered Effects")]
    [SerializeField] private List<VFXEntry> effects = new();

    private readonly Dictionary<VFXType, VFXPool> pools = new();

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
            Debug.LogError("[VFXManager] PoolRoot is missing!");
            enabled = false;
            return;
        }

        InitializePools();
    }

    private void InitializePools()
    {
        foreach (VFXEntry entry in effects)
        {
            if (entry.type == VFXType.None ||
                entry.prefab == null)
            {
                Debug.LogWarning(
                    "[VFXManager] Invalid VFX entry.", this);
                continue;
            }

            if (pools.ContainsKey(entry.type))
            {
                Debug.LogWarning(
                    $"[VFXManager] Duplicate effect: {entry.type}");
                continue;
            }

            VFXPool pool = new VFXPool
            {
                prefab = entry.prefab,
                maxSize = Mathf.Max(1, entry.maxSize)
            };

            pools.Add(entry.type, pool);

            int count = Mathf.Min(
                entry.initialSize,
                pool.maxSize
            );

            for (int i = 0; i < count; i++)
            {
                PooledVFX instance = CreateInstance(pool);
                pool.available.Enqueue(instance);
            }
        }
    }

    private PooledVFX CreateInstance(VFXPool pool)
    {
        PooledVFX instance = Instantiate(
            pool.prefab,
            poolRoot
        );

        instance.gameObject.SetActive(false);

        instance.Initialize(
            fx => ReturnToPool(pool, fx)
        );

        pool.totalCreated++;

        return instance;
    }

    public bool Play(VFXType type, Vector3 worldPosition)
    {
        if (!pools.TryGetValue(type, out VFXPool pool))
        {
            Debug.LogWarning(
                $"[VFXManager] Effect not registered: {type}");
            return false;
        }

        PooledVFX instance;

        if (pool.available.Count > 0)
        {
            instance = pool.available.Dequeue();
        }
        else if (pool.totalCreated < pool.maxSize)
        {
            instance = CreateInstance(pool);
        }
        else
        {
            // Skip extra particles instead of exceeding
            // the configured pool capacity.
            return false;
        }

        pool.active.Add(instance);

        instance.transform.SetPositionAndRotation(
            worldPosition,
            Quaternion.identity
        );

        instance.gameObject.SetActive(true);
        instance.Play();

        return true;
    }

    private void ReturnToPool(
        VFXPool pool,
        PooledVFX instance)
    {
        if (!pool.active.Remove(instance))
            return;

        instance.gameObject.SetActive(false);
        pool.available.Enqueue(instance);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
