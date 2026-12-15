using System.Collections.Generic;
using UnityEngine;

namespace PowerUpsSystem
{
    public class UpgradeShopUI : MonoBehaviour
    {
        [Header("Shop UI References")]
        [SerializeField] private Transform contentParent;
        [SerializeField] private UpgradeItemUI itemPrefab;
        [SerializeField] private List<PowerUpUpgradeData> upgradesToDisplay = new();
        [SerializeField] private bool clearExistingChildren = true;

        private readonly List<UpgradeItemUI> spawnedItems = new();
        private bool hasBuilt;

        private void Start()
        {
            BuildUpgradeList();
        }

        private void OnEnable()
        {
            if (hasBuilt)
            {
                RefreshAll();
            }
        }

        public void BuildUpgradeList()
        {
            if (contentParent == null || itemPrefab == null)
            {
                Debug.LogWarning("[UpgradeShopUI] contentParent or itemPrefab is not assigned.");
                return;
            }

            if (clearExistingChildren)
            {
                for (int i = contentParent.childCount - 1; i >= 0; i--)
                {
                    Destroy(contentParent.GetChild(i).gameObject);
                }
            }

            spawnedItems.Clear();

            IReadOnlyList<PowerUpUpgradeData> sourceList = upgradesToDisplay;
            if ((sourceList == null || sourceList.Count == 0) && UpgradesManager.Instance != null)
            {
                sourceList = UpgradesManager.Instance.AllUpgrades;
            }

            if (sourceList != null)
            {
                foreach (PowerUpUpgradeData data in sourceList)
                {
                    if (data == null)
                    {
                        continue;
                    }

                    UpgradeItemUI itemUI = Instantiate(itemPrefab, contentParent);
                    itemUI.Setup(data);
                    spawnedItems.Add(itemUI);
                }
            }

            hasBuilt = true;
        }

        public void RefreshAll()
        {
            foreach (UpgradeItemUI item in spawnedItems)
            {
                if (item != null)
                {
                    item.RefreshUI();
                }
            }
        }
    }
}
