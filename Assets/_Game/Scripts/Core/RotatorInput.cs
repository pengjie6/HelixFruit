using UnityEngine;
using UnityEngine.EventSystems;

namespace Sans.Core
{
    public class RotatorInput : MonoBehaviour
    {
        Rotator _rotator;

        private void Awake()
        {
            _rotator = GetComponent<Rotator>();
        }

        private void Update()
        {
            if (!EventSystem.current) return;

            GetInput();
        }

        void GetInput()
        {
#if UNITY_EDITOR
            HandleMouse();
#elif UNITY_WEBGL
            HandleWebGL();
#elif UNITY_ANDROID || UNITY_IOS
            HandleTouch();
#endif
        }

        // ------------------------------------------------------------------
        // 编辑器：鼠标
        // ------------------------------------------------------------------
#if UNITY_EDITOR
        void HandleMouse()
        {
            if (EventSystem.current.IsPointerOverGameObject()) return;

            if (Input.GetMouseButtonDown(0)) _rotator.TouchPressed();
            if (Input.GetMouseButton(0)) _rotator.TouchHold();
            if (Input.GetMouseButtonUp(0)) _rotator.TouchRelease();
        }
#endif

        // ------------------------------------------------------------------
        // WebGL（抖音小游戏 / H5）
        // 手机端有真实触摸就按触摸走；抖音开发者工具这种桌面模拟器没有 touch，
        // 退回鼠标接口（Unity WebGL 默认会把触摸也模拟成鼠标，两条路都不会漏）。
        // ------------------------------------------------------------------
#if UNITY_WEBGL && !UNITY_EDITOR
        void HandleWebGL()
        {
            if (Input.touchCount > 0 && Input.touchCount < 2)
            {
                Touch touch = Input.touches[0];

                if (EventSystem.current.IsPointerOverGameObject(touch.fingerId)) return;

                switch (touch.phase)
                {
                    case TouchPhase.Began:
                        _rotator.TouchPressed();
                        break;

                    case TouchPhase.Moved:
                    case TouchPhase.Stationary:
                        _rotator.TouchHold();
                        break;

                    case TouchPhase.Ended:
                    case TouchPhase.Canceled:
                        _rotator.TouchRelease();
                        break;
                }

                return;
            }

            // 没有触摸时用鼠标（抖音开发者工具、PC 浏览器）
            if (EventSystem.current.IsPointerOverGameObject()) return;

            if (Input.GetMouseButtonDown(0)) _rotator.TouchPressed();
            if (Input.GetMouseButton(0)) _rotator.TouchHold();
            if (Input.GetMouseButtonUp(0)) _rotator.TouchRelease();
        }
#endif

        // ------------------------------------------------------------------
        // 手机原生（Android / iOS）
        // ------------------------------------------------------------------
#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
        void HandleTouch()
        {
            if (Input.touchCount <= 0 || Input.touchCount >= 2) return;

            Touch touch = Input.touches[0];

            if (EventSystem.current.IsPointerOverGameObject(touch.fingerId)) return;

            switch (touch.phase)
            {
                case TouchPhase.Began:
                    _rotator.TouchPressed();
                    break;

                case TouchPhase.Moved:
                case TouchPhase.Stationary:
                    _rotator.TouchHold();
                    break;

                case TouchPhase.Ended:
                case TouchPhase.Canceled:
                    _rotator.TouchRelease();
                    break;
            }
        }
#endif
    }
}
