using System;
using UnityEngine;

namespace PowerUpsSystem
{
    public class PowerUpEffectsManager : MonoBehaviour
    {
        public static PowerUpEffectsManager Instance { get; private set; }

        [Header("Coffee Pot Defaults")]
        [SerializeField] private string defaultCoffeePotID = "coffee_pot";
        [SerializeField, Min(0.1f)] private float fallbackDuration = 5f;
        [SerializeField, Min(1)] private int fallbackMultiplier = 2;
        [SerializeField] private Sprite fallbackCoffeePotIcon;

        [Header("Magnet Defaults (Mobile Optimized)")]
        [SerializeField] private string defaultMagnetID = "magnet";
        [SerializeField, Min(0.1f)] private float fallbackMagnetDuration = 8f;
        [SerializeField, Min(1f)] private float magnetRadius = 12f;
        [SerializeField, Min(1f)] private float magnetPullSpeed = 35f;
        [SerializeField, Min(0f)] private float magnetBehindMargin = 2f;
        [SerializeField, Min(0.05f)] private float magnetCollectDistance = 0.45f;
        [SerializeField] private Vector3 magnetTargetOffset = new(0f, 1f, 0f);
        [SerializeField] private Sprite fallbackMagnetIcon;

        private bool isCoffeePotActive;
        private string activeCoffeePotID;
        private float coffeePotRemainingTime;
        private float coffeePotTotalDuration;
        private int coffeePotCurrentMultiplier = 1;
        private Sprite activeCoffeePotIcon;

        private bool isMagnetActive;
        private string activeMagnetID;
        private float magnetRemainingTime;
        private float magnetTotalDuration;
        private Sprite activeMagnetIcon;
        private float magnetRadiusSqr;
        private float magnetCollectDistanceSqr;
        private Transform cachedPlayerTransform;

        public bool IsCoffeePotActive => isCoffeePotActive;
        public string ActiveCoffeePotID => activeCoffeePotID;
        public float CoffeePotRemainingTime => coffeePotRemainingTime;
        public float CoffeePotTotalDuration => coffeePotTotalDuration;
        public int CoffeePotCurrentMultiplier => coffeePotCurrentMultiplier;
        public Sprite ActiveCoffeePotIcon => activeCoffeePotIcon;

        public bool IsMagnetActive => isMagnetActive;
        public string ActiveMagnetID => activeMagnetID;
        public float MagnetRemainingTime => magnetRemainingTime;
        public float MagnetTotalDuration => magnetTotalDuration;
        public Sprite ActiveMagnetIcon => activeMagnetIcon;

        public event Action<string, Sprite, float, int> OnPowerUpStarted;
        public event Action<string, float, float> OnPowerUpTick;
        public event Action<string> OnPowerUpEnded;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            if (transform.parent == null)
            {
                DontDestroyOnLoad(gameObject);
            }
        }

        private void Update()
        {
            if (!isCoffeePotActive && !isMagnetActive)
            {
                return;
            }

            if (ChunkManager.instance != null && !ChunkManager.instance.startGame)
            {
                ResetAllEffects();
                return;
            }

            float dt = Time.deltaTime;

            if (isCoffeePotActive)
            {
                coffeePotRemainingTime -= dt;

                if (coffeePotRemainingTime <= 0f)
                {
                    EndCoffeePotEffect();
                }
                else
                {
                    OnPowerUpTick?.Invoke(activeCoffeePotID, coffeePotRemainingTime, coffeePotTotalDuration);
                }
            }

            if (isMagnetActive)
            {
                magnetRemainingTime -= dt;

                if (magnetRemainingTime <= 0f)
                {
                    EndMagnetEffect();
                }
                else
                {
                    PullNearbyCoins(dt);
                    OnPowerUpTick?.Invoke(activeMagnetID, magnetRemainingTime, magnetTotalDuration);
                }
            }
        }

        private void OnDisable()
        {
            if (isCoffeePotActive)
            {
                RestoreScoreModifier();
            }
        }

