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

        private bool isCoffeePotActive;
        private string activeCoffeePotID;
        private float coffeePotRemainingTime;
        private float coffeePotTotalDuration;
        private int coffeePotCurrentMultiplier = 1;
        private Sprite activeCoffeePotIcon;

        public bool IsCoffeePotActive => isCoffeePotActive;
        public string ActiveCoffeePotID => activeCoffeePotID;
        public float CoffeePotRemainingTime => coffeePotRemainingTime;
        public float CoffeePotTotalDuration => coffeePotTotalDuration;
        public int CoffeePotCurrentMultiplier => coffeePotCurrentMultiplier;
        public Sprite ActiveCoffeePotIcon => activeCoffeePotIcon;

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
            if (!isCoffeePotActive)
            {
                return;
            }

            if (ChunkManager.instance != null && !ChunkManager.instance.startGame)
            {
                EndCoffeePotEffect();
                return;
            }

            coffeePotRemainingTime -= Time.deltaTime;

            if (coffeePotRemainingTime <= 0f)
            {
                EndCoffeePotEffect();
                return;
            }

            OnPowerUpTick?.Invoke(activeCoffeePotID, coffeePotRemainingTime, coffeePotTotalDuration);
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

        public void ResetAllEffects()
        {
            EndCoffeePotEffect();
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
