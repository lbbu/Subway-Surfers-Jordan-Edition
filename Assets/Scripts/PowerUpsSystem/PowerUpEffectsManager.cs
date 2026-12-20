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
        [SerializeField, Min(0f)] private float coffeePotSpeedBoost = 2f;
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

        [Header("Flying Carpet Defaults (Mobile Optimized)")]
        [SerializeField] private string defaultCarpetID = "flying_carpet";
        [SerializeField, Min(0.1f)] private float fallbackCarpetDuration = 6f;
        [SerializeField, Min(2f)] private float carpetFlyHeight = 7.5f;
        [SerializeField, Min(1f)] private float carpetAscendSpeed = 16f;
        [SerializeField, Min(0f)] private float carpetSpeedBoost = 6f;
        [SerializeField] private GameObject carpetUnderPlayerVisual;
        [SerializeField] private Sprite fallbackCarpetIcon;

        [Header("Flying Carpet Sky Coins (Pooled Ring Buffer)")]
        [SerializeField] private bool spawnSkyCoins = true;
        [SerializeField, Min(4)] private int skyCoinPoolSize = 24;
        [SerializeField, Min(1f)] private float skyCoinSpacing = 3f;
        [SerializeField] private float skyCoinStartZ = 14f;
        [SerializeField] private float skyCoinDespawnZ = -6f;
        [SerializeField] private float[] skyCoinLaneX = { -4.5f, 0.5f, 4.5f };
        [SerializeField, Min(2)] private int skyCoinLineLength = 8;

        private bool isCoffeePotActive;
        private string activeCoffeePotID;
        private float coffeePotRemainingTime;
        private float coffeePotTotalDuration;
        private int coffeePotCurrentMultiplier = 1;
        private Sprite activeCoffeePotIcon;
        private float appliedCoffeePotSpeedBoost;
        private float appliedCoffeePotMaxSpeedBoost;

        private bool isMagnetActive;
        private string activeMagnetID;
        private float magnetRemainingTime;
        private float magnetTotalDuration;
        private Sprite activeMagnetIcon;
        private float magnetRadiusSqr;
        private float magnetCollectDistanceSqr;

        private bool isCarpetActive;
        private string activeCarpetID;
        private float carpetRemainingTime;
        private float carpetTotalDuration;
        private Sprite activeCarpetIcon;
        private bool wasJumpEnabledBeforeCarpet;
        private float appliedCarpetSpeedBoost;
        private Transform skyCoinContainer;
        private GameObject[] skyCoinPool;
        private int skyCoinLaneIndex = 1;
        private int skyCoinsPlacedInLane;
        private float furthestSkyCoinZ;

        private Transform cachedPlayerTransform;
        private JumpModified cachedJumpModified;
        private Rigidbody cachedPlayerRb;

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

        public bool IsCarpetActive => isCarpetActive;
        public string ActiveCarpetID => activeCarpetID;
        public float CarpetRemainingTime => carpetRemainingTime;
        public float CarpetTotalDuration => carpetTotalDuration;
        public Sprite ActiveCarpetIcon => activeCarpetIcon;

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
            if (!isCoffeePotActive && !isMagnetActive && !isCarpetActive)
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

            if (isCarpetActive)
            {
                carpetRemainingTime -= dt;

                if (carpetRemainingTime <= 0f)
                {
                    EndCarpetEffect();
                }
                else
                {
                    UpdateCarpetFlight(dt);
                    OnPowerUpTick?.Invoke(activeCarpetID, carpetRemainingTime, carpetTotalDuration);
                }
            }
        }

        private void OnDisable()
        {
            if (isCoffeePotActive)
            {
                RestoreCoffeePotState();
            }

            if (isCarpetActive)
            {
                RestoreCarpetState();
            }
        }

        private void OnDestroy()
        {
            if (isCoffeePotActive)
            {
                RestoreCoffeePotState();
            }

            if (isCarpetActive)
            {
                RestoreCarpetState();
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

            bool newlyActivated = !isCoffeePotActive;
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

            if (newlyActivated && coffeePotSpeedBoost > 0f && ChunkManager.instance != null)
            {
                ChunkManager.instance.maxChunkSpeed += coffeePotSpeedBoost;
                appliedCoffeePotMaxSpeedBoost = coffeePotSpeedBoost;

                ChunkManager.instance.chunksSpeed += coffeePotSpeedBoost;
                appliedCoffeePotSpeedBoost = coffeePotSpeedBoost;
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

            RestoreCoffeePotState();
            OnPowerUpEnded?.Invoke(endedID);
        }

        private void RestoreCoffeePotState()
        {
            RestoreScoreModifier();

            if (ChunkManager.instance != null)
            {
                if (appliedCoffeePotMaxSpeedBoost > 0f)
                {
                    ChunkManager.instance.maxChunkSpeed = Mathf.Max(0f, ChunkManager.instance.maxChunkSpeed - appliedCoffeePotMaxSpeedBoost);
                    appliedCoffeePotMaxSpeedBoost = 0f;
                }

                if (appliedCoffeePotSpeedBoost > 0f)
                {
                    ChunkManager.instance.chunksSpeed = Mathf.Max(0f, ChunkManager.instance.chunksSpeed - appliedCoffeePotSpeedBoost);
                    appliedCoffeePotSpeedBoost = 0f;
                }

                if (ChunkManager.instance.maxChunkSpeed > 0f && ChunkManager.instance.chunksSpeed > ChunkManager.instance.maxChunkSpeed)
                {
                    ChunkManager.instance.chunksSpeed = ChunkManager.instance.maxChunkSpeed;
                }
            }
            else
            {
                appliedCoffeePotMaxSpeedBoost = 0f;
                appliedCoffeePotSpeedBoost = 0f;
            }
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

        public void ActivateCarpet(string upgradeID = "flying_carpet")
        {
            string resolvedID = string.IsNullOrWhiteSpace(upgradeID) ? defaultCarpetID : upgradeID;

            float duration = fallbackCarpetDuration;
            Sprite icon = fallbackCarpetIcon;

            if (UpgradesManager.Instance != null)
            {
                duration = UpgradesManager.Instance.GetDuration(resolvedID, fallbackCarpetDuration);

                PowerUpUpgradeData data = UpgradesManager.Instance.GetUpgradeData(resolvedID);
                if (data != null && data.icon != null)
                {
                    icon = data.icon;
                }
            }

            duration = Mathf.Max(0.1f, duration);

            ResolvePlayerTransform();

            bool newlyActivated = !isCarpetActive;
            activeCarpetID = resolvedID;
            activeCarpetIcon = icon;
            carpetTotalDuration = duration;
            carpetRemainingTime = duration;
            isCarpetActive = true;

            if (newlyActivated)
            {
                if (cachedJumpModified != null)
                {
                    wasJumpEnabledBeforeCarpet = cachedJumpModified.enabled;
                    cachedJumpModified.enabled = false;
                }

                if (cachedPlayerRb != null)
                {
                    cachedPlayerRb.useGravity = false;
                    Vector3 vel = cachedPlayerRb.linearVelocity;
                    cachedPlayerRb.linearVelocity = new Vector3(vel.x, 0f, vel.z);
                }

                if (carpetSpeedBoost > 0f && ChunkManager.instance != null)
                {
                    ChunkManager.instance.chunksSpeed += carpetSpeedBoost;
                    appliedCarpetSpeedBoost = carpetSpeedBoost;
                }

                if (carpetUnderPlayerVisual != null)
                {
                    carpetUnderPlayerVisual.SetActive(true);
                }

                if (spawnSkyCoins)
                {
                    EnsureSkyCoinPool();
                    PopulateSkyCoins();
                }
            }

            OnPowerUpStarted?.Invoke(activeCarpetID, activeCarpetIcon, carpetTotalDuration, 1);
            OnPowerUpTick?.Invoke(activeCarpetID, carpetRemainingTime, carpetTotalDuration);
        }

        public void EndCarpetEffect()
        {
            if (!isCarpetActive)
            {
                return;
            }

            string endedID = activeCarpetID;
            isCarpetActive = false;
            carpetRemainingTime = 0f;
            carpetTotalDuration = 0f;
            activeCarpetID = null;
            activeCarpetIcon = null;

            RestoreCarpetState();
            OnPowerUpEnded?.Invoke(endedID);
        }

        public void ResetAllEffects()
        {
            EndCoffeePotEffect();
            EndMagnetEffect();
            EndCarpetEffect();
        }

        private void UpdateCarpetFlight(float deltaTime)
        {
            if (cachedPlayerTransform == null)
            {
                ResolvePlayerTransform();
                if (cachedPlayerTransform == null)
                {
                    return;
                }
            }

            Vector3 pos = cachedPlayerTransform.position;
            float newY = Mathf.MoveTowards(pos.y, carpetFlyHeight, carpetAscendSpeed * deltaTime);
            cachedPlayerTransform.position = new Vector3(pos.x, newY, pos.z);

            if (cachedPlayerRb != null)
            {
                Vector3 vel = cachedPlayerRb.linearVelocity;
                if (vel.y != 0f)
                {
                    cachedPlayerRb.linearVelocity = new Vector3(vel.x, 0f, vel.z);
                }
            }

            if (spawnSkyCoins && skyCoinPool != null)
            {
                UpdateSkyCoins(deltaTime);
            }
        }

        private void RestoreCarpetState()
        {
            if (carpetUnderPlayerVisual != null)
            {
                carpetUnderPlayerVisual.SetActive(false);
            }

            HideAllSkyCoins();

            if (appliedCarpetSpeedBoost > 0f && ChunkManager.instance != null)
            {
                ChunkManager.instance.chunksSpeed = Mathf.Max(0f, ChunkManager.instance.chunksSpeed - appliedCarpetSpeedBoost);
                appliedCarpetSpeedBoost = 0f;
            }

            if (cachedJumpModified != null && wasJumpEnabledBeforeCarpet)
            {
                cachedJumpModified.enabled = true;
            }

            wasJumpEnabledBeforeCarpet = false;
        }

        private void EnsureSkyCoinPool()
        {
            if (skyCoinPool != null || ChunkManager.instance == null || ChunkManager.instance.coinPrefab == null)
            {
                return;
            }

            if (skyCoinContainer == null)
            {
                var containerGO = new GameObject("SkyCoinPool");
                containerGO.transform.SetParent(transform, false);
                skyCoinContainer = containerGO.transform;
            }

            int count = Mathf.Max(4, skyCoinPoolSize);
            skyCoinPool = new GameObject[count];

            for (int i = 0; i < count; i++)
            {
                GameObject coin = Instantiate(ChunkManager.instance.coinPrefab, skyCoinContainer);
                coin.name = $"SkyCoin_{i}";

                // Replace ChunkManager-coupled CoinModified with standalone SkyCoin
                CoinModified oldCoin = coin.GetComponent<CoinModified>();
                if (oldCoin != null)
                {
                    Destroy(oldCoin);
                }

                if (coin.GetComponent<SkyCoin>() == null)
                {
                    coin.AddComponent<SkyCoin>();
                }

                coin.SetActive(false);
                skyCoinPool[i] = coin;
            }
        }

        private void PopulateSkyCoins()
        {
            if (skyCoinPool == null || skyCoinPool.Length == 0)
            {
                return;
            }

            float baseZ = cachedPlayerTransform != null ? cachedPlayerTransform.position.z + skyCoinStartZ : skyCoinStartZ;
            skyCoinLaneIndex = (skyCoinLaneX != null && skyCoinLaneX.Length > 0) ? skyCoinLaneX.Length / 2 : 0;
            skyCoinsPlacedInLane = 0;
            furthestSkyCoinZ = baseZ - skyCoinSpacing;

            for (int i = 0; i < skyCoinPool.Length; i++)
            {
                GameObject coin = skyCoinPool[i];
                if (coin == null)
                {
                    continue;
                }

                PlaceSkyCoinAtFront(coin);
            }
        }

        private void UpdateSkyCoins(float deltaTime)
        {
            float speed = ChunkManager.instance != null ? ChunkManager.instance.chunksSpeed : 10f;
            float moveZ = speed * deltaTime;
            float playerZ = cachedPlayerTransform != null ? cachedPlayerTransform.position.z : 0f;
            float despawnThreshold = playerZ + skyCoinDespawnZ;
            furthestSkyCoinZ -= moveZ;

            for (int i = 0; i < skyCoinPool.Length; i++)
            {
                GameObject coin = skyCoinPool[i];
                if (coin == null)
                {
                    continue;
                }

                if (!coin.activeSelf)
                {
                    if (carpetRemainingTime > 1.2f)
                    {
                        PlaceSkyCoinAtFront(coin);
                    }
                    continue;
                }

                Vector3 pos = coin.transform.position;
                pos.z -= moveZ;
                coin.transform.position = pos;

                if (pos.z < despawnThreshold)
                {
                    if (carpetRemainingTime > 1.2f)
                    {
                        PlaceSkyCoinAtFront(coin);
                    }
                    else
                    {
                        coin.SetActive(false);
                    }
                }
            }
        }

        private void PlaceSkyCoinAtFront(GameObject coin)
        {
            if (skyCoinsPlacedInLane >= skyCoinLineLength && skyCoinLaneX != null && skyCoinLaneX.Length > 1)
            {
                skyCoinsPlacedInLane = 0;
                int nextLane = UnityEngine.Random.Range(0, skyCoinLaneX.Length);
                if (nextLane == skyCoinLaneIndex)
                {
                    nextLane = (skyCoinLaneIndex + 1) % skyCoinLaneX.Length;
                }
                skyCoinLaneIndex = nextLane;
            }

            float laneX = (skyCoinLaneX != null && skyCoinLaneX.Length > 0)
                ? skyCoinLaneX[Mathf.Clamp(skyCoinLaneIndex, 0, skyCoinLaneX.Length - 1)]
                : 0f;

            furthestSkyCoinZ += skyCoinSpacing;
            skyCoinsPlacedInLane++;

            coin.transform.position = new Vector3(laneX, carpetFlyHeight + 0.5f, furthestSkyCoinZ);
            coin.SetActive(true);
        }

        private void HideAllSkyCoins()
        {
            if (skyCoinPool == null)
            {
                return;
            }

            for (int i = 0; i < skyCoinPool.Length; i++)
            {
                if (skyCoinPool[i] != null)
                {
                    skyCoinPool[i].SetActive(false);
                }
            }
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
            }
            else if (cachedPlayerTransform == null)
            {
                GameObject taggedPlayer = GameObject.FindGameObjectWithTag("Player");
                if (taggedPlayer != null)
                {
                    cachedPlayerTransform = taggedPlayer.transform;
                }
            }

            if (cachedPlayerTransform != null)
            {
                if (cachedJumpModified == null)
                {
                    cachedJumpModified = cachedPlayerTransform.GetComponent<JumpModified>();
                }

                if (cachedPlayerRb == null)
                {
                    cachedPlayerRb = cachedPlayerTransform.GetComponent<Rigidbody>();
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