        private void OnDestroy()
        {
            if (isCoffeePotActive)
            {
                RestoreScoreModifier();
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void ActivateCoffeePot(string upgradeID = "coffee_pot")
        {
            string resolvedID = string.IsNullOrWhiteSpace(upgradeID) ? defaultCoffeePotID : upgradeID;

            float duration = fallbackDuration;
            int multiplier = fallbackMultiplier;
            Sprite icon = fallbackCoffeePotIcon;

            if (UpgradesManager.Instance != null)
            {
                duration = UpgradesManager.Instance.GetDuration(resolvedID, fallbackDuration);
                multiplier = UpgradesManager.Instance.GetMultiplier(resolvedID, fallbackMultiplier);

                PowerUpUpgradeData data = UpgradesManager.Instance.GetUpgradeData(resolvedID);
                if (data != null && data.icon != null)
                {
                    icon = data.icon;
                }
            }

            duration = Mathf.Max(0.1f, duration);
            multiplier = Mathf.Max(1, multiplier);

            activeCoffeePotID = resolvedID;
            activeCoffeePotIcon = icon;
            coffeePotTotalDuration = duration;
            coffeePotRemainingTime = duration;
            coffeePotCurrentMultiplier = multiplier;
            isCoffeePotActive = true;

            if (ScoreManagerModified.instance != null)
            {
                ScoreManagerModified.instance.scoreModifier = multiplier;
            }

            OnPowerUpStarted?.Invoke(activeCoffeePotID, activeCoffeePotIcon, coffeePotTotalDuration, coffeePotCurrentMultiplier);
            OnPowerUpTick?.Invoke(activeCoffeePotID, coffeePotRemainingTime, coffeePotTotalDuration);
        }

        public void EndCoffeePotEffect()
        {
            if (!isCoffeePotActive)
            {
                return;
            }

            string endedID = activeCoffeePotID;
            isCoffeePotActive = false;
            coffeePotRemainingTime = 0f;
            coffeePotTotalDuration = 0f;
            coffeePotCurrentMultiplier = 1;
            activeCoffeePotID = null;
            activeCoffeePotIcon = null;

            RestoreScoreModifier();
            OnPowerUpEnded?.Invoke(endedID);
        }

        public void ActivateMagnet(string upgradeID = "magnet")
        {
            string resolvedID = string.IsNullOrWhiteSpace(upgradeID) ? defaultMagnetID : upgradeID;

            float duration = fallbackMagnetDuration;
            Sprite icon = fallbackMagnetIcon;

            if (UpgradesManager.Instance != null)
            {
                duration = UpgradesManager.Instance.GetDuration(resolvedID, fallbackMagnetDuration);

                PowerUpUpgradeData data = UpgradesManager.Instance.GetUpgradeData(resolvedID);
                if (data != null && data.icon != null)
                {
                    icon = data.icon;
                }
            }

            duration = Mathf.Max(0.1f, duration);

            activeMagnetID = resolvedID;
            activeMagnetIcon = icon;
            magnetTotalDuration = duration;
            magnetRemainingTime = duration;
            magnetRadiusSqr = magnetRadius * magnetRadius;
            magnetCollectDistanceSqr = magnetCollectDistance * magnetCollectDistance;
            isMagnetActive = true;

            ResolvePlayerTransform();

            OnPowerUpStarted?.Invoke(activeMagnetID, activeMagnetIcon, magnetTotalDuration, 1);
            OnPowerUpTick?.Invoke(activeMagnetID, magnetRemainingTime, magnetTotalDuration);
        }

        public void EndMagnetEffect()
        {
            if (!isMagnetActive)
            {
                return;
            }

            string endedID = activeMagnetID;
            isMagnetActive = false;
            magnetRemainingTime = 0f;
            magnetTotalDuration = 0f;
            activeMagnetID = null;
            activeMagnetIcon = null;

            OnPowerUpEnded?.Invoke(endedID);
        }

        public void ResetAllEffects()
        {
            EndCoffeePotEffect();
            EndMagnetEffect();
        }

        private void PullNearbyCoins(float deltaTime)
        {
            ChunkManager chunkManager = ChunkManager.instance;
            if (chunkManager == null)
            {
                return;
            }

            if (cachedPlayerTransform == null)
            {
                ResolvePlayerTransform();
                if (cachedPlayerTransform == null)
                {
                    return;
                }
            }

            var activeCoins = chunkManager.activeCoins;
            if (activeCoins == null || activeCoins.Count == 0)
            {
                return;
            }

            Vector3 targetPos = cachedPlayerTransform.position + magnetTargetOffset;
            float minZ = targetPos.z - magnetBehindMargin;
            float maxZ = targetPos.z + magnetRadius;
            float maxStep = magnetPullSpeed * deltaTime;

            for (int i = activeCoins.Count - 1; i >= 0; i--)
            {
                GameObject coin = activeCoins[i];
                if (coin == null || !coin.activeInHierarchy)
                {
                    continue;
                }

                Transform coinTransform = coin.transform;
                Vector3 coinPos = coinTransform.position;

                // Fast Z-axis reject before computing 3D distance
                if (coinPos.z < minZ || coinPos.z > maxZ)
                {
                    continue;
                }

                Vector3 diff = targetPos - coinPos;
                float sqrDist = diff.sqrMagnitude;
                if (sqrDist > magnetRadiusSqr)
                {
                    continue;
                }

                if (sqrDist <= magnetCollectDistanceSqr)
                {
                    CollectCoinDirect(coin, chunkManager);
                    continue;
                }

                Vector3 nextPos = Vector3.MoveTowards(coinPos, targetPos, maxStep);
                coinTransform.position = nextPos;

                if ((targetPos - nextPos).sqrMagnitude <= magnetCollectDistanceSqr)
                {
                    CollectCoinDirect(coin, chunkManager);
                }
            }
        }

        private static void CollectCoinDirect(GameObject coin, ChunkManager chunkManager)
        {
            if (coins.instance != null)
            {
                coins.instance.addcoin();
            }

            chunkManager.ReturnCoin(coin);

            if (ScoreManagerModified.instance != null)
            {
                ScoreManagerModified.instance.AddBonusScore(10);
            }
        }

        private void ResolvePlayerTransform()
        {
            if (ChunkManager.instance != null && ChunkManager.instance.player != null)
            {
                cachedPlayerTransform = ChunkManager.instance.player.transform;
                return;
            }

            if (cachedPlayerTransform == null)
            {
                GameObject taggedPlayer = GameObject.FindGameObjectWithTag("Player");
                if (taggedPlayer != null)
                {
                    cachedPlayerTransform = taggedPlayer.transform;
                }
            }
        }

        private static void RestoreScoreModifier()
        {
            if (ScoreManagerModified.instance != null)
            {
                ScoreManagerModified.instance.scoreModifier = 1.0f;
            }
        }
    }
}
