using System;
using System.Collections.Generic;
using UnityEngine;

namespace PowerUpsSystem
{
    [Serializable]
    public class PowerUpSpawnEntry
    {
        public GameObject prefab;
        [Min(0f)] public float weight = 1f;
    }

    public class PowerUpSpawnPoint : MonoBehaviour
    {
        [Header("Spawn Settings")]
        [SerializeField, Range(0f, 1f)] private float spawnChance = 0.35f;
        [SerializeField] private List<PowerUpSpawnEntry> powerUpEntries = new();
        [SerializeField] private Vector3 localSpawnOffset = Vector3.zero;
        [SerializeField] private bool reuseSpawnedInstances = true;

        private readonly Dictionary<GameObject, GameObject> pooledInstances = new();
        private GameObject activeInstance;

        private void OnEnable()
        {
            if(powerUpEntries.Count <= 0)
            {
                powerUpEntries.AddRange(PowerUpManager.Instance.powerUpEntries);
            }

            DespawnActive();

            if (powerUpEntries == null || powerUpEntries.Count == 0)
            {
                return;
            }

            if (UnityEngine.Random.value > spawnChance)
            {
                return;
            }

            GameObject selectedPrefab = PickWeightedPrefab();
            if (selectedPrefab == null)
            {
                return;
            }

            activeInstance = GetOrCreateInstance(selectedPrefab);
            if (activeInstance != null)
            {
                activeInstance.transform.SetParent(transform, false);
                activeInstance.transform.localPosition = localSpawnOffset;
                activeInstance.transform.localRotation = Quaternion.identity;
                activeInstance.SetActive(true);
            }
        }

        private void OnDisable()
        {
            DespawnActive();
        }

        private void DespawnActive()
        {
            if (activeInstance == null)
            {
                return;
            }

            if (reuseSpawnedInstances)
            {
                activeInstance.SetActive(false);
            }
            else
            {
                Destroy(activeInstance);
            }

            activeInstance = null;
        }

        private GameObject GetOrCreateInstance(GameObject prefab)
        {
            if (reuseSpawnedInstances)
            {
                if (pooledInstances.TryGetValue(prefab, out GameObject cached) && cached != null)
                {
                    return cached;
                }

                GameObject created = Instantiate(prefab, transform);
                created.SetActive(false);
                pooledInstances[prefab] = created;
                return created;
            }

            return Instantiate(prefab, transform);
        }

        private GameObject PickWeightedPrefab()
        {
            float totalWeight = 0f;
            foreach (PowerUpSpawnEntry entry in powerUpEntries)
            {
                if (entry != null && entry.prefab != null && entry.weight > 0f)
                {
                    totalWeight += entry.weight;
                }
            }

            if (totalWeight <= 0f)
            {
                return null;
            }

            float roll = UnityEngine.Random.Range(0f, totalWeight);
            foreach (PowerUpSpawnEntry entry in powerUpEntries)
            {
                if (entry == null || entry.prefab == null || entry.weight <= 0f)
                {
                    continue;
                }

                roll -= entry.weight;
                if (roll <= 0f)
                {
                    return entry.prefab;
                }
            }

            return null;
        }
    }
}
