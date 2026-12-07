using UnityEngine;

namespace ArcaneTowers.VFX
{
    /// <summary>
    /// Жива атмосфера арени: плаваючі сонячно-магічні пилинки над полем і лісом
    /// та водяний серпанок біля бічних водоспадів річки.
    /// </summary>
    public class AmbientParticles2D : MonoBehaviour
    {
        [SerializeField] private Sprite glowSprite;
        [SerializeField] private int moteCount = 26;

        private Transform[] _motes;
        private SpriteRenderer[] _renderers;
        private Vector2[] _origins;
        private float[] _phases;
        private float[] _speeds;

        public void Configure(Sprite glow)
        {
            glowSprite = glow;
        }

        private void Start()
        {
            if (glowSprite == null) return;

            _motes = new Transform[moteCount];
            _renderers = new SpriteRenderer[moteCount];
            _origins = new Vector2[moteCount];
            _phases = new float[moteCount];
            _speeds = new float[moteCount];

            for (int i = 0; i < moteCount; i++)
            {
                GameObject go = new GameObject($"AmbientMote_{i}");
                go.transform.SetParent(transform, false);

                bool waterfallMist = i < 8;
                Vector2 pos;
                if (waterfallMist)
                {
                    float sideX = (i % 2 == 0) ? -6.35f : 6.35f;
                    pos = new Vector2(sideX + Random.Range(-0.35f, 0.35f), Random.Range(-0.75f, 0.75f));
                }
                else
                {
                    pos = new Vector2(Random.Range(-7.6f, 7.6f), Random.Range(-10.8f, 10.8f));
                }

                go.transform.position = pos;
                float size = waterfallMist ? Random.Range(0.45f, 0.85f) : Random.Range(0.14f, 0.28f);
                go.transform.localScale = Vector3.one * size;

                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = glowSprite;
                sr.sortingLayerName = "VFX";
                sr.sortingOrder = waterfallMist ? 5 : 45;
                sr.color = waterfallMist
                    ? new Color(0.85f, 0.96f, 1f, 0.35f)
                    : new Color(1f, 0.94f, 0.62f, 0.45f);

                _motes[i] = go.transform;
                _renderers[i] = sr;
                _origins[i] = pos;
                _phases[i] = Random.Range(0f, Mathf.PI * 2f);
                _speeds[i] = waterfallMist ? Random.Range(1.8f, 2.8f) : Random.Range(0.55f, 1.15f);
            }
        }

        private void Update()
        {
            if (_motes == null) return;

            float time = Time.time;
            for (int i = 0; i < _motes.Length; i++)
            {
                if (_motes[i] == null) continue;

                float p = time * _speeds[i] + _phases[i];
                bool waterfallMist = i < 8;

                if (waterfallMist)
                {
                    float dx = Mathf.Sin(p * 1.4f) * 0.22f;
                    float dy = Mathf.Cos(p * 1.1f) * 0.18f;
                    _motes[i].position = _origins[i] + new Vector2(dx, dy);
                    Color c = _renderers[i].color;
                    c.a = 0.22f + (Mathf.Sin(p * 2f) * 0.5f + 0.5f) * 0.28f;
                    _renderers[i].color = c;
                }
                else
                {
                    float dx = Mathf.Sin(p * 0.8f) * 0.55f;
                    float dy = Mathf.Cos(p * 0.65f) * 0.65f;
                    _motes[i].position = _origins[i] + new Vector2(dx, dy);
                    Color c = _renderers[i].color;
                    c.a = 0.15f + (Mathf.Sin(p * 1.7f) * 0.5f + 0.5f) * 0.42f;
                    _renderers[i].color = c;
                }
            }
        }
    }
}
