using UnityEngine;

namespace ArcaneTowers.Arena
{
    /// <summary>
    /// Анімує бічні водоспади та хмари водяної піни за кам'яними шлюзами по лівому й правому краях річки.
    /// Основне водне полотно річки анімується шейдером ArcaneRiver2D суворо в межах берегів.
    /// </summary>
    public class RiverAnimator2D : MonoBehaviour
    {
        [SerializeField] private Transform leftWaterfallFoam;
        [SerializeField] private Transform rightWaterfallFoam;

        private Vector3 _leftBaseScale;
        private Vector3 _rightBaseScale;

        public void Configure(Transform leftFoam, Transform rightFoam)
        {
            leftWaterfallFoam = leftFoam;
            rightWaterfallFoam = rightFoam;
            if (leftWaterfallFoam != null) _leftBaseScale = leftWaterfallFoam.localScale;
            if (rightWaterfallFoam != null) _rightBaseScale = rightWaterfallFoam.localScale;
        }

        private void Start()
        {
            if (leftWaterfallFoam != null && _leftBaseScale == Vector3.zero)
                _leftBaseScale = leftWaterfallFoam.localScale;
            if (rightWaterfallFoam != null && _rightBaseScale == Vector3.zero)
                _rightBaseScale = rightWaterfallFoam.localScale;
        }

        private void Update()
        {
            float t = Time.time;
            if (leftWaterfallFoam != null)
            {
                float pulse = 1f + Mathf.Sin(t * 4.8f) * 0.06f;
                leftWaterfallFoam.localScale = new Vector3(_leftBaseScale.x * pulse, _leftBaseScale.y * (2f - pulse), 1f);
            }
            if (rightWaterfallFoam != null)
            {
                float pulse = 1f + Mathf.Cos(t * 4.8f + 1.2f) * 0.06f;
                rightWaterfallFoam.localScale = new Vector3(_rightBaseScale.x * pulse, _rightBaseScale.y * (2f - pulse), 1f);
            }
        }
    }
}
