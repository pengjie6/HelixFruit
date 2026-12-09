using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class AdsManager : Singleton<AdsManager>
{
    [SerializeField] int GDPRSceneIndex = -1;
    [SerializeField] int gameplaySceneIndex = 1;

    [SerializeField] AdsDataSO _data;
    [SerializeField] Transform _adsTransform;

    Ads _ads;

    bool _isInterstitialShouldShow = false;

    bool _isInterstitialTimerPassed = false;
    float _interstitialTimer;

    bool _isRewardedTimerPassed = false;
    float _RewardedTimer;

    static int _gameplayCount;

    public AdsType adsType { get; private set; }

    public static event Action OnRewardedAdWatchedComplete;
    public static void HandleRewardedAdWatchedComplete() => OnRewardedAdWatchedComplete?.Invoke();

    /// <summary>
    /// 激励视频关闭但没有看完（用户中途退出 / 加载失败）。
    /// 与 OnRewardedAdWatchedComplete 互斥，用于让上层把"广告播放中"的状态复位。
    /// </summary>
    public static event Action OnRewardedAdClosedWithoutReward;
    public static void HandleRewardedAdClosedWithoutReward() => OnRewardedAdClosedWithoutReward?.Invoke();

    private void OnEnable() => SceneManager.sceneLoaded += HandleSceneLoaded;
    private void OnDisable() => SceneManager.sceneLoaded -= HandleSceneLoaded;

    private void HandleSceneLoaded(Scene s, LoadSceneMode sm)
    {
        if (_ads == null || _data == null) return;

        if (s.buildIndex == gameplaySceneIndex)
        {
            _gameplayCount++;
            int interval = Mathf.Clamp(_data.InterstitialAdInterval, 1, 100);

            if (_gameplayCount % interval == 0)
            {
                _isInterstitialShouldShow = true;
            }

            // 抖音广告：切到关卡场景时补一次预加载
            _ads.LoadAds();
        }
        else if (s.buildIndex == GDPRSceneIndex)
        {
            Destroy(this.gameObject);
        }
    }

    protected override void Awake()
    {
        // 场景重载（重开一局 / 返回加载场景）时，新场景里那份 Ads Manager 是重复实例。
        // 必须在这里就退出，不能走 GetAdsInstance()：
        // 那一步会把子节点 DouyinAds 激活，触发第二次 CreateRewardedAd / CreateInterstitialAd，
        // 随后整个物体被销毁，DouyinAds.OnDestroy 又把刚建好的广告实例销毁掉，
        // 结果就是 WebGL 里 "Load() cancelled" 和 "interstitial ad is not created"。
        if (Instance != null && Instance != this)
        {
            enabled = false;
            Destroy(gameObject);
            return;
        }

        base.Awake();

        if (_data == null)
        {
            Debug.LogError($"{nameof(AdsManager)}: AdsDataSO 未赋值，广告功能不可用。", this);
            return;
        }

        adsType = AdsType.Douyin;

        // 抖音渠道没有 GDPR 场景，Game 场景在 Build Settings 里是索引 1
        SetSceneIndex(-1, 1);

        GetAdsInstance();
    }

    private void GetAdsInstance()
    {
        // 预制体里挂的是 DouyinAds，子节点默认不激活，这里取出来并激活
        _ads = GetComponentInChildren<Ads>(true);

        if (_ads == null)
        {
            Debug.LogError($"{nameof(AdsManager)}: Ads Manager 预制体下找不到继承了 Ads 的组件（应为 DouyinAds）。", this);
            return;
        }

        _adsTransform = _ads.transform;
        _ads.gameObject.SetActive(true);
    }

    private void Start()
    {
        if (_data == null) return;

        _interstitialTimer = _data.MinDelayBetweenInterstitial;
        _RewardedTimer = _data.MinDelayBetweenRewarded;
    }

    public void SetSceneIndex(int GDPRIndex, int gameplayIndex)
    {
        GDPRSceneIndex = GDPRIndex;
        gameplaySceneIndex = gameplayIndex;
    }

    private void Update()
    {
        if (_data == null) return;

        if (!_isInterstitialTimerPassed && Time.time > _interstitialTimer)
        {
            _isInterstitialTimerPassed = true;
        }

        if (!_isRewardedTimerPassed && Time.time > _RewardedTimer)
        {
            _isRewardedTimerPassed = true;
        }
    }

    /// <summary>
    /// 激励视频是否可用。
    /// ignoreFrequency = true 时跳过 RewardedAdFrequency 随机概率（复活这类玩家主动点击的场景必须稳定可播）。
    /// </summary>
    public bool IsRewardedAdLoaded(bool ignoreFrequency = false)
    {
        if (_ads == null || _data == null) return false;

        if (ignoreFrequency)
        {
            return _ads.IsRewardedAdLoaded();
        }

        return UnityEngine.Random.Range(0f, 1f) <= _data.RewardedAdFrequency && _ads.IsRewardedAdLoaded();
    }

    public void ShowBanner()
    {
        if (_ads == null) return;

        _ads.ShowBanner();
    }

    /// <summary>
    /// 展示插屏。
    /// force = true 跳过「每 N 关一次」「最小间隔」这两道本地门槛，直接交给平台层判断
    /// （抖音本身要求启动后 15 秒、两次插屏间隔 30 秒，这部分限流在 DouyinAds 里）。
    /// 用于「每次通关 / 每次失败 / 每次点设置」这类必播场景。
    /// </summary>
    public void ShowInterstitial(bool force = false)
    {
        if (_ads == null || _data == null) return;

        if (force)
        {
            _ads.ShowInterstitial();
            return;
        }

        if (_isInterstitialTimerPassed && _isInterstitialShouldShow)
        {
            _isInterstitialShouldShow = false;

            _isInterstitialTimerPassed = false;
            _interstitialTimer = Time.time + _data.MinDelayBetweenInterstitial;

            _ads.ShowInterstitial();
        }
    }

    /// <summary>
    /// 展示激励视频。返回 false 表示本次没有真正发起播放（调用方需要自己兜底）。
    /// force = true 跳过最小间隔限制，用于玩家主动点击的复活广告。
    /// </summary>
    public bool ShowRewarded(bool force = false)
    {
        if (_ads == null || _data == null) return false;

        if (force)
        {
            _isRewardedTimerPassed = false;
            _RewardedTimer = Time.time + _data.MinDelayBetweenRewarded;

            _ads.ShowRewarded();
            return true;
        }

        if (_isRewardedTimerPassed)
        {
            _isRewardedTimerPassed = false;
            _RewardedTimer = Time.time + _data.MinDelayBetweenRewarded;

            _ads.ShowRewarded();
            return true;
        }

        return false;
    }
}
