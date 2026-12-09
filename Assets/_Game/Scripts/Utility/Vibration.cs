using UnityEngine;

#if UNITY_WEBGL && !UNITY_EDITOR
using TTSDK;
#endif

public static class Vibration
{

#if UNITY_ANDROID && !UNITY_EDITOR
    public static AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
    public static AndroidJavaObject currentActivity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
    public static AndroidJavaObject vibrator = currentActivity.Call<AndroidJavaObject>("getSystemService", "vibrator");
#else
    public static AndroidJavaClass unityPlayer;
    public static AndroidJavaObject currentActivity;
    public static AndroidJavaObject vibrator;
#endif

    public static void Vibrate()
    {
        if (isAndroid())
        {
            vibrator.Call("vibrate");
            return;
        }

        VibrateOnPlatform(50);
    }


    public static void Vibrate(long milliseconds)
    {
        if (isAndroid())
        {
            vibrator.Call("vibrate", milliseconds);
            return;
        }

        VibrateOnPlatform(milliseconds);
    }

    public static void Vibrate(long[] pattern, int repeat)
    {
        if (isAndroid())
        {
            vibrator.Call("vibrate", pattern, repeat);
            return;
        }

        long duration = 50;
        if (pattern != null && pattern.Length > 0)
        {
            duration = pattern[pattern.Length - 1];
            if (duration <= 0)
                duration = 50;
        }

        VibrateOnPlatform(duration);
    }

    public static bool HasVibrator()
    {
        return isAndroid();
    }

    public static void Cancel()
    {
        if (isAndroid())
            vibrator.Call("cancel");
    }

    /// <summary>
    /// 非 Android 原生平台的震动实现。
    /// 抖音小游戏（WebGL）用 TTSDK 的 TT.Vibrate：WebGL 下只支持长/短两种，
    /// 传单个小于 1000 的数值即短震动；repeat 参数无效。
    /// Handheld.Vibrate 在 WebGL 下不存在（会报 CS0103），所以这里按平台隔离。
    /// </summary>
    private static void VibrateOnPlatform(long milliseconds)
    {
        if (milliseconds <= 0)
            milliseconds = 50;

#if UNITY_WEBGL && !UNITY_EDITOR
        try
        {
            TT.Vibrate(new long[] { 0, milliseconds }, -1);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[Vibration] 抖音小游戏震动调用失败：" + e.Message);
        }
#elif UNITY_IOS && !UNITY_EDITOR
        Handheld.Vibrate();
#else
        // 编辑器及其它平台：不做处理
#endif
    }

    private static bool isAndroid()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
	return true;
#else
        return false;
#endif
    }
}
