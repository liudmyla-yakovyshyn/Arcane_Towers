using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using ArcaneTowers.Arena;

namespace ArcaneTowers.VFX
{
    /// <summary>
    /// Менеджер 2D візуальних ефектів:
    /// вибух Вогняної кулі, аура Лікування, шторм Крижаної Бурі, крижані кристали на цілях,
    /// слеш-дуга меча, іскри розгону Вершника, прикликання духів, уламки веж та спливаючі числа.
    /// </summary>
    public class VFXManager : MonoBehaviour
    {
        public static VFXManager Instance { get; private set; }

        [Header("Спрайти VFX")]
        [SerializeField] private Sprite glowCircleSprite;
        [SerializeField] private Sprite healRingSprite;
        [SerializeField] private Sprite fireballRingSprite;
        [SerializeField] private Sprite freezeRingSprite;
        [SerializeField] private Sprite iceCrystalSprite;
        [SerializeField] private Sprite craterSprite;
        [SerializeField] private Sprite slashArcSprite;
        [SerializeField] private Sprite muzzleFlashSprite;
        [SerializeField] private Sprite dustPuffSprite;
        [SerializeField] private Sprite stoneChunkSprite;
        [SerializeField] private Sprite deployRuneSprite;

        private Font _combatFont;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            _combatFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void SetSprites(
            Sprite glow,
            Sprite healRing,
            Sprite fireballRing,
            Sprite freezeRing,
            Sprite iceCrystal,
            Sprite crater,
            Sprite slashArc,
            Sprite muzzleFlash,
            Sprite dustPuff,
            Sprite stoneChunk,
            Sprite deployRune)
        {
            glowCircleSprite = glow;
            healRingSprite = healRing;
            fireballRingSprite = fireballRing;
            freezeRingSprite = freezeRing;
            iceCrystalSprite = iceCrystal;
            craterSprite = crater;
            slashArcSprite = slashArc;
            muzzleFlashSprite = muzzleFlash;
            dustPuffSprite = dustPuff;
            stoneChunkSprite = stoneChunk;
            deployRuneSprite = deployRune;
        }

        public void SpawnHitSpark(Vector2 position, Color color, float scale = 0.55f)
        {
            StartCoroutine(AnimateBurst(position, glowCircleSprite, color, scale * 0.35f, scale * 1.45f, 0.22f, "VFX", 28, 0f));
        }

        public void SpawnDustPuff(Vector2 position, float scale = 0.42f)
        {
            if (dustPuffSprite == null) return;
            StartCoroutine(AnimateDust(position, scale, new Color(1f, 1f, 1f, 0.68f)));
        }

        public void SpawnChargeSpark(Vector2 position)
        {
            StartCoroutine(AnimateBurst(position, glowCircleSprite, new Color(1f, 0.86f, 0.28f, 0.88f), 0.22f, 0.72f, 0.20f, "VFX", 26, 0f));
        }

        public void SpawnSummonCircle(Vector2 position, Color color)
        {
            Sprite ring = deployRuneSprite != null ? deployRuneSprite : glowCircleSprite;
            StartCoroutine(AnimateBurst(position, ring, color, 0.3f, 1.7f, 0.45f, "Overlay", 22, 0f));
            StartCoroutine(SpawnTemporaryLight(position, color, 1.8f, 2.8f, 0.45f));
        }

        public void SpawnMeleeSlash(Vector2 origin, Vector2 dir, Color tint, float scale = 0.92f)
        {
            Sprite sp = slashArcSprite != null ? slashArcSprite : glowCircleSprite;
            if (sp == null) return;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
            StartCoroutine(AnimateBurst(origin + dir * 0.45f, sp, tint, scale * 0.55f, scale * 1.18f, 0.17f, "VFX", 34, angle));
        }

        public void SpawnMuzzleFlash(Vector2 pos, Vector2 dir, float scale = 0.65f, bool withSmoke = false)
        {
            Sprite sp = muzzleFlashSprite != null ? muzzleFlashSprite : glowCircleSprite;
            if (sp == null) return;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
            StartCoroutine(AnimateBurst(pos, sp, Color.white, scale * 0.4f, scale, 0.11f, "VFX", 35, angle));

            if (withSmoke && dustPuffSprite != null)
                StartCoroutine(AnimateSmokeDrift(pos, dir * 1.3f, 0.55f, 0.42f));
        }

