using System;
using UnityEngine;
using TTSDK;

/// <summary>
/// 抖音小游戏广告实现（TTSDK / com.bytedance.starksdk）。
/// 替换原来的 AdMob 与 Unity Ads 两个平台实现：
///   激励视频 -> TTRewardedVideoAd
///   插屏    -> TTInterstitialAd
///   Banner  -> TTBannerAd
/// 说明：抖音不允许在启动 15 秒内展示插屏，且两次插屏间隔不得少于 30 秒；
///       激励视频在 show() 时会自行加载，所以「是否可播」只用实例是否存在来判断。
/// </summary>
public class DouyinAds : Ads
{
    [SerializeField] AdsDataSO _data;

    // 抖音插屏展示规则
    const float InterstitialStartupDelay = 15f;
    const float InterstitialMinInterval = 30f;

    TTRewardedVideoAd _rewardedAd;
    TTInterstitialAd _interstitialAd;
    TTBannerAd _bannerAd;

    static bool _sdkInitialized;

    float _prevTimeScale = 1f;
    float _moduleStartTime;
    float _lastInterstitialShowTime = -999f;

    // 广告位 ID 以 GDPR 场景 AdManager 上手填的为准（AdIdSource 在切场景前已缓存），
    // AdManager 里没填时回退到 Ads Data.asset。
    string RewardedAdUnitId =>
        !string.IsNullOrEmpty(AdIdSource.RewardedId) ? AdIdSource.RewardedId
        : (_data != null ? _data.DouyinRewardedId : null);

    string InterstitialAdUnitId =>
        !string.IsNullOrEmpty(AdIdSource.InterstitialId) ? AdIdSource.InterstitialId
        : (_data != null ? _data.DouyinInterstitialId : null);
    string BannerAdUnitId => _data != null ? _data.DouyinBannerId : null;

    #region 生命周期

    void Awake()
    {
        // 场景重载时，本物体可能挂在"重复的 AdsManager"下面。
        // AdsManager.Awake 会销毁重复体，但 Unity 仍会先调用到这里（子物体 Awake 独立执行）：
        // 如果不拦住，会先创建一套广告实例，随后随父物体销毁又被销毁，
        // 日志里就是 "ad destroyed before close"（errCode -101）这类刚建就毁的噪音。
        // 判断：AdsManager.Instance 已存在，且自己不属于它 → 我是重复体，什么都不做。
        if (AdsManager.Instance != null && !transform.IsChildOf(AdsManager.Instance.transform))
        {
            return;
        }

        if (_data == null)
        {
            Debug.LogError($"{nameof(DouyinAds)}: AdsDataSO 未赋值，广告不会初始化。", this);
            return;
        }

        _moduleStartTime = Time.realtimeSinceStartup;

#if UNITY_EDITOR
        Debug.Log("[抖音广告] 编辑器模式：走模拟逻辑，不调用 TTSDK 接口");
#else
        InitializeAds();
#endif
    }

    void OnDestroy()
    {
        RestoreTimeScale();
        DestroyRewardedAd();
        DestroyInterstitialAd();
        DestroyBannerAd();
    }

    void InitializeAds()
    {
        Debug.Log($"[抖音广告] 广告位：激励视频 = {RewardedAdUnitId ?? "(未配置)"}，插屏 = {InterstitialAdUnitId ?? "(未配置)"}");

        InitSdk();
        CreateRewardedAd();
        CreateInterstitialAd();

        if (_data.BannerEnabled) CreateBannerAd();
    }

    void InitSdk()
    {
        if (_sdkInitialized) return;

        _sdkInitialized = true;

        try
        {
            TT.InitSDK((code, env) =>
            {
                Debug.Log($"[抖音广告] TTSDK 初始化完成，code = {code}");
            });
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[抖音广告] TTSDK 初始化异常：{e.Message}");
        }
    }

    /// <summary>关卡加载完 / 切场景时调用，补一次预加载。</summary>
    public override void LoadAds()
    {
        if (_data == null) return;

#if !UNITY_EDITOR
        InitSdk();
        CreateRewardedAd();
        CreateInterstitialAd();
#endif
    }

