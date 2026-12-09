using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Sans.Manager;


public class ReviveMenu : Menu
{
    [Header(" Inherit References :")]
    [SerializeField] private Button _continueButton;
    [SerializeField] private Button _skipButton;

    [Space]
    [SerializeField] TMP_Text _timerText;
    [SerializeField] Image _timerFill;

    private Timer _timer;

    protected override void Awake()
    {
        base.Awake();

        _timer = GetComponent<Timer>();
    }

    public override void SetEnable()
    {
        base.SetEnable();

        _continueButton.interactable = true;

        // start timer
        _timer.PlayTimer(i => _timerText.text = i, j => _timerFill.fillAmount = j, GameOver);

        // ping pong continue button
        LeanTween.scale(_continueButton.gameObject, Vector2.one * 1.1f, .3f).setEase(LeanTweenType.easeOutQuad).setLoopPingPong();
    }

    public override void SetDisable()
    {
        base.SetDisable();

        LeanTween.cancel(_continueButton.gameObject);
        _continueButton.transform.localScale = Vector3.one;
    }

    private void Start()
    {
        OnButtonPressed(_continueButton, HandleContinueButtonPressed);
        OnButtonPressed(_skipButton, HandleSkipButtonPressed);

        AdsManager.OnRewardedAdClosedWithoutReward += HandleRewardedAdAborted;
    }

    private void OnDestroy()
    {
        AdsManager.OnRewardedAdClosedWithoutReward -= HandleRewardedAdAborted;
    }

    /// <summary>激励视频没看完/失败：把「看广告复活」按钮恢复成可点，让玩家重试。</summary>
    private void HandleRewardedAdAborted()
    {
        if (_continueButton == null) return;

        _continueButton.interactable = true;
    }

    private void ResetWatchAdButton()
    {
        LeanTween.cancelAll();
        _continueButton.transform.localScale = Vector3.one;
    }

    // Button Handler
    private void HandleContinueButtonPressed()
    {
        _continueButton.interactable = false;
        ResetWatchAdButton();

        _timer.StopTimer();

        // 统一走 GameManager 的复活入口，避免和屏幕上那个「看广告领复活」按钮重复触发
        if (GameManager.Instance != null && GameManager.Instance.RequestReviveByAd())
        {
            return;
        }

        // 广告没播出去（未配置广告位 / 平台拒绝），直接结算
        GameOver();
    }

    private void HandleSkipButtonPressed()
    {

        ResetWatchAdButton();

        _timer.StopTimer();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.SkipRevive();
            return;
        }

        GameOver();
    }

    private void GameOver()
    {
        // 走 GameManager 统一结算，这样超时放弃也会正常播插屏
        if (GameManager.Instance != null)
        {
            GameManager.Instance.SkipRevive();
            return;
        }

        MenuManager.Instance.SwitchMenu(MenuType.GameOver);
    }
}
