using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ArcaneTowers.Audio;

namespace ArcaneTowers.UI
{
    /// <summary>
    /// Інтерактивна заставка "Королівська Брама Арени":
    /// Дві масивні стулки замкової брами скріплені Сяючою Магічною Печаттю.
    /// Утримання або натискання Печатті заряджає рунічне кільце, розбиває печать спалахом світла
    /// і фізично розсуває стулки брами в сторони, відкриваючи живу 2D-арену!
    /// </summary>
    public class SplashScreenUI : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform leftDoor;
        [SerializeField] private RectTransform rightDoor;
        [SerializeField] private RectTransform centerSealRoot;
        [SerializeField] private RectTransform outerRuneRing;
        [SerializeField] private Image chargeProgressRing;
        [SerializeField] private Image flashOverlay;
        [SerializeField] private Text promptLabel;
        [SerializeField] private CanvasGroup centerElementsGroup;

        public event Action OnContinueRequested;

        private bool _isHolding;
        private bool _autoCharging;
        private bool _isOpening;
        private float _charge;

        public void ConfigureGateIntro(
            RectTransform doorL,
            RectTransform doorR,
            RectTransform sealRoot,
            RectTransform runeRing,
            Image chargeRing,
            Image flashImg,
            Text promptTxt,
            CanvasGroup centerCg)
        {
            leftDoor = doorL;
            rightDoor = doorR;
            centerSealRoot = sealRoot;
            outerRuneRing = runeRing;
            chargeProgressRing = chargeRing;
            flashOverlay = flashImg;
            promptLabel = promptTxt;
            centerElementsGroup = centerCg;
        }

        private void OnEnable()
        {
            _isHolding = false;
            _autoCharging = false;
            _isOpening = false;
            _charge = 0f;

            if (leftDoor != null) leftDoor.anchoredPosition = Vector2.zero;
            if (rightDoor != null) rightDoor.anchoredPosition = Vector2.zero;
            if (centerElementsGroup != null) centerElementsGroup.alpha = 1f;
            if (chargeProgressRing != null) chargeProgressRing.fillAmount = 0f;
            if (flashOverlay != null) flashOverlay.color = new Color(0.75f, 0.96f, 1f, 0f);
            if (promptLabel != null) promptLabel.text = "УТРИМУЙТЕ АБО НАТИСНІТЬ ПЕЧАТЬ, ЩОБ ВІДКРИТИ БРАМУ";
        }

        private void Update()
        {
            if (_isOpening) return;

            float dt = Time.unscaledDeltaTime;
            float rotSpeed = (_isHolding || _autoCharging) ? 165f : 28f;
            if (outerRuneRing != null)
                outerRuneRing.Rotate(0f, 0f, rotSpeed * dt);

            if (_isHolding || _autoCharging)
            {
                _charge = Mathf.MoveTowards(_charge, 1f, dt * 2.1f);
                if (centerSealRoot != null)
                {
                    float shake = Mathf.Sin(Time.unscaledTime * 55f) * (_charge * 6f);
                    centerSealRoot.anchoredPosition = new Vector2(shake, 24f);
                    centerSealRoot.localScale = Vector3.one * (1f + _charge * 0.14f);
                }
                if (promptLabel != null)
                    promptLabel.text = $"ПРОБУДЖЕННЯ ПЕЧАТТІ... {Mathf.RoundToInt(_charge * 100f)}%";

                if (_charge >= 0.999f)
                {
                    StartCoroutine(OpenCastleGatesSequence());
                }
            }
            else
            {
                _charge = Mathf.MoveTowards(_charge, 0f, dt * 1.4f);
                if (centerSealRoot != null)
                {
                    float pulse = 1f + Mathf.Sin(Time.unscaledTime * 3.2f) * 0.04f;
                    centerSealRoot.anchoredPosition = new Vector2(0f, 24f);
                    centerSealRoot.localScale = Vector3.one * pulse;
                }
                if (promptLabel != null && _charge <= 0.01f)
                    promptLabel.text = "УТРИМУЙТЕ АБО НАТИСНІТЬ ПЕЧАТЬ, ЩОБ ВІДКРИТИ БРАМУ";
            }

            if (chargeProgressRing != null)
                chargeProgressRing.fillAmount = _charge;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_isOpening) return;
            _isHolding = true;
            _autoCharging = true; // Навіть короткий тап/клік доводить заряд печатті до відкриття!
            AudioManager.Instance?.PlaySfx(SfxType.UiClick, 0.7f);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _isHolding = false;
        }

        private IEnumerator OpenCastleGatesSequence()
        {
            _isOpening = true;
            AudioManager.Instance?.PlaySfx(SfxType.IntroClash, 0.95f);

            // 1. Яскравий спалах розбиття магічної печатті
            float t = 0f;
            while (t < 0.24f)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / 0.24f);
                if (centerSealRoot != null)
                    centerSealRoot.localScale = Vector3.one * Mathf.Lerp(1.14f, 1.55f, k);
                if (centerElementsGroup != null)
                    centerElementsGroup.alpha = 1f - k;
                if (flashOverlay != null)
                    flashOverlay.color = new Color(0.85f, 0.97f, 1f, Mathf.Sin(k * Mathf.PI) * 0.82f);
                yield return null;
            }

            if (centerElementsGroup != null) centerElementsGroup.alpha = 0f;
            if (flashOverlay != null) flashOverlay.color = new Color(1f, 1f, 1f, 0f);

            // 2. Важке кінематографічне розсування стулок Королівської Брами вліво і вправо!
            AudioManager.Instance?.PlaySfx(SfxType.KingWake, 0.75f);
            const float slideDuration = 0.72f;
            t = 0f;

            float doorMoveDist = 1450f;
            while (t < slideDuration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / slideDuration);
                float eased = k * k * (3f - 2f * k); // SmoothStep з важким стартом

                if (leftDoor != null)
                    leftDoor.anchoredPosition = new Vector2(-doorMoveDist * eased, 0f);
                if (rightDoor != null)
                    rightDoor.anchoredPosition = new Vector2(doorMoveDist * eased, 0f);

                yield return null;
            }

            OnContinueRequested?.Invoke();
        }
    }
}
