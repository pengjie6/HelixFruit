using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(AdsDataSO))]
public class AdsDataCustomEditor : ExtendedCustomEditor
{
    public override void OnInspectorGUI()
    {
        //base.OnInspectorGUI();
        AdsDataSO adsData = target as AdsDataSO;
        serializedObject.Update();

        DrawAdsSettings(adsData);

        // 项目只接抖音小游戏广告：GDPR 场景继续作为启动/隐私协议入口，保持启用
        SetActiveScene("GDPR", true);
        DrawDouyinAds();

        GUILayout.Space(10);
        serializedObject.ApplyModifiedProperties();
        DrawWatermark();
    }

    private void SetActiveScene(string sceneName, bool sceneEnabled)
    {
        EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
        foreach (EditorBuildSettingsScene scene in scenes)
        {
            if (scene.path.Contains(sceneName))
            {
                scene.enabled = sceneEnabled;
            }
        }
        EditorBuildSettings.scenes = scenes;
    }

    private void DrawDouyinAds()
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        {
            DrawHeader("抖音小游戏广告位");

            EditorGUILayout.HelpBox("广告位 ID 在「抖音开放平台 -> 小游戏 -> 变现能力 -> 广告位管理」创建后填入。留空则该类型广告不会创建。", MessageType.Info);
            DrawProperty("_douyinRewardedId");
            DrawProperty("_douyinInterstitialId");
            DrawProperty("_douyinBannerId");
        }
        EditorGUILayout.EndVertical();
    }

    private void DrawAdsSettings(AdsDataSO data)
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        DrawHeader("Ads Setting");

        DrawProperty("_adsType");

        EditorGUI.BeginDisabledGroup(!data.InterstitialEnabled);
        EditorGUILayout.HelpBox("'Interstitial Ad Interval' is the number of gameplay count before the next interstitial is shown", MessageType.Info);
        DrawProperty("_interstitialAdInterval");
        EditorGUI.EndDisabledGroup();

        EditorGUI.BeginDisabledGroup(!data.RewardedEnabled);
        DrawProperty("_rewardedAdFrequency");
        GUILayout.Space(5);
        EditorGUI.EndDisabledGroup();

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUI.BeginDisabledGroup(!data.InterstitialEnabled);
        DrawLabel("Minimum Delay Between Interstitial (seconds)");
        DrawProperty("_minDelayBetweenInterstitial", GUIContent.none);
        EditorGUI.EndDisabledGroup();
        EditorGUILayout.EndVertical();
        GUILayout.Space(5);

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUI.BeginDisabledGroup(!data.RewardedEnabled);
        DrawLabel("Minimum Delay Between Rewarded (seconds)");
        DrawProperty("_minDelayBetweenRewarded", GUIContent.none);
        EditorGUI.EndDisabledGroup();
        EditorGUILayout.EndVertical();
        GUILayout.Space(5);

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        DrawLabel("Toggle Enable Ads");
        DrawProperty("_enableBanner");
        DrawProperty("_enableInterstitial");
        DrawProperty("_enableRewarded");
        EditorGUILayout.EndVertical();

        EditorGUILayout.EndVertical();
        GUILayout.Space(20);
    }
}
