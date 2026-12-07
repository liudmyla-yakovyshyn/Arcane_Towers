using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers.UI
{
    /// <summary>
    /// Адаптує режим масштабування CanvasScaler залежно від співвідношення сторін екрана.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(CanvasScaler))]
    public class ResponsiveCanvasScaler : MonoBehaviour
    {
        private CanvasScaler _scaler;
        private int _lastW;
        private int _lastH;

        private void Awake()
        {
            _scaler = GetComponent<CanvasScaler>();
            ApplyMatch();
        }

        private void Update()
        {
            if (Screen.width != _lastW || Screen.height != _lastH)
                ApplyMatch();
        }

        public void ApplyMatch()
        {
            if (_scaler == null) _scaler = GetComponent<CanvasScaler>();
            _lastW = Screen.width;
            _lastH = Screen.height;

            float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            float refAspect = 1080f / 1920f; // 0.5625

            // Для портретних екранів фіксуємо ширину, для широких — висоту
            _scaler.matchWidthOrHeight = aspect <= refAspect ? 0.0f : 1.0f;
        }
    }
}
