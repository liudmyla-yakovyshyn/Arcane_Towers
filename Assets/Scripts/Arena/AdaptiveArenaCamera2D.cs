using UnityEngine;

namespace ArcaneTowers.Arena
{
    /// <summary>
    /// Адаптивне кадрування 2D-камери під різні пропорції екрана з підтримкою тремтіння камери.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class AdaptiveArenaCamera2D : MonoBehaviour
    {
        public static AdaptiveArenaCamera2D Instance { get; private set; }

        [SerializeField] private float minVisibleHalfWidth = 7.4f;
        [SerializeField] private float arenaTotalHeightWithWalls = 22.2f;
        [SerializeField] private float topHudViewportShare = 0.085f;
        [SerializeField] private float bottomDockViewportShare = 0.215f;

        private Camera _cam;
        private int _lastW;
        private int _lastH;
        private float _computedCenterY = -1.9f;

        private float _shakeIntensity;
        private float _shakeDuration;
        private float _shakeTimer;

        private void Awake()
        {
            Instance = this;
            _cam = GetComponent<Camera>();
            _cam.orthographic = true;
            UpdateFraming();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void TriggerShake(float intensity, float duration)
        {
            if (intensity >= _shakeIntensity || _shakeTimer <= 0f)
            {
                _shakeIntensity = intensity;
                _shakeDuration = Mathf.Max(0.05f, duration);
                _shakeTimer = _shakeDuration;
            }
        }

        private void LateUpdate()
        {
            if (Screen.width != _lastW || Screen.height != _lastH)
                UpdateFraming();

            Vector2 shakeOffset = Vector2.zero;
            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.deltaTime;
                float damper = Mathf.Clamp01(_shakeTimer / _shakeDuration);
                float mag = _shakeIntensity * damper * damper;
                shakeOffset = new Vector2(
                    Mathf.Sin(Time.time * 58f) * mag,
                    Mathf.Cos(Time.time * 67f) * mag
                );
            }

            transform.position = new Vector3(shakeOffset.x, _computedCenterY + shakeOffset.y, -10f);
        }

        public void UpdateFraming()
        {
            if (_cam == null) _cam = GetComponent<Camera>();
            _lastW = Screen.width;
            _lastH = Screen.height;

            float aspect = Mathf.Max(0.35f, (float)Screen.width / Mathf.Max(1, Screen.height));

            // Доступна частка екрана між верхнім баром та нижнім доком карт
            float clearViewportHeight = Mathf.Max(0.55f, 1f - topHudViewportShare - bottomDockViewportShare);
            float sizeForArenaHeight = (arenaTotalHeightWithWalls * 0.5f) / clearViewportHeight;
            float sizeForWidth = minVisibleHalfWidth / aspect;

            float ortho = Mathf.Max(sizeForArenaHeight, sizeForWidth);
            _cam.orthographicSize = ortho;

            // Зміщуємо камеру вниз рівно настільки, наскільки нижній док вищий за верхній бар,
            // щоб центр арени (0,0) стояв точно посередині вільного вікна!
            float viewportCenterShift = (bottomDockViewportShare - topHudViewportShare) * 0.5f;
            _computedCenterY = -viewportCenterShift * (2f * ortho);
        }
    }
}