        public void SpawnDeployRing(Vector2 position, Color teamColor)
        {
            Sprite ring = deployRuneSprite != null ? deployRuneSprite : glowCircleSprite;
            StartCoroutine(AnimateBurst(position, ring, teamColor, 0.35f, 1.55f, 0.38f, "Overlay", 18, Random.Range(0f, 360f)));
            StartCoroutine(AnimateBurst(position, glowCircleSprite, new Color(1f, 1f, 1f, 0.75f), 0.25f, 1.15f, 0.25f, "VFX", 25, 0f));
            SpawnDustPuff(position + new Vector2(-0.25f, -0.1f), 0.52f);
            SpawnDustPuff(position + new Vector2(0.25f, -0.1f), 0.52f);
        }

        public void SpawnFloatingNumber(Vector2 worldPos, string text, Color color, float fontSizeScale = 1f)
        {
            StartCoroutine(AnimateFloatingText(worldPos, text, color, fontSizeScale));
        }

        public void SpawnFreezeStorm(Vector2 position, float radius, float duration)
        {
            AdaptiveArenaCamera2D.Instance?.TriggerShake(0.16f, 0.26f);
            Sprite fRing = freezeRingSprite != null ? freezeRingSprite : healRingSprite;
            StartCoroutine(AnimateFreezeZone(position, fRing, radius, duration));
            StartCoroutine(AnimateBurst(position, glowCircleSprite, new Color(0.55f, 0.94f, 1f, 0.92f), 0.35f, radius * 1.25f, 0.32f, "VFX", 39, 0f));
            StartCoroutine(SpawnTemporaryLight(position, new Color(0.38f, 0.88f, 1f), 2.4f, radius * 2.1f, duration * 0.7f));
            SpawnDebrisParticles(position, iceCrystalSprite != null ? iceCrystalSprite : glowCircleSprite, new Color(0.75f, 0.96f, 1f), 12, 3.6f, true);
        }

        public void AttachIceCrystal(Transform targetParent, float duration, float scale = 0.85f)
        {
            if (targetParent == null || iceCrystalSprite == null) return;
            StartCoroutine(AnimateAttachedIce(targetParent, duration, scale));
        }

        public void SpawnKingWakePulse(Vector2 position, Color teamColor)
        {
            AdaptiveArenaCamera2D.Instance?.TriggerShake(0.22f, 0.35f);
            Sprite ring = deployRuneSprite != null ? deployRuneSprite : glowCircleSprite;
            StartCoroutine(AnimateBurst(position, ring, new Color(1f, 0.86f, 0.28f, 0.95f), 0.65f, 3.6f, 0.58f, "VFX", 38, 0f));
            StartCoroutine(AnimateBurst(position, glowCircleSprite, teamColor, 0.5f, 2.8f, 0.42f, "VFX", 37, 0f));
            StartCoroutine(SpawnTemporaryLight(position, new Color(1f, 0.84f, 0.32f), 2.8f, 5.2f, 0.65f));
            SpawnFloatingNumber(position + Vector2.up * 1.35f, "КОРОЛЬ ПРОКИНУВСЯ!", new Color(1f, 0.88f, 0.28f), 1.15f);
        }

        public void SpawnFireballExplosion(Vector2 position, float radius)
        {
            AdaptiveArenaCamera2D.Instance?.TriggerShake(0.28f, 0.38f);
            float targetScale = radius * 1.2f;
            StartCoroutine(AnimateBurst(position, fireballRingSprite, new Color(1f, 0.52f, 0.14f, 0.98f), 0.35f, targetScale, 0.44f, "VFX", 40, 0f));
            StartCoroutine(AnimateBurst(position, glowCircleSprite, new Color(1f, 0.92f, 0.42f, 0.95f), 0.3f, targetScale * 0.9f, 0.28f, "VFX", 41, 0f));
            StartCoroutine(SpawnTemporaryLight(position, new Color(1f, 0.58f, 0.18f), 3.4f, radius * 2.4f, 0.55f));
            StartCoroutine(SpawnFadeDecal(position, craterSprite, new Color(1f, 1f, 1f, 0.82f), radius * 0.8f, 5.0f));
            SpawnDebrisParticles(position, glowCircleSprite, new Color(1f, 0.48f, 0.12f), 16, 4.4f, false);
            for (int i = 0; i < 6; i++)
            {
                Vector2 dir = Random.insideUnitCircle.normalized;
                StartCoroutine(AnimateSmokeDrift(position + dir * 0.3f, dir * 1.8f, 0.85f, 0.65f));
            }
        }