    #endregion

    #region 激励视频

    public override bool IsRewardedAdLoaded()
    {
        if (_data == null || !_data.RewardedEnabled) return false;

#if UNITY_EDITOR
        return true; // 编辑器里模拟可播
#else
        return _rewardedAd != null;
#endif
    }

    public override void ShowRewarded()
    {
        if (_data == null || !_data.RewardedEnabled)
        {
            // 没开激励视频：立刻告诉上层"没播出去"，避免复活流程卡住
            AdsManager.HandleRewardedAdClosedWithoutReward();
            return;
        }

#if UNITY_EDITOR
        // 编辑器里 TTSDK 广告是 mock，不会有 OnClose 回调，直接模拟看完发奖，避免游戏卡在暂停状态
        Debug.Log("[抖音广告] (Editor) 模拟看完激励视频");
        AdsManager.HandleRewardedAdWatchedComplete();
        return;
#else
        _prevTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f; // 看广告时暂停游戏

        CreateRewardedAd();

        if (_rewardedAd == null)
        {
            Debug.LogWarning("[抖音广告] 激励视频不可用（未配置广告位 ID 或创建失败）");
            RestoreTimeScale();
            AdsManager.HandleRewardedAdClosedWithoutReward();
            return;
        }

        try
        {
            _rewardedAd.Show();
        }
        catch (Exception e)
        {
            Debug.LogError($"[抖音广告] 展示激励视频异常：{e.Message}");
            RestoreTimeScale();
            AdsManager.HandleRewardedAdClosedWithoutReward();
        }
#endif
    }

    void CreateRewardedAd()
    {
        if (_rewardedAd != null) return;

        if (string.IsNullOrEmpty(RewardedAdUnitId))
        {
            Debug.LogWarning("[抖音广告] 未配置激励视频广告位 ID，跳过创建");
            return;
        }

        try
        {
            _rewardedAd = TT.CreateRewardedVideoAd(new CreateRewardedVideoAdParam { AdUnitId = RewardedAdUnitId });
            _rewardedAd.OnClose += HandleRewardedClosed;
            _rewardedAd.OnError += HandleRewardedError;

            // 创建后先预加载一条，首次点击时不用等
            _rewardedAd.Load();
        }
        catch (Exception e)
        {
            _rewardedAd = null;
            Debug.LogWarning($"[抖音广告] 创建激励视频失败：{e.Message}");
        }
    }

    void HandleRewardedClosed(bool isEnded, int count)
    {
        RestoreTimeScale();

        if (isEnded)
        {
            AdsManager.HandleRewardedAdWatchedComplete();
        }
        else
        {
            Debug.Log("[抖音广告] 激励视频未看完，不发放奖励");
            // 通知上层复位"广告播放中"标记，否则复活按钮会一直不出现
            AdsManager.HandleRewardedAdClosedWithoutReward();
        }

        // 实例可复用：关闭后重新 Load 准备下一条，不要销毁重建。
        // 旧写法在 close 回调里 Destroy，SDK 会打 "ad destroyed before close" 警告，
        // 而且下一次 Show 可能拿到已失效的实例。
        if (_rewardedAd != null)
        {
            try
            {
                _rewardedAd.Load();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[抖音广告] 重新加载激励视频异常：{e.Message}");
            }
        }
    }

    void HandleRewardedError(int code, string message)
    {
        RestoreTimeScale();
        // 保留实例，不销毁重建：广告没填充是常态，频繁 Create/Destroy 反而容易把原生侧状态弄乱。
        // 下一次 ShowRewarded 时 SDK 会自己重新加载。
        Debug.LogWarning($"[抖音广告] 激励视频错误 code = {code}, message = {message}");

        // 播放失败同样要复位上层状态，否则复活流程会卡住
        AdsManager.HandleRewardedAdClosedWithoutReward();
    }

