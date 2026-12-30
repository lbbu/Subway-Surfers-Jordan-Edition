using TMPro;
using UnityEngine;
using DG.Tweening;

public class ScoreManagerModified : MonoBehaviour
{

    public static ScoreManagerModified instance;

    public int Low; // 999 999
    public int High; // 1 000 000 = 1

    const int Base = 1000000; //للقسمة 
   

    public int HighScoreHigh;
    public int HighScoreLow;

    public float scoreModifier = 1.0f;

    public long RunScore => High * 1_000_000L + Low;

    private string runId;
    private string accountScope;
    private bool awaitingDecision;
    private const string CheckpointPrefix = "RiftNode.Leaderboard.Death.";

    public void BeginRun()
    {
        if (runId == null)
        {
            runId = System.Guid.NewGuid().ToString("N");
            accountScope = LeaderboardService.AccountScope;
        }
        else if (awaitingDecision)
        {
            // A continuation uses the same run ID and keeps the score.
            ClearCheckpoint();
        }
    }

    public void AwaitRunDecision()
    {
        if (runId == null || awaitingDecision || accountScope == null) return;
        awaitingDecision = true;
        // Android may terminate a suspended app while the death menu is open.
        PlayerPrefs.SetString(CheckpointPrefix + accountScope, runId + ":" + RunScore);
        PlayerPrefs.Save();
    }

    private void ClearCheckpoint()
    {
        if (!awaitingDecision) return;
        awaitingDecision = false;
        PlayerPrefs.DeleteKey(CheckpointPrefix + accountScope);
        PlayerPrefs.Save();
    }

    private void RecoverAbandonedRun()
    {
        var scope = LeaderboardService.AccountScope;
        if (scope == null) return;
        string key = CheckpointPrefix + scope;
        if (!PlayerPrefs.HasKey(key)) return;
        string[] data = PlayerPrefs.GetString(key).Split(':');
        if (data.Length == 2 && System.Guid.TryParseExact(data[0], "N", out _) &&
            long.TryParse(data[1], out long score))
            LeaderboardService.Record(scope, data[0], score);
        PlayerPrefs.DeleteKey(key);
        PlayerPrefs.Save();
    }

    private void FinishRun()
    {
        if (runId == null) return;
        LeaderboardService.Record(accountScope, runId, RunScore);
        ClearCheckpoint();
        runId = null;
        accountScope = null;
    }

    private void OnApplicationQuit()
    {
        if (instance == this) FinishRun();
    }


    [Header("UI-Elements")]
    public TextMeshProUGUI highestScore;
    public TextMeshProUGUI currentScore;
     public TextMeshProUGUI  scoreText;

