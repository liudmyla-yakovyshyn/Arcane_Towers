using UnityEngine;
using ArcaneTowers.Core;

namespace ArcaneTowers.Combat
{
    /// <summary>
    /// Компактний 2D HP-бар над юнітами та баштами у світовому просторі.
    /// </summary>
    public class WorldHealthBar2D : MonoBehaviour
    {
        private Transform _fillTransform;
        private SpriteRenderer _bgRenderer;
        private SpriteRenderer _fillRenderer;
        private float _barWidth = 1.0f;
        private bool _hideWhenFull;

        private static Sprite _whitePixelSprite;

        public static WorldHealthBar2D Create(Transform parent, Vector3 localOffset, float width, float height, Team team, bool hideWhenFull)
        {
            EnsureWhiteSprite();

            GameObject root = new GameObject("HealthBar2D");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localOffset;

            WorldHealthBar2D bar = root.AddComponent<WorldHealthBar2D>();
            bar._barWidth = width;
            bar._hideWhenFull = hideWhenFull;

            // Темна підкладка
            GameObject bgObj = new GameObject("BG");
            bgObj.transform.SetParent(root.transform, false);
            bgObj.transform.localScale = new Vector3(width + 0.08f, height + 0.07f, 1f);
            bar._bgRenderer = bgObj.AddComponent<SpriteRenderer>();
            bar._bgRenderer.sprite = _whitePixelSprite;
            bar._bgRenderer.color = new Color(0.08f, 0.08f, 0.12f, 0.88f);
            bar._bgRenderer.sortingLayerName = "WorldUI";
            bar._bgRenderer.sortingOrder = 10;

            // Заповнення
            GameObject fillObj = new GameObject("Fill");
            fillObj.transform.SetParent(root.transform, false);
            fillObj.transform.localScale = new Vector3(width, height, 1f);
            bar._fillTransform = fillObj.transform;
            bar._fillRenderer = fillObj.AddComponent<SpriteRenderer>();
            bar._fillRenderer.sprite = _whitePixelSprite;
            bar._fillRenderer.color = team == Team.Blue
                ? new Color(0.22f, 0.72f, 1f, 1f)
                : new Color(0.96f, 0.28f, 0.28f, 1f);
            bar._fillRenderer.sortingLayerName = "WorldUI";
            bar._fillRenderer.sortingOrder = 11;

            bar.SetHealth(1f, 1f);
            return bar;
        }

        public void SetHealth(float current, float max)
        {
            float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            bool visible = current > 0f && (!_hideWhenFull || ratio < 0.995f);

            if (_bgRenderer != null) _bgRenderer.enabled = visible;
            if (_fillRenderer != null) _fillRenderer.enabled = visible;

            if (_fillTransform != null)
            {
                Vector3 scale = _fillTransform.localScale;
                scale.x = _barWidth * ratio;
                _fillTransform.localScale = scale;

                Vector3 pos = _fillTransform.localPosition;
                pos.x = -_barWidth * (1f - ratio) * 0.5f;
                _fillTransform.localPosition = pos;
            }
        }

        private static void EnsureWhiteSprite()
        {
            if (_whitePixelSprite != null) return;
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Color[] px = { Color.white, Color.white, Color.white, Color.white };
            tex.SetPixels(px);
            tex.Apply();
            _whitePixelSprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
        }
    }
}
