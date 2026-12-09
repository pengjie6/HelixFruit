using UnityEngine;
using UnityEngine.UI;
using Sans.Manager;

/// <summary>
/// 驱动场景里那个「看广告领复活」悬浮按钮（jiliBtn，挂在 Menu Canvas 下）。
///
/// 原来的 jiliBtn 只配了一个 Button 的 OnClick —— SetActive(true) 打开 AdConfirm 弹窗，
/// 而 AdConfirm 走的是已废弃的 AdSDK（AdManager.Instance 在场景里根本不存在），点了必然失败。
/// 这里改成：
///   1. 运行时代管 jiliBtn 的点击事件（清掉 prefab 上那条无效的 OnClick）；
///   2. 只在「球掉落 → 复活弹窗展示中 → 还没复活过」时显示按钮，其余时间隐藏；
///   3. 点击后走 GameManager.RequestReviveByAd()，播放抖音激励视频，看完原地复活。
///
/// 不修改场景与预制体，运行时自动挂载，方便随时启用/停用。
/// </summary>
[DisallowMultipleComponent]
public class ReviveAdButton : MonoBehaviour
{
    /// <summary>场景里复活按钮的 GameObject 名字。</summary>
    const string ButtonObjectName = "jiliBtn";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        var host = new GameObject("[ReviveAdButton]");
        DontDestroyOnLoad(host);
        host.AddComponent<ReviveAdButton>();
    }

    private Button _button;
    private GameManager _game;

    private void Update()
    {
        if (_button == null)
        {
            TryBind();
            if (_button == null) return;
        }

        UpdateVisibility();
    }

    private void TryBind()
    {
        if (_button != null) return;

        // 场景里的按钮可能挂在被禁用的 Canvas 下，所以必须带上 includeInactive
        Transform[] all = FindObjectsOfType<Transform>(true);

        for (int i = 0; i < all.Length; i++)
        {
            Transform t = all[i];
            if (t.name != ButtonObjectName) continue;

            Button button = t.GetComponent<Button>();
            if (button == null) continue;

            _button = button;

            // 清空预制体自带的那条无效 OnClick（原本是打开 AdConfirm 弹窗）
            _button.onClick = new Button.ButtonClickedEvent();
            _button.onClick.AddListener(HandleClick);

            _button.gameObject.SetActive(false);
            return;
        }
    }

    private void UpdateVisibility()
    {
        if (_game == null) _game = GameManager.Instance;

        bool shouldShow = _game != null && _game.CanShowReviveButton;

        if (_button.gameObject.activeSelf != shouldShow)
        {
            _button.gameObject.SetActive(shouldShow);
        }
    }

    private void HandleClick()
    {
        if (_game == null) _game = GameManager.Instance;

        if (_game == null)
        {
            Debug.LogWarning("[复活按钮] 场景里没有 GameManager，无法复活。");
            return;
        }

        if (!_game.RequestReviveByAd())
        {
            Debug.LogWarning("[复活按钮] 本次没有发起激励视频（可能已复活过，或广告位不可用）。");
        }
    }
}
