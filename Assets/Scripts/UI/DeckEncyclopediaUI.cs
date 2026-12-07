using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ArcaneTowers.Audio;
using ArcaneTowers.Core;
using ArcaneTowers.Data;

namespace ArcaneTowers.UI
{
    /// <summary>
    /// Енциклопедія колоди: сітка з 9 карток та інспектор характеристик вибраної карти.
    /// </summary>
    public class DeckEncyclopediaUI : MonoBehaviour
    {
        [SerializeField] private Transform cardsGridContainer;
        [SerializeField] private Button closeButton;
        [SerializeField] private Sprite cardFrameSprite;
        [SerializeField] private Sprite manaGemSprite;

        [Header("Інспектор вибраної карти праворуч")]
        [SerializeField] private Image detailPortraitImg;
        [SerializeField] private Image detailUnitModelImg;
        [SerializeField] private Text detailTitleTxt;
        [SerializeField] private Text detailCostTxt;
        [SerializeField] private Text detailRarityBadgeTxt;
        [SerializeField] private Text detailTargetDomainTxt;
        [SerializeField] private Image stat1BarFill;
        [SerializeField] private Text stat1LabelTxt;
        [SerializeField] private Image stat2BarFill;
        [SerializeField] private Text stat2LabelTxt;
        [SerializeField] private Image stat3BarFill;
        [SerializeField] private Text stat3LabelTxt;
        [SerializeField] private Text detailDescriptionTxt;

        private readonly List<Image> _slotHighlights = new List<Image>();
        private IReadOnlyList<CardData> _cards;
        private bool _built;

        public void ConfigureInspector(
            Transform gridContainer,
            Button closeBtn,
            Sprite cardFrame,
            Sprite manaGem,
            Image portrait,
            Image unitModel,
            Text title,
            Text cost,
            Text rarityTxt,
            Text targetTxt,
            Image bar1, Text lbl1,
            Image bar2, Text lbl2,
            Image bar3, Text lbl3,
            Text descTxt)
        {
            cardsGridContainer = gridContainer;
            closeButton = closeBtn;
            cardFrameSprite = cardFrame;
            manaGemSprite = manaGem;
            detailPortraitImg = portrait;
            detailUnitModelImg = unitModel;
            detailTitleTxt = title;
            detailCostTxt = cost;
            detailRarityBadgeTxt = rarityTxt;
            detailTargetDomainTxt = targetTxt;
            stat1BarFill = bar1;
            stat1LabelTxt = lbl1;
            stat2BarFill = bar2;
            stat2LabelTxt = lbl2;
            stat3BarFill = bar3;
            stat3LabelTxt = lbl3;
            detailDescriptionTxt = descTxt;
        }

        private void Awake()
        {
            if (closeButton != null)
                closeButton.onClick.AddListener(Hide);
        }

        private void Update()
        {
            // Живе дихання 2.5D модельки юніта в інспекторі
            if (detailUnitModelImg != null && detailUnitModelImg.enabled)
            {
                float bob = Mathf.Sin(Time.unscaledTime * 3.8f) * 5f;
                float s = 1f + Mathf.Sin(Time.unscaledTime * 3.8f) * 0.04f;
                detailUnitModelImg.rectTransform.anchoredPosition = new Vector2(88f, bob);
                detailUnitModelImg.rectTransform.localScale = Vector3.one * s;
            }
        }

        private void OnDestroy()
        {
            if (closeButton != null)
                closeButton.onClick.RemoveListener(Hide);
        }

        public void Show(IReadOnlyList<CardData> cards, Font font)
        {
            _cards = cards;
            gameObject.SetActive(true);

            if (!_built && cards != null)
            {
                BuildGridCards(cards, font);
                _built = true;
            }

            if (_cards != null && _cards.Count > 0)
                SelectCard(0);
        }

        public void Hide()
        {
            AudioManager.Instance?.PlaySfx(SfxType.UiClick, 0.65f);
            gameObject.SetActive(false);
        }