        public void SpawnGolemDeathBurst(Vector2 position, float radius)
        {
            AdaptiveArenaCamera2D.Instance?.TriggerShake(0.18f, 0.25f);
            Sprite chunk = stoneChunkSprite != null ? stoneChunkSprite : glowCircleSprite;
            SpawnDebrisParticles(position, chunk, Color.white, 10, 3.8f, true);
            StartCoroutine(AnimateBurst(position, glowCircleSprite, new Color(0.55f, 0.92f, 1f, 0.85f), 0.35f, radius * 1.1f, 0.32f, "VFX", 35, 0f));
        }

        public void SpawnHealAura(Vector2 position, float radius, float duration)
        {
            StartCoroutine(AnimateHealAura(position, radius, duration));
            StartCoroutine(SpawnTemporaryLight(position, new Color(0.42f, 1f, 0.58f), 1.9f, radius * 2.0f, duration));
        }

        public void SpawnTowerDestruction(Vector2 position, Color teamColor)
        {
            AdaptiveArenaCamera2D.Instance?.TriggerShake(0.42f, 0.58f);
            StartCoroutine(AnimateBurst(position, fireballRingSprite, new Color(1f, 0.68f, 0.24f, 0.98f), 0.6f, 3.8f, 0.58f, "VFX", 44, 0f));
            StartCoroutine(SpawnTemporaryLight(position, new Color(1f, 0.68f, 0.26f), 3.8f, 6.2f, 0.75f));

            Sprite chunk = stoneChunkSprite != null ? stoneChunkSprite : glowCircleSprite;
            SpawnDebrisParticles(position, chunk, Color.white, 16, 5.2f, true);
            SpawnDebrisParticles(position, glowCircleSprite, teamColor, 12, 4.0f, false);

            for (int i = 0; i < 8; i++)
            {
                Vector2 dir = Random.insideUnitCircle.normalized;
                StartCoroutine(AnimateSmokeDrift(position + dir * 0.4f, dir * 2.1f, 1.15f, 0.85f));
            }
        }

        private IEnumerator AnimateAttachedIce(Transform parent, float duration, float scale)
        {
            GameObject go = new GameObject("IceEncase");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = iceCrystalSprite;
            sr.sortingLayerName = "VFX";
            sr.sortingOrder = 30;
            sr.color = new Color(0.75f, 0.96f, 1f, 0.82f);

            float t = 0f;
            while (t < duration && parent != null)
            {
                t += Time.deltaTime;
                float pop = t < 0.14f ? Mathf.Lerp(0.2f, scale, t / 0.14f) : scale;
                go.transform.localScale = Vector3.one * pop;
                if (t > duration - 0.25f)
                {
                    float a = Mathf.Lerp(0.82f, 0f, (t - (duration - 0.25f)) / 0.25f);
                    sr.color = new Color(0.75f, 0.96f, 1f, a);
                }
                yield return null;
            }
            if (go != null) Destroy(go);
        }

