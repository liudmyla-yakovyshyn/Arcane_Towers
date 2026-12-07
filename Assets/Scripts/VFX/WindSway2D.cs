using UnityEngine;

namespace ArcaneTowers.VFX
{
    /// <summary>
    /// Жива вторинна 2D-анімація оточення: м'яке похитування дерев, кущів, королівських прапорів
    /// та пульсація магічних кристалів / полум'я смолоскипів.
    /// </summary>
    public class WindSway2D : MonoBehaviour
    {
        [SerializeField] private float swayAngle = 3.2f;
        [SerializeField] private float swaySpeed = 1.8f;
        [SerializeField] private float scalePulse = 0.025f;

        private Vector3 _baseScale;
        private float _phase;

        public void Configure(float angle, float speed, float pulse)
        {
            swayAngle = angle;
            swaySpeed = speed;
            scalePulse = pulse;
        }

        private void Awake()
        {
            _baseScale = transform.localScale;
            _phase = (transform.position.x * 1.37f + transform.position.y * 0.91f);
        }

        private void Update()
        {
            float t = Time.time * swaySpeed + _phase;
            float zRot = Mathf.Sin(t) * swayAngle + Mathf.Sin(t * 2.1f) * (swayAngle * 0.3f);
            transform.localRotation = Quaternion.Euler(0f, 0f, zRot);

            if (scalePulse > 0.001f)
            {
                float sx = 1f + Mathf.Sin(t * 1.3f) * scalePulse;
                float sy = 1f - Mathf.Sin(t * 1.3f) * (scalePulse * 0.7f);
                transform.localScale = new Vector3(_baseScale.x * sx, _baseScale.y * sy, 1f);
            }
        }
    }
}
