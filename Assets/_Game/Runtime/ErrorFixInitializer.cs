using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 踏层攻克险关 - 运行时报错修复（独立文件，不修改任何现有代码）。
///
/// 解决的问题：
/// 1. "There can be only one active Event System."
///    原因：广告 SDK 的 DontDestroyOnLoad 对象在场景重载后，把旧的 EventSystem
///    一起带进了新场景，导致同时存在两个 EventSystem。
///    处理：每次场景加载后检测 EventSystem 数量，只保留第一个，其余销毁。
/// </summary>
public static class ErrorFixInitializer
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void OnSceneLoaded()
    {
        CleanupDuplicateEventSystems();
    }

    private static void CleanupDuplicateEventSystems()
    {
        EventSystem[] systems = Object.FindObjectsOfType<EventSystem>(true);
        if (systems == null || systems.Length <= 1)
        {
            return;
        }

        // 保留第一个 EventSystem，销毁其余的（含其 GameObject）
        for (int i = 1; i < systems.Length; i++)
        {
            if (systems[i] != null)
            {
                Object.Destroy(systems[i].gameObject);
                Debug.Log("[踏层攻克险关] 已清理重复 EventSystem，保留 1 个。");
            }
        }
    }
}