    void DestroyRewardedAd()
    {
        try
        {
            _rewardedAd?.Destroy();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[抖音广告] 销毁激励视频异常：{e.Message}");
        }

        _rewardedAd = null;
    }

    #endregion

    #region 插屏

    bool _interstitialReady;
    bool _interstitialPendingShow;
    bool _interstitialLoading; // Load 在途标记，避免并发调用两次 Load 触发容器 API_ERROR

    /// <summary>
    /// 每次创建实例都自增。回调里先比对代号，避免「旧实例的延迟回调」误伤新实例
    /// （之前 Destroy 旧实例 → 旧实例抛 Load cancelled → OnError 把刚建好的新实例也销毁了）。
    /// </summary>
    int _interstitialGeneration;

    public override void ShowInterstitial()
    {
        if (_data == null || !_data.InterstitialEnabled) return;

#if UNITY_EDITOR
        Debug.Log("[抖音广告] (Editor) 跳过插屏广告");
        return;
#else
        float now = Time.realtimeSinceStartup;

        if (now - _moduleStartTime < InterstitialStartupDelay)
        {
            Debug.Log("[抖音广告] 广告模块启动 15 秒内不展示插屏");
            return;
        }

        if (now - _lastInterstitialShowTime < InterstitialMinInterval)
        {
            Debug.Log($"[抖音广告] 两次插屏间隔需大于 30 秒，还剩 {InterstitialMinInterval - (now - _lastInterstitialShowTime):F1} 秒");
            return;
        }

        CreateInterstitialAd();

        if (_interstitialAd == null) return;

        if (_interstitialReady || IsInterstitialActuallyLoaded())
        {
            ShowInterstitialNow();
        }
        else
        {
            // 还没加载完就先记下，等 OnLoad 回来再播，避免这一次插屏直接丢掉
            _interstitialPendingShow = true;
            Debug.Log("[抖音广告] 插屏仍在加载，加载完成后补播");
            TryLoadInterstitial();
        }
#endif
    }

    void ShowInterstitialNow()
    {
        if (_interstitialAd == null) return;

        // 双保险：展示前再查一次加载状态，避免对未加载实例调 Show 报 API_ERROR
        if (!_interstitialReady && !IsInterstitialActuallyLoaded()) return;

        try
        {
            _interstitialAd.Show();
            _interstitialReady = false;
            _interstitialPendingShow = false;
            _lastInterstitialShowTime = Time.realtimeSinceStartup;
        }
        catch (Exception e)
        {
            _interstitialReady = false;
            Debug.LogWarning($"[抖音广告] 展示插屏异常：{e.Message}");
            // 实例可能已经失效，重建一个备用
            DestroyInterstitialAd();
        }
    }

    bool IsInterstitialActuallyLoaded()
    {
        if (_interstitialAd == null) return false;

        try
        {
            return _interstitialAd.IsLoaded();
        }
        catch (Exception)
        {
            return false;
        }
    }

    void CreateInterstitialAd()
    {
        if (_interstitialAd != null) return;

        if (string.IsNullOrEmpty(InterstitialAdUnitId))
        {
            Debug.LogWarning("[抖音广告] 未配置插屏广告位 ID，跳过创建");
            return;
        }

        int gen = ++_interstitialGeneration;

        try
        {
            var ad = TT.CreateInterstitialAd(new CreateInterstitialAdParam { InterstitialAdId = InterstitialAdUnitId });
            _interstitialAd = ad;
            _interstitialReady = false;

            // 用闭包带上本实例，回调里据此判断是否还是当前实例
            ad.OnLoad += () => HandleInterstitialLoaded(gen, ad);
            ad.OnError += (code, message) => HandleInterstitialError(gen, ad, code, message);
            ad.OnClose += () => HandleInterstitialClosed(gen, ad);

            _interstitialLoading = true;
            ad.Load();
        }
        catch (Exception e)
        {
            _interstitialAd = null;
            Debug.LogWarning($"[抖音广告] 创建插屏失败：{e.Message}");
        }
    }

