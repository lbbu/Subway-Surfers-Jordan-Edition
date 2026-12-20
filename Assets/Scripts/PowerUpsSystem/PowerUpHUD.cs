using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PowerUpsSystem
{
    public class PowerUpHUD : MonoBehaviour
    {
        [Header("Filter")]
        [Tooltip("Leave empty to show any power-up event, or set to 'coffee_pot' to track only the Coffee Pot.")]
        [SerializeField] private string trackedPowerUpID = "coffee_pot";

        [Header("UI References")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Image iconImage;
        [SerializeField] private Image timerFillImage;
        [SerializeField] private TMP_Text multiplierText;
        [SerializeField] private TMP_Text remainingTimeText;

        private bool isSubscribed;

        private void OnEnable()
        {
            Subscribe();
            SyncWithCurrentState();
        }

        private void Start()
        {
            if (!isSubscribed)
            {
                Subscribe();
                SyncWithCurrentState();
            }
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void Subscribe()
        {
            if (isSubscribed || PowerUpEffectsManager.Instance == null)
            {
                return;
            }

            PowerUpEffectsManager.Instance.OnPowerUpStarted += HandlePowerUpStarted;
            PowerUpEffectsManager.Instance.OnPowerUpTick += HandlePowerUpTick;
            PowerUpEffectsManager.Instance.OnPowerUpEnded += HandlePowerUpEnded;
            isSubscribed = true;
        }

        private void Unsubscribe()
        {
            if (!isSubscribed)
            {
                return;
            }

            if (PowerUpEffectsManager.Instance != null)
            {
                PowerUpEffectsManager.Instance.OnPowerUpStarted -= HandlePowerUpStarted;
                PowerUpEffectsManager.Instance.OnPowerUpTick -= HandlePowerUpTick;
                PowerUpEffectsManager.Instance.OnPowerUpEnded -= HandlePowerUpEnded;
            }

            isSubscribed = false;
        }

        private void SyncWithCurrentState()
        {
            PowerUpEffectsManager manager = PowerUpEffectsManager.Instance;
            if (manager != null)
            {
                if (manager.IsCoffeePotActive && MatchesFilter(manager.ActiveCoffeePotID))
                {
                    HandlePowerUpStarted(
                        manager.ActiveCoffeePotID,
                        manager.ActiveCoffeePotIcon,
                        manager.CoffeePotTotalDuration,
                        manager.CoffeePotCurrentMultiplier);
                    HandlePowerUpTick(
                        manager.ActiveCoffeePotID,
                        manager.CoffeePotRemainingTime,
                        manager.CoffeePotTotalDuration);
                    return;
                }

                if (manager.IsMagnetActive && MatchesFilter(manager.ActiveMagnetID))
                {
                    HandlePowerUpStarted(
                        manager.ActiveMagnetID,
                        manager.ActiveMagnetIcon,
                        manager.MagnetTotalDuration,
                        1);
                    HandlePowerUpTick(
                        manager.ActiveMagnetID,
                        manager.MagnetRemainingTime,
                        manager.MagnetTotalDuration);
                    return;
                }

                if (manager.IsCarpetActive && MatchesFilter(manager.ActiveCarpetID))
                {
                    HandlePowerUpStarted(
                        manager.ActiveCarpetID,
                        manager.ActiveCarpetIcon,
                        manager.CarpetTotalDuration,
                        1);
                    HandlePowerUpTick(
                        manager.ActiveCarpetID,
                        manager.CarpetRemainingTime,
                        manager.CarpetTotalDuration);
                    return;
                }
            }

            SetPanelVisible(false);
        }

        private void HandlePowerUpStarted(string id, Sprite icon, float duration, int multiplier)
        {
            if (!MatchesFilter(id))
            {
                return;
            }

            SetPanelVisible(true);

            if (iconImage != null)
            {
                iconImage.sprite = icon;
                iconImage.enabled = icon != null;
            }

            if (multiplierText != null)
            {
                bool showMultiplier = multiplier > 1;
                multiplierText.gameObject.SetActive(showMultiplier);
                if (showMultiplier)
                {
                    multiplierText.text = $"{multiplier}x";
                }
            }

            UpdateTimerVisuals(duration, duration);
        }

        private void HandlePowerUpTick(string id, float remainingTime, float totalDuration)
        {
            if (!MatchesFilter(id))
            {
                return;
            }

            UpdateTimerVisuals(remainingTime, totalDuration);
        }

        private void HandlePowerUpEnded(string id)
        {
            if (!MatchesFilter(id))
            {
                return;
            }

            SetPanelVisible(false);
        }

        private void UpdateTimerVisuals(float remainingTime, float totalDuration)
        {
            float clampedRemaining = Mathf.Max(0f, remainingTime);

            if (timerFillImage != null)
            {
                timerFillImage.fillAmount = totalDuration > 0f
                    ? Mathf.Clamp01(clampedRemaining / totalDuration)
                    : 0f;
            }

            if (remainingTimeText != null)
            {
                remainingTimeText.text = $"{clampedRemaining:0.0}s";
            }
        }

        private void SetPanelVisible(bool visible)
        {
            if (panelRoot != null)
            {
                panelRoot.SetActive(visible);
            }
        }

        private bool MatchesFilter(string id)
        {
            if (string.IsNullOrWhiteSpace(trackedPowerUpID))
            {
                return true;
            }

            return string.Equals(trackedPowerUpID, id, System.StringComparison.OrdinalIgnoreCase);
        }
    }
}
