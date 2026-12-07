using System.Collections;
using UnityEngine;

namespace ArcaneTowers.Combat
{
    /// <summary>
    /// Короткочасний спалах спрайта при отриманні урону через MaterialPropertyBlock (без алокації нових матеріалів).
    /// </summary>
    public class HitFlash2D : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer[] renderers;
        [SerializeField] private Color flashColor = new Color(1f, 0.52f, 0.52f, 1f);
        [SerializeField] private float flashDuration = 0.11f;

        private static readonly int ColorPropId = Shader.PropertyToID("_Color");
        private MaterialPropertyBlock _mpb;
        private Coroutine _flashRoutine;

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            if (renderers == null || renderers.Length == 0)
                renderers = GetComponentsInChildren<SpriteRenderer>();
        }

        public void SetRenderers(SpriteRenderer[] targetRenderers)
        {
            renderers = targetRenderers;
        }

        public void TriggerFlash()
        {
            if (!gameObject.activeInHierarchy || renderers == null || renderers.Length == 0)
                return;

            if (_flashRoutine != null)
                StopCoroutine(_flashRoutine);

            _flashRoutine = StartCoroutine(FlashRoutine());
        }

        private IEnumerator FlashRoutine()
        {
            ApplyColor(flashColor);
            yield return new WaitForSeconds(flashDuration);
            ClearOverride();
            _flashRoutine = null;
        }

        private void ApplyColor(Color color)
        {
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                renderers[i].GetPropertyBlock(_mpb);
                _mpb.SetColor(ColorPropId, color);
                renderers[i].SetPropertyBlock(_mpb);
            }
        }

        private void ClearOverride()
        {
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                renderers[i].GetPropertyBlock(_mpb);
                _mpb.SetColor(ColorPropId, Color.white);
                renderers[i].SetPropertyBlock(_mpb);
            }
        }
    }
}
