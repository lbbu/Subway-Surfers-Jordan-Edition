using UnityEngine;

namespace PowerUpsSystem
{
    /// <summary>
    /// Lightweight pooled coin used during Flying Carpet flight without interfering with ChunkManager's coinOwner dictionary.
    /// </summary>
    public class SkyCoin : MonoBehaviour
    {
        [SerializeField] private int bonusScoreValue = 10;

        private bool collected;

        private void OnEnable()
        {
            collected = false;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (collected || other == null || !other.CompareTag("Player"))
            {
                return;
            }

            collected = true;

            if (coins.instance != null)
            {
                coins.instance.addcoin();
            }

            if (ScoreManagerModified.instance != null)
            {
                ScoreManagerModified.instance.AddBonusScore(bonusScoreValue);
            }

            gameObject.SetActive(false);
        }
    }
}
