using UnityEngine;
using Sans.Core;
using System;

namespace Sans.Manager
{
    public class GameManager : MonoBehaviour
    {
        [SerializeField] Ball _ball;
        [SerializeField] Rotator _rotator;

        int _currentStage;
        float _fullDistance;
        Vector3 _finishPosition;
        Transform _startTransform;
        MenuManager _menu;
        ScoreHandler _score;

        // ---- 复活状态 ----
        // _isDead         ：球已掉落、这一局结束（等待玩家选择复活 / 结算）
        // _reviveOffered  ：这一局已经给过复活机会（复活弹窗弹过）
        // _isRevived      ：这一局已经成功复活过一次，每局只允许一次
        // _isRewardedPlaying：激励视频播放中，防止两个复活入口（弹窗 / 悬浮按钮）重复触发
        bool _isDead;
        bool _reviveOffered;
        bool _isRevived;
        bool _isRewardedPlaying;

        public static GameManager Instance { get; private set; }

        public ScoreHandler GetScoreHandler => _score;

        /// <summary>「看广告领复活」按钮是否应该显示：失败后、还没复活过、复活弹窗正在展示。</summary>
        public bool CanShowReviveButton
        {
            get
            {
                if (!_isDead || _isRevived || _isRewardedPlaying) return false;
                if (_menu == null) return false;

                return _menu.GetCurrentMenu == MenuType.ReviveMenu;
            }
        }

        public static event Action<float> OnUpdateProgressValue;

        private void Awake()
        {
            Instance = this;
            _score = GetComponent<ScoreHandler>();
        }

        private void OnEnable()
        {
            Ball.OnPlayerDeath += ShowEndScreen;
            FinishSet.OnLevelComplete += HandleOnLevelComplete;
            Rotator.OnFinishPositionCalculated += HandleOnFinishPositionCalculated;
            Rotator.OnPlaying += HandleOnPlaying;
            AdsManager.OnRewardedAdWatchedComplete += ContinueGameplay;
            AdsManager.OnRewardedAdClosedWithoutReward += HandleRewardedAdAborted;
        }

        private void OnDisable()
        {
            Ball.OnPlayerDeath -= ShowEndScreen;
            FinishSet.OnLevelComplete -= HandleOnLevelComplete;
            Rotator.OnFinishPositionCalculated -= HandleOnFinishPositionCalculated;
            Rotator.OnPlaying -= HandleOnPlaying;
            AdsManager.OnRewardedAdWatchedComplete -= ContinueGameplay;
            AdsManager.OnRewardedAdClosedWithoutReward -= HandleRewardedAdAborted;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            _menu = MenuManager.Instance;
            _currentStage = PlayerPrefs.GetInt("stage", 1);
        }

        private void Update()
        {
            UpdateProgressValue();
        }

        private float GetDistance()
        {
            return Vector2.Distance(_startTransform.position, _finishPosition);
        }

        public void UpdateProgressValue()
        {
            float newDistance = GetDistance();
            float progressValue = Mathf.InverseLerp(_fullDistance, 0f, newDistance);
            OnUpdateProgressValue?.Invoke(progressValue);
        }

        /// <summary>
        /// 玩家点击「看广告领复活」（复活弹窗里的按钮 或 屏幕上的悬浮按钮）时调用。
        /// 返回 false 表示当前不能复活或者广告没播出去，调用方需要自己走结算流程。
        /// </summary>
        public bool RequestReviveByAd()
        {
            if (!_isDead || _isRevived || _isRewardedPlaying) return false;
            if (AdsManager.Instance == null) return false;

            _isRewardedPlaying = true;
            _reviveOffered = true;

            bool started = AdsManager.Instance.ShowRewarded(true);

            // 编辑器里是同步 mock，调用返回时已经复活完了
            if (_isRevived) return true;

            // 广告层根本没接手（AdsManager 下没挂广告实现 / 数据缺失）
            if (!started)
            {
                _isRewardedPlaying = false;
                return false;
            }

            // 广告没发出去（未配置广告位 / 平台拒绝），回调里已经把 _isRewardedPlaying 复位
            if (!_isRewardedPlaying) return false;

            return true;
        }

        /// <summary>放弃复活，直接结算。</summary>
        public void SkipRevive()
        {
            if (_isRevived) return;

            _isRewardedPlaying = false;
            EnterGameOver();
        }

        public void ContinueGameplay()
        {
            _isRewardedPlaying = false;

            if (!_ball) return;

            _isRevived = true;
            _isDead = false;

            _menu.CloseMenu();
            _rotator.EnableRotatorInput();
            _ball.Revive();
        }

        /// <summary>激励视频没看完 / 播放失败：只复位状态，玩家可以再点一次或直接结算。</summary>
        private void HandleRewardedAdAborted()
        {
            _isRewardedPlaying = false;
        }

        private void EnterGameOver()
        {
            _isDead = false;
            _menu.SwitchMenu(MenuType.GameOver);

            // 真正结算（复活机会已用完 / 玩家放弃）时播插屏
            if (AdsManager.Instance != null) AdsManager.Instance.ShowInterstitial(true);
        }

        // event handler
        private void HandleOnLevelComplete()
        {
            // 每次通关都播插屏
            if (AdsManager.Instance != null) AdsManager.Instance.ShowInterstitial(true);

            PlayerPrefs.SetInt("stage", _currentStage + 1);
            _menu.SwitchMenu(MenuType.CompleteStageMenu);
        }

        // event handler
        private void HandleOnFinishPositionCalculated(Vector3 position)
        {
            _startTransform = FindObjectOfType<Ball>().transform;
            _finishPosition = position;
            _fullDistance = GetDistance();
        }

        // event handler
        private void HandleOnPlaying()
        {
            if (_menu.GetCurrentMenu == MenuType.Main)
            {
                _menu.CloseMenu(); // close main menu
            }
        }

        // event handler
        private void ShowEndScreen()
        {
            _isDead = true;
            _isRewardedPlaying = false;

            // 复活广告不看随机概率，只要广告位可用就给机会
            bool isRewardLoaded = AdsManager.Instance != null && AdsManager.Instance.IsRewardedAdLoaded(true);

            if (!_isRevived && !_reviveOffered && isRewardLoaded)
            {
                // 还有复活机会：先弹复活窗（倒计时），不播插屏；
                // 玩家放弃或超时走 EnterGameOver 时才播插屏，避免原生广告盖住倒计时。
                _reviveOffered = true;
                _menu.OpenMenu(MenuType.ReviveMenu);
            }
            else
            {
                EnterGameOver();
            }
        }
    }
}
