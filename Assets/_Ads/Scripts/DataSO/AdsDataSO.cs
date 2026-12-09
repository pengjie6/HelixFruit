using UnityEngine;

[CreateAssetMenu()]
public class AdsDataSO : ScriptableObject
{
    [SerializeField] int _interstitialAdInterval;
    [SerializeField] float _minDelayBetweenInterstitial = 20f;

    [SerializeField] [Range(0f, 1f)] float _rewardedAdFrequency = .5f;
    [SerializeField] float _minDelayBetweenRewarded = 20f;

    [SerializeField] AdsType _adsType = AdsType.Douyin;
    public AdsType GetAdsType => _adsType;

    [SerializeField] bool _enableBanner = false;
    [SerializeField] bool _enableInterstitial = true;
    [SerializeField] bool _enableRewarded = true;

    // ---------------- 抖音小游戏广告位 ----------------
    // 广告位 ID 在「抖音开放平台 -> 小游戏 -> 变现能力 -> 广告位管理」里创建后填到这里
    [Header("抖音小游戏广告位")]
    [SerializeField] string _douyinRewardedId = "";
    [SerializeField] string _douyinInterstitialId = "";
    [SerializeField] string _douyinBannerId = "";

    public int InterstitialAdInterval => _interstitialAdInterval;
    public float RewardedAdFrequency => _rewardedAdFrequency;

    public float MinDelayBetweenInterstitial => _minDelayBetweenInterstitial;
    public float MinDelayBetweenRewarded => _minDelayBetweenRewarded;

    public bool BannerEnabled => _enableBanner;
    public bool InterstitialEnabled => _enableInterstitial;
    public bool RewardedEnabled => _enableRewarded;

    public string DouyinRewardedId => _douyinRewardedId;
    public string DouyinInterstitialId => _douyinInterstitialId;
    public string DouyinBannerId => _douyinBannerId;
}

/// <summary>
/// 广告平台。项目现在只接入抖音小游戏广告（AdMob / Unity Ads 已移除）。
/// </summary>
public enum AdsType { Douyin }