        private IEnumerator AnimateFreezeZone(Vector2 pos, Sprite sp, float radius, float duration)
        {
            if (sp == null) yield break;
            GameObject go = new GameObject("VfxFreezeZone");
            go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingLayerName = "Overlay";
            sr.sortingOrder = 21;

            float targetScale = radius * 0.88f;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / 0.2f);
                go.transform.localScale = Vector3.one * Mathf.Lerp(0.3f, targetScale, k);
                go.transform.Rotate(0f, 0f, -24f * Time.deltaTime);
                float alpha = t > duration - 0.4f ? Mathf.Lerp(0.88f, 0f, (t - (duration - 0.4f)) / 0.4f) : 0.88f;
                sr.color = new Color(0.68f, 0.96f, 1f, alpha);
                yield return null;
            }
            Destroy(go);
        }

        private void SpawnDebrisParticles(Vector2 origin, Sprite sp, Color color, int count, float speed, bool spinAndBounce)
        {
            if (sp == null) return;
            for (int i = 0; i < count; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                Vector2 vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(speed * 0.35f, speed);
                float size = spinAndBounce ? Random.Range(0.36f, 0.68f) : Random.Range(0.18f, 0.34f);
                StartCoroutine(AnimateDebris(origin, sp, vel, color, size, Random.Range(0.45f, 0.85f), spinAndBounce));
            }
        }

        private IEnumerator AnimateDebris(Vector2 origin, Sprite sp, Vector2 velocity, Color color, float size, float life, bool spinAndBounce)
        {
            GameObject go = new GameObject("VfxDebris");
            go.transform.position = origin;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingLayerName = "VFX";
            sr.sortingOrder = 32;
            sr.color = color;
            go.transform.localScale = Vector3.one * size;

            float rotSpeed = spinAndBounce ? Random.Range(-520f, 520f) : 0f;
            float t = 0f;
            Vector2 flatPos = origin;

            while (t < life)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / life);
                flatPos += velocity * (1f - k * 0.55f) * Time.deltaTime;

                float bounceY = spinAndBounce ? Mathf.Abs(Mathf.Sin(k * Mathf.PI * 2.2f)) * (1f - k) * 0.85f : 0f;
                go.transform.position = new Vector3(flatPos.x, flatPos.y + bounceY, 0f);
                if (spinAndBounce)
                    go.transform.Rotate(0f, 0f, rotSpeed * Time.deltaTime);

                Color c = color;
                c.a = k > 0.65f ? Mathf.Lerp(1f, 0f, (k - 0.65f) / 0.35f) : 1f;
                sr.color = c;
                yield return null;
            }
            Destroy(go);
        }

        private IEnumerator AnimateDust(Vector2 pos, float targetScale, Color tint)
        {
            GameObject go = new GameObject("DustPuff");
            go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = dustPuffSprite;
            sr.sortingLayerName = "Shadows";
            sr.sortingOrder = 8;

            float life = 0.34f;
            float t = 0f;
            Vector2 drift = new Vector2(Random.Range(-0.25f, 0.25f), Random.Range(0.15f, 0.35f));

            while (t < life)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / life);
                go.transform.position = pos + drift * k;
                go.transform.localScale = Vector3.one * Mathf.Lerp(targetScale * 0.45f, targetScale * 1.25f, k);
                sr.color = new Color(tint.r, tint.g, tint.b, Mathf.Lerp(tint.a, 0f, k));
                yield return null;
            }
            Destroy(go);
        }

        private IEnumerator AnimateSmokeDrift(Vector2 startPos, Vector2 velocity, float scale, float life)
        {
            GameObject go = new GameObject("SmokePuff");
            go.transform.position = startPos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = dustPuffSprite;
            sr.sortingLayerName = "VFX";
            sr.sortingOrder = 26;

            float t = 0f;
            while (t < life)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / life);
                go.transform.position = startPos + velocity * k;
                go.transform.localScale = Vector3.one * Mathf.Lerp(scale * 0.5f, scale * 1.4f, k);
                sr.color = new Color(0.82f, 0.84f, 0.88f, Mathf.Lerp(0.65f, 0f, k));
                yield return null;
            }
            Destroy(go);
        }

        private IEnumerator AnimateFloatingText(Vector2 startPos, string content, Color color, float sizeMult)
        {
            GameObject go = new GameObject("FloatingCombatText");
            go.transform.position = startPos + new Vector2(Random.Range(-0.18f, 0.18f), 0.15f);

            TextMesh tm = go.AddComponent<TextMesh>();
            if (_combatFont != null)
            {
                tm.font = _combatFont;
                MeshRenderer mr = go.GetComponent<MeshRenderer>();
                if (mr != null)
                {
                    mr.sharedMaterial = _combatFont.material;
                    mr.sortingLayerName = "WorldUI";
                    mr.sortingOrder = 40;
                }
            }
            tm.text = content;
            tm.fontSize = 42;
            tm.characterSize = 0.085f * sizeMult;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            tm.color = color;

            float duration = 0.72f;
            float t = 0f;
            Vector3 origin = go.transform.position;

            while (t < duration)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / duration);
                float pop = k < 0.22f ? Mathf.Lerp(0.45f, 1.18f, k / 0.22f) : Mathf.Lerp(1.18f, 0.92f, (k - 0.22f) / 0.78f);
                go.transform.localScale = Vector3.one * pop;
                go.transform.position = origin + new Vector3(0f, Mathf.Sin(k * Mathf.PI * 0.5f) * 0.85f, 0f);

                Color c = color;
                c.a = k > 0.55f ? Mathf.Lerp(1f, 0f, (k - 0.55f) / 0.45f) : 1f;
                tm.color = c;
                yield return null;
            }
            Destroy(go);
        }

        private IEnumerator AnimateBurst(Vector2 pos, Sprite sprite, Color color, float startScale, float endScale, float duration, string layer, int order, float rotDeg)
        {
            if (sprite == null) yield break;

            GameObject go = new GameObject("VfxBurst");
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, 0f, rotDeg);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerName = layer;
            sr.sortingOrder = order;
            sr.color = color;

            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / duration);
                float eased = 1f - Mathf.Pow(1f - k, 3f);
                go.transform.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, eased);
                Color c = color;
                c.a = Mathf.Lerp(color.a, 0f, k * k);
                sr.color = c;
                yield return null;
            }
            Destroy(go);
        }

        private IEnumerator AnimateHealAura(Vector2 pos, float radius, float duration)
        {
            if (healRingSprite == null) yield break;

            GameObject go = new GameObject("VfxHealAura");
            go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = healRingSprite;
            sr.sortingLayerName = "Overlay";
            sr.sortingOrder = 20;

            float targetScale = radius * 0.88f;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float pulse = 1f + Mathf.Sin(t * 7.5f) * 0.065f;
                go.transform.localScale = Vector3.one * (targetScale * pulse);
                go.transform.Rotate(0f, 0f, 28f * Time.deltaTime);

                float alpha = t > duration - 0.45f ? Mathf.Lerp(0.88f, 0f, (t - (duration - 0.45f)) / 0.45f) : 0.88f;
                sr.color = new Color(0.72f, 1f, 0.80f, alpha);
                yield return null;
            }
            Destroy(go);
        }

        private IEnumerator SpawnFadeDecal(Vector2 pos, Sprite sprite, Color color, float scale, float duration)
        {
            if (sprite == null) yield break;

            GameObject go = new GameObject("VfxCrater");
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * scale;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerName = "Overlay";
            sr.sortingOrder = 5;
            sr.color = color;

            yield return new WaitForSeconds(duration * 0.65f);

            float fadeTime = duration * 0.35f;
            float t = 0f;
            while (t < fadeTime)
            {
                t += Time.deltaTime;
                Color c = color;
                c.a = Mathf.Lerp(color.a, 0f, t / fadeTime);
                sr.color = c;
                yield return null;
            }
            Destroy(go);
        }

        private IEnumerator SpawnTemporaryLight(Vector2 pos, Color color, float peakIntensity, float outerRadius, float duration)
        {
            GameObject go = new GameObject("VfxLight2D");
            go.transform.position = pos;
            Light2D light2D = go.AddComponent<Light2D>();
            light2D.lightType = Light2D.LightType.Point;
            light2D.color = color;
            light2D.intensity = peakIntensity;
            light2D.pointLightInnerRadius = outerRadius * 0.25f;
            light2D.pointLightOuterRadius = outerRadius;
            light2D.falloffIntensity = 0.62f;

            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                light2D.intensity = Mathf.Lerp(peakIntensity, 0f, t / duration);
                yield return null;
            }
            Destroy(go);
        }
    }
}