    private void Awake()
    {
        if(instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }
    void Start()
    {
        RecoverAbandonedRun();
        startPos = bonusScoreText.rectTransform.anchoredPosition;
        bonusScoreText.alpha = 0f;
        addBonusText.alpha = 0f;
        HighScoreHigh = PlayerPrefs.GetInt("HighScoreHigh", 0);
        HighScoreLow = PlayerPrefs.GetInt("HighScoreLow", 0);

        if( HighScoreHigh > 0 ||  HighScoreLow > 0)
        {
            highestScore.text = DisplayHighestScore();
        }
        else
        {
            highestScore.gameObject.SetActive(false);
        }
    }

    public void NewGame()
    {
        FinishRun();
        Low = 0;
        High = 0;
        bonusScore = 0;
        displayedScore = 0;
        countTween?.Kill();
        hideSeq?.Kill();
        moveBonusTween?.Kill();
        if (bonusScoreText != null) bonusScoreText.alpha = 0f;
        if (addBonusText != null) addBonusText.alpha = 0f;
        UpdateScoreTexts();
    }

    public void UpdateScore(int amount)
    {
        int scoreAddition = Mathf.RoundToInt(amount * scoreModifier);
        CreditScore(scoreAddition);
    }

    private void CreditScore(int amount)
    {
        AddScore(amount);
        UpdateScoreTexts();
        if (scoreText != null && currentScore != null)
        {
            scoreText.text = currentScore.text;
        }
        CheckHighScore();
    }

    public void AddScore(int amount)
    {
        Low += amount;
        High += Low / Base;
        Low %= Base;
    }

    public void CheckHighScore()
    {
        bool isHigher = High > HighScoreHigh ||
                       (High == HighScoreHigh && Low > HighScoreLow);

        if (isHigher)
        {
            HighScoreHigh = High;
            HighScoreLow = Low;
            PlayerPrefs.SetInt("HighScoreHigh", HighScoreHigh);
            PlayerPrefs.SetInt("HighScoreLow", HighScoreLow);
            PlayerPrefs.Save();
            highestScore.gameObject.SetActive(false);

            // Add score beaten effect
        }
    }

    public void UpdateScoreTexts()
    {
        if (currentScore != null)
        {
            currentScore.text = Display();
        }
    }

    // D6 for (high = 3 and low = 1222) it makes the shown value = (3 001 222) rather than (31222)
    public string Display() =>
    High > 0 ? $"{High}{Low:D6}" : Low.ToString(); 

    public string DisplayHighestScore() => 
        HighScoreHigh > 0 ? $"{HighScoreHigh}{HighScoreLow:D6}" : HighScoreLow.ToString();




    #region Coins && Challanges

    public TextMeshProUGUI bonusScoreText;
    public TextMeshProUGUI addBonusText;

    private Vector3 startPos;

    public int bonusScore = 0;
    public float holdTimer = 3f; // Add item that makes it hold longer and add one that opens
                                 // challanges like dodge the busses at last second score = distanceToTarget

    private int displayedScore = 0; // Movement to the numbers

    public float countSpeed = 400f;
    private Tween countTween;
    private Sequence hideSeq;


    public void AddBonusScore(int amount)
    {
        if (amount <= 0) return;

        // Credit immediately so restarting, reviving or killing a tween cannot lose points.
        CreditScore(amount);
        bonusScore += amount;

        var rt = bonusScoreText.rectTransform;
        bool wasHidden = bonusScoreText.alpha <= 0.01f;


        countTween?.Kill();
        hideSeq?.Kill();


        rt.DOKill();
        bonusScoreText.DOKill();
        rt.anchoredPosition = startPos;
        bonusScoreText.alpha = 1f;

        if (wasHidden)
        {
            rt.localScale = Vector3.zero;
            rt.DOScale(2f, 0.2f).SetEase(Ease.OutBack)
              .OnComplete(() => rt.DOScale(1f, 0.1f))
              .SetLink(gameObject);
        }
        else
        {
            rt.localScale = Vector3.one;
            rt.DOPunchScale(Vector3.one * 1.3f, 0.2f).SetLink(gameObject);
        }

        float duration = Mathf.Max(0.2f, (bonusScore - displayedScore) / countSpeed);

        countTween = DOVirtual.Int(displayedScore, bonusScore, duration, v =>
        {
            displayedScore = v;
            bonusScoreText.text = v.ToString("N0");
        })
        .SetEase(Ease.Linear)
        .SetLink(gameObject)
        .OnComplete(StartHide);
    }

    private void StartHide()
    {
        var rt = bonusScoreText.rectTransform;

        hideSeq = DOTween.Sequence()
            .AppendInterval(holdTimer)
            .Append(bonusScoreText.DOFade(0f, 0f))
            .OnComplete(() =>
            {
                AnimateBonus(bonusScore);
                bonusScore = 0;
                displayedScore = 0;
            })
            .SetLink(gameObject);
    }

    Sequence moveBonusTween;
    public void AddToCurrentScore(int bonus)
    {
        CreditScore(bonus);
        AnimateBonus(bonus);
    }

    private void AnimateBonus(int bonus)
    {
        addBonusText.rectTransform.position = bonusScoreText.rectTransform.position;
        addBonusText.alpha = 1f;
        addBonusText.text = bonus.ToString();
        moveBonusTween = DOTween.Sequence();

        moveBonusTween.Append(addBonusText.rectTransform.DOMove(currentScore.rectTransform.position, 0.1f))
           .Append(currentScore.rectTransform.DOScale(1.2f, 0.2f))
           .Append(currentScore.rectTransform.DOScale(1f, 0.1f))           
           .OnComplete(() => addBonusText.alpha = 0f)                      
           .SetLink(gameObject);

    }
    #endregion
}
