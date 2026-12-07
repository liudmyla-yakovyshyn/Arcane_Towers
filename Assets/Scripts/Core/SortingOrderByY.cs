using UnityEngine;

namespace ArcaneTowers.Core
{
    /// <summary>
    /// Динамічно оновлює SortingOrder спрайтів за -Y координатою, щоб нижні об'єкти перекривали верхні (2.5D глибина).
    /// </summary>
    public class SortingOrderByY : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer[] targetRenderers;
        [SerializeField] private int[] orderOffsets;
        [SerializeField] private int baseOffset = 1000;
        [SerializeField] private bool updateEveryFrame = true;

        public void Configure(SpriteRenderer[] renderers, int[] offsets, bool dynamicUpdate = true, int baseOrder = 1000)
        {
            targetRenderers = renderers;
            orderOffsets = offsets;
            updateEveryFrame = dynamicUpdate;
            baseOffset = baseOrder;
            ApplySortingOrder();
        }

        private void Start()
        {
            ApplySortingOrder();
        }

        private void LateUpdate()
        {
            if (updateEveryFrame)
                ApplySortingOrder();
        }

        public void ApplySortingOrder()
        {
            if (targetRenderers == null || targetRenderers.Length == 0)
                return;

            int yOrder = baseOffset + Mathf.RoundToInt(-transform.position.y * 20f);
            for (int i = 0; i < targetRenderers.Length; i++)
            {
                if (targetRenderers[i] == null) continue;
                int offset = (orderOffsets != null && i < orderOffsets.Length) ? orderOffsets[i] : 0;
                targetRenderers[i].sortingOrder = yOrder + offset;
            }
        }
    }
}