    bool IsCurrentInterstitial(int gen, TTInterstitialAd ad)
    {
        return _interstitialAd != null
               && ReferenceEquals(_interstitialAd, ad)
               && gen == _interstitialGeneration;
    }

    void TryLoadInterstitial()
    {
        if (_interstitialAd == null) return;
        if (_interstitialLoading) return; // 已有 Load 在途，重复调 Load 会报 API_ERROR

        try
        {
            _interstitialLoading = true;
            _interstitialAd.Load();
        }
        catch (Exception e)
        {
            _interstitialLoading = false;
            Debug.LogWarning($"[抖音广告] 加载插屏异常：{e.Message}");
        }
    }

    void HandleInterstitialLoaded(int gen, TTInterstitialAd ad)
    {
        if (!IsCurrentInterstitial(gen, ad)) return;

        _interstitialLoading = false;
        _interstitialReady = true;
        Debug.Log("[抖音广告] 插屏加载完成");

        if (_interstitialPendingShow) ShowInterstitialNow();
    }

    void HandleInterstitialClosed(int gen, TTInterstitialAd ad)
    {
        if (!IsCurrentInterstitial(gen, ad)) return;

        _interstitialReady = false;
        _interstitialLoading = false;
        _interstitialPendingShow = false;

        // 开发者工具/真机上插屏展示完原生实例即失效，在旧实例上继续 Load 会报
        // "interstitial ad is not created"。销毁后立刻重建一条备用。
        // DestroyInterstitialAd 会自增代号，本实例后续迟到的回调全部失效，不会误伤新实例。
        DestroyInterstitialAd();
        CreateInterstitialAd();
    }

    void HandleInterstitialError(int gen, TTInterstitialAd ad, int code, string message)
    {
        if (!IsCurrentInterstitial(gen, ad)) return;

        _interstitialLoading = false;
        _interstitialReady = false;
        _interstitialPendingShow = false;

        Debug.LogWarning($"[抖音广告] 插屏错误 code = {code}, message = {message}");
        // 不在这里销毁实例：抖音在 Load 被取消时会抛 -1，销毁会连带把后续回调弄乱。
        // 真正需要重建的情况（Show 抛异常）由 ShowInterstitialNow 处理。
    }

    void DestroyInterstitialAd()
    {
        // 代号自增，让旧实例之后回来的任何回调全部失效
        _interstitialGeneration++;

        try
        {
            _interstitialAd?.Destroy();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[抖音广告] 销毁插屏异常：{e.Message}");
        }

        _interstitialAd = null;
        _interstitialReady = false;
        _interstitialLoading = false;
    }

    #endregion

    #region Banner

    public override void ShowBanner()
    {
        if (_data == null || !_data.BannerEnabled) return;

#if UNITY_EDITOR
        return;
#else
        if (string.IsNullOrEmpty(BannerAdUnitId)) return;

        if (_bannerAd == null) CreateBannerAd();
        if (_bannerAd == null) return;

        try
        {
            _bannerAd.Show();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[抖音广告] 展示 Banner 异常：{e.Message}");
        }
#endif
    }

    void CreateBannerAd()
    {
        if (string.IsNullOrEmpty(BannerAdUnitId)) return;

        try
        {
            // 顶部横幅：宽度铺满，30 秒自动刷新
            _bannerAd = TT.CreateBannerAd(new CreateBannerAdParam
            {
                BannerAdId = BannerAdUnitId,
                Style = new TTBannerStyle { left = 0, top = 0, width = Screen.width },
                AdIntervals = 30,
            });
        }
        catch (Exception e)
        {
            _bannerAd = null;
            Debug.LogWarning($"[抖音广告] 创建 Banner 失败：{e.Message}");
        }
    }

    void DestroyBannerAd()
    {
        try
        {
            _bannerAd?.Destroy();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[抖音广告] 销毁 Banner 异常：{e.Message}");
        }

        _bannerAd = null;
    }

    #endregion

    void RestoreTimeScale()
    {
        Time.timeScale = _prevTimeScale <= 0f ? 1f : _prevTimeScale;
    }
}