        private void BuildGridCards(IReadOnlyList<CardData> cards, Font font)
        {
            if (cardsGridContainer == null) return;
            _slotHighlights.Clear();

            for (int i = cardsGridContainer.childCount - 1; i >= 0; i--)
                Destroy(cardsGridContainer.GetChild(i).gameObject);

            for (int i = 0; i < cards.Count; i++)
            {
                CardData card = cards[i];
                if (card == null) continue;
                int capturedIndex = i;

                GameObject cardBtnObj = new GameObject($"GridCard_{card.CardId}", typeof(RectTransform), typeof(Image), typeof(Button));
                cardBtnObj.transform.SetParent(cardsGridContainer, false);
                Image frameImg = cardBtnObj.GetComponent<Image>();
                frameImg.sprite = cardFrameSprite;
                frameImg.type = Image.Type.Sliced;
                frameImg.color = Color.white;

                // Золота облямівка вибраної карти
                GameObject hiObj = new GameObject("SelectedOutline", typeof(RectTransform), typeof(Image));
                hiObj.transform.SetParent(cardBtnObj.transform, false);
                RectTransform hiRt = hiObj.GetComponent<RectTransform>();
                hiRt.anchorMin = Vector2.zero;
                hiRt.anchorMax = Vector2.one;
                hiRt.offsetMin = new Vector2(-6f, -6f);
                hiRt.offsetMax = new Vector2(6f, 6f);
                Image hiImg = hiObj.GetComponent<Image>();
                hiImg.color = new Color(1f, 0.86f, 0.22f, 0.85f);
                hiImg.raycastTarget = false;
                hiObj.transform.SetAsFirstSibling();
                _slotHighlights.Add(hiImg);

                // Портрет
                GameObject iconGo = new GameObject("Portrait", typeof(RectTransform), typeof(Image));
                iconGo.transform.SetParent(cardBtnObj.transform, false);
                RectTransform iconRt = iconGo.GetComponent<RectTransform>();
                iconRt.anchorMin = new Vector2(0.08f, 0.26f);
                iconRt.anchorMax = new Vector2(0.92f, 0.92f);
                iconRt.offsetMin = Vector2.zero;
                iconRt.offsetMax = Vector2.zero;
                Image iconImg = iconGo.GetComponent<Image>();
                iconImg.sprite = card.Icon;
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;

                // Назва внизу картки
                CreateSmallText(cardBtnObj.transform, card.CardName, font, 16, TextAnchor.MiddleCenter, Color.white,
                    new Vector2(0.05f, 0.04f), new Vector2(0.95f, 0.25f));

                // Кристал мани
                GameObject gemGo = new GameObject("Gem", typeof(RectTransform), typeof(Image));
                gemGo.transform.SetParent(cardBtnObj.transform, false);
                RectTransform gemRt = gemGo.GetComponent<RectTransform>();
                gemRt.anchorMin = new Vector2(0f, 1f);
                gemRt.anchorMax = new Vector2(0f, 1f);
                gemRt.anchoredPosition = new Vector2(16f, -16f);
                gemRt.sizeDelta = new Vector2(44f, 44f);
                Image gemImg = gemGo.GetComponent<Image>();
                gemImg.sprite = manaGemSprite;
                gemImg.raycastTarget = false;

                CreateSmallText(gemGo.transform, card.ManaCost.ToString(), font, 22, TextAnchor.MiddleCenter, Color.white,
                    Vector2.zero, Vector2.one);

                Button btn = cardBtnObj.GetComponent<Button>();
                btn.targetGraphic = frameImg;
                btn.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlaySfx(SfxType.UiClick, 0.6f);
                    SelectCard(capturedIndex);
                });
            }
        }

        private void SelectCard(int index)
        {
            if (_cards == null || index < 0 || index >= _cards.Count) return;

            for (int i = 0; i < _slotHighlights.Count; i++)
            {
                if (_slotHighlights[i] != null)
                    _slotHighlights[i].enabled = (i == index);
            }

            CardData c = _cards[index];
            if (c == null) return;

            if (detailPortraitImg != null)
            {
                detailPortraitImg.sprite = c.Icon;
                detailPortraitImg.rectTransform.anchoredPosition = c.UnitData != null ? new Vector2(-72f, 0f) : Vector2.zero;
            }

            if (detailUnitModelImg != null)
            {
                Sprite modelSp = c.UnitData != null ? c.UnitData.GetBodySprite(Team.Blue) : null;
                detailUnitModelImg.enabled = modelSp != null;
                detailUnitModelImg.sprite = modelSp;
            }

            if (detailTitleTxt != null) detailTitleTxt.text = c.CardName.ToUpperInvariant();
            if (detailCostTxt != null) detailCostTxt.text = c.ManaCost.ToString();

            bool isEpic = index >= 6;
            if (detailRarityBadgeTxt != null)
            {
                detailRarityBadgeTxt.text = isEpic ? "★ УНІКАЛЬНА МЕХАНІКА" : "● КЛАСИЧНА КАРТА";
                detailRarityBadgeTxt.color = isEpic ? new Color(1f, 0.82f, 0.24f) : new Color(0.66f, 0.88f, 1f);
            }

            if (c.CardType == CardType.Spell)
            {
                if (detailTargetDomainTxt != null)
                    detailTargetDomainTxt.text = "Тип: Заклинання  •  Дія в будь-якій точці арени";

                if (c.SpellKind == SpellEffectKind.HealAura)
                {
                    SetStatBar(stat1BarFill, stat1LabelTxt, $"Тривалість аури: {c.SpellDuration:0.0} с", c.SpellDuration / 5f);
                    SetStatBar(stat2BarFill, stat2LabelTxt, $"Сумарне лікування: +{c.SpellHealPerTick * c.SpellTicks:0} HP", (c.SpellHealPerTick * c.SpellTicks) / 400f);
                    SetStatBar(stat3BarFill, stat3LabelTxt, $"Радіус дії: {c.SpellRadius:0.0} м", c.SpellRadius / 4f);
                }
                else if (c.SpellKind == SpellEffectKind.FreezeStorm)
                {
                    SetStatBar(stat1BarFill, stat1LabelTxt, $"Повна заморозка: {c.SpellDuration:0.0} с", c.SpellDuration / 4f);
                    SetStatBar(stat2BarFill, stat2LabelTxt, $"Крижана шкода: {c.SpellDamage:0}", c.SpellDamage / 350f);
                    SetStatBar(stat3BarFill, stat3LabelTxt, $"Радіус бурі: {c.SpellRadius:0.0} м", c.SpellRadius / 4f);
                }
                else
                {
                    SetStatBar(stat1BarFill, stat1LabelTxt, "Тип ураження: Миттєвий вибух по площі", 0.85f);
                    SetStatBar(stat2BarFill, stat2LabelTxt, $"Шкода метеора: {c.SpellDamage:0}", c.SpellDamage / 350f);
                    SetStatBar(stat3BarFill, stat3LabelTxt, $"Радіус вибуху: {c.SpellRadius:0.0} м", c.SpellRadius / 4f);
                }
            }
            else if (c.UnitData != null)
            {
                UnitData u = c.UnitData;
                string domainStr = u.TargetDomain switch
                {
                    TargetDomain.GroundOnly => "Наземні цілі",
                    TargetDomain.GroundAndAir => "Земля + Повітря",
                    _ => "Лише споруди"
                };
                string moveStr = u.IsFlying ? "Повітряний юніт" : "Наземне військо";
                if (detailTargetDomainTxt != null)
                    detailTargetDomainTxt.text = $"{moveStr}  •  Цілі: {domainStr}";

                SetStatBar(stat1BarFill, stat1LabelTxt, $"Здоров'я (HP): {u.MaxHealth:0}", u.MaxHealth / 1500f);
                string dmgExtra = u.CanCharge ? $" (Крит штурму: {u.AttackDamage * u.ChargeDamageMultiplier:0}!)" : "";
                SetStatBar(stat2BarFill, stat2LabelTxt, $"Шкода удару: {u.AttackDamage:0}{dmgExtra}", u.AttackDamage / 140f);
                SetStatBar(stat3BarFill, stat3LabelTxt, $"Швидкість: {u.MoveSpeed:0.0}  |  Дальність: {u.AttackRange:0.1}", u.MoveSpeed / 2.6f);
            }

            if (detailDescriptionTxt != null)
                detailDescriptionTxt.text = c.Description;
        }

        private static void SetStatBar(Image fill, Text label, string text, float ratio)
        {
            if (label != null) label.text = text;
            if (fill != null) fill.fillAmount = Mathf.Clamp(ratio, 0.12f, 1.0f);
        }

        private static void CreateSmallText(Transform parent, string content, Font font, int size, TextAnchor align, Color color, Vector2 min, Vector2 max)
        {
            GameObject go = new GameObject("Lbl", typeof(RectTransform), typeof(Text), typeof(Outline));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = new Vector2(4f, 1f);
            rt.offsetMax = new Vector2(-4f, -1f);

            Text t = go.GetComponent<Text>();
            t.font = font;
            t.text = content;
            t.fontSize = size;
            t.fontStyle = FontStyle.Bold;
            t.alignment = align;
            t.color = color;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 10;
            t.resizeTextMaxSize = size;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;

            Outline ol = go.GetComponent<Outline>();
            ol.effectColor = new Color(0.04f, 0.04f, 0.08f, 0.94f);
            ol.effectDistance = new Vector2(1.5f, -1.5f);
        }
    }
}
