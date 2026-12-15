using UnityEngine;

namespace PowerUpsSystem
{
    public class CoffeePotPickup : MonoBehaviour
    {
        [Header("Power-Up Settings")]
        [SerializeField] private string upgradeID = "coffee_pot";

        [Header("Idle Animation")]
        [SerializeField] private bool enableIdleAnimation = true;
        [SerializeField] private Transform visualTarget;
        [SerializeField] private float rotationSpeed = 90f;
        [SerializeField] private float bobAmplitude = 0.12f;
        [SerializeField] private float bobFrequency = 2.5f;

        [Header("Audio (Optional)")]
        [SerializeField] private AudioClip pickupSound;
        [SerializeField, Range(0f, 1f)] private float pickupSoundVolume = 0.8f;

        private Vector3 baseVisualLocalPos;
        private Quaternion baseVisualLocalRot;
        private bool cachedInitialPose;
        private float bobElapsed;
        private bool collected;

        private Transform AnimatedTransform => visualTarget != null ? visualTarget : transform;

        private void Awake()
        {
            CacheInitialPose();
        }

        private void OnEnable()
        {
            collected = false;
            bobElapsed = 0f;
            CacheInitialPose();

            if (visualTarget != null)
            {
                visualTarget.localPosition = baseVisualLocalPos;
                visualTarget.localRotation = baseVisualLocalRot;
            }
        }

        private void Update()
        {
            if (!enableIdleAnimation || collected)
            {
                return;
            }

            Transform target = AnimatedTransform;
            if (rotationSpeed != 0f)
            {
                target.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.Self);
            }

            if (bobAmplitude > 0f && visualTarget != null)
            {
                bobElapsed += Time.deltaTime;
                float yOffset = Mathf.Sin(bobElapsed * bobFrequency) * bobAmplitude;
                visualTarget.localPosition = baseVisualLocalPos + new Vector3(0f, yOffset, 0f);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (collected || other == null || !other.CompareTag("Player"))
            {
                return;
            }

            collected = true;

            if (pickupSound != null)
            {
                AudioSource.PlayClipAtPoint(pickupSound, transform.position, pickupSoundVolume);
            }

            if (PowerUpEffectsManager.Instance != null)
            {
                PowerUpEffectsManager.Instance.ActivateCoffeePot(upgradeID);
            }
            else
            {
                Debug.LogWarning("[CoffeePotPickup] PowerUpEffectsManager.Instance is not present in the scene.");
            }

            gameObject.SetActive(false);
        }

        private void CacheInitialPose()
        {
            if (cachedInitialPose)
            {
                return;
            }

            Transform target = AnimatedTransform;
            baseVisualLocalPos = target.localPosition;
            baseVisualLocalRot = target.localRotation;
            cachedInitialPose = true;
        }
    }
}
