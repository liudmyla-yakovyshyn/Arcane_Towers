using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ArcaneTowers.VFX
{
    /// <summary>
    /// Природне тепле мерехтіння Point Light 2D на смолоскипах та ліхтарях мостів.
    /// </summary>
    [RequireComponent(typeof(Light2D))]
    public class TorchLightFlicker2D : MonoBehaviour
    {
        [SerializeField] private float baseIntensity = 1.15f;
        [SerializeField] private float flickerAmount = 0.18f;
        [SerializeField] private float flickerSpeed = 6.5f;

        private Light2D _light;
        private float _seed;

        public void Configure(float intensity, float flicker)
        {
            baseIntensity = intensity;
            flickerAmount = flicker;
        }

        private void Awake()
        {
            _light = GetComponent<Light2D>();
            _seed = Random.Range(0f, 100f);
        }

        private void Update()
        {
            if (_light == null) return;
            float n = Mathf.PerlinNoise(_seed, Time.time * flickerSpeed) * 2f - 1f;
            _light.intensity = baseIntensity + n * flickerAmount;
        }
    }
}
