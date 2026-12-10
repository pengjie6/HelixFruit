using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 广告位 ID 的唯一权威来源：GDPR 场景里 AdManager 组件上手填的 ID。
///
/// 工作方式：
/// - GDPR 是 0 号加载场景，切到 Game 场景后会被卸载，所以必须在切走之前把 ID 缓存进静态字段；
/// - 监听 sceneLoaded，每个场景加载完都尝试从场景里的 AdManager 读一次（幂等，已有值不覆盖）；
/// - AdManager 组件本身是禁用状态（m_Enabled = 0），它的 Awake 不会执行，
///   不会初始化 SDK、不会创建广告，只是作为「ID 配置面板」存在；
/// - 读不到 AdManager（场景里没放 / 字段没填）时保持 null，DouyinAds 会回退到 Ads Data.asset 里的值。
/// </summary>
public static class AdIdSource
{
    static string _rewardedId;
    static string _interstitialId;

    /// <summary>AdManager 里 videoAdIdList 的第一项；未缓存到时为 null。</summary>
    public static string RewardedId => _rewardedId;

    /// <summary>AdManager 里 interAdIdList 的第一项；未缓存到时为 null。</summary>
    public static string InterstitialId => _interstitialId;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void HookSceneLoaded()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        CacheFromLoadedScenes();
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        CacheFromLoadedScenes();
    }

    static void CacheFromLoadedScenes()
    {
        var mgr = Object.FindObjectOfType<AdManager>(true);
        if (mgr == null) return;

        if (string.IsNullOrEmpty(_rewardedId)
            && mgr.videoAdIdList != null && mgr.videoAdIdList.Count > 0
            && !string.IsNullOrEmpty(mgr.videoAdIdList[0]))
        {
            _rewardedId = mgr.videoAdIdList[0].Trim();
            Debug.Log($"[广告ID] 激励视频（来自 AdManager）= {_rewardedId}");
        }

        if (string.IsNullOrEmpty(_interstitialId)
            && mgr.interAdIdList != null && mgr.interAdIdList.Count > 0
            && !string.IsNullOrEmpty(mgr.interAdIdList[0]))
        {
            _interstitialId = mgr.interAdIdList[0].Trim();
            Debug.Log($"[广告ID] 插屏（来自 AdManager）= {_interstitialId}");
        }
    }
}
