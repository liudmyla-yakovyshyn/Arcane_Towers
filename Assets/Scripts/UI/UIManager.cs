using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using ArcaneTowers.Arena;
using ArcaneTowers.Audio;
using ArcaneTowers.Core;
using ArcaneTowers.Data;

namespace ArcaneTowers.UI
{
    /// <summary>
    /// Головний менеджер інтерфейсу: керує Заставкою, Головним меню, Енциклопедією колоди,
    /// бойовим HUD, тактичною висадкою карт (клік/тап + Drag & Drop), Паузою та екраном GameOver.
    /// Має соковиті пружинні UI-анімації банерів, кнопок та індикатора еліксиру.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        [Header("Екрани")]
        [SerializeField] private SplashScreenUI splashScreen;
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private DeckEncyclopediaUI deckEncyclopedia;
        [SerializeField] private GameObject battleHudPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject gameOverPanel;

        [Header("Головне меню")]
        [SerializeField] private Button playButton;
        [SerializeField] private Button deckButton;
        [SerializeField] private Button diffNormalBtn;
        [SerializeField] private Button diffTacticalBtn;
        [SerializeField] private Button diffMasterBtn;
        [SerializeField] private Text diffDescriptionText;
        [SerializeField] private Button menuMusicBtn;
        [SerializeField] private Text menuMusicLabel;
        [SerializeField] private Button menuSfxBtn;
        [SerializeField] private Text menuSfxLabel;

        [Header("Бойовий HUD")]
        [SerializeField] private ArenaInputOverlayUI arenaInputOverlay;
        [SerializeField] private DeploymentZoneOverlay2D deploymentOverlay;
        [SerializeField] private Text timerText;
        [SerializeField] private Text crownsText;
        [SerializeField] private Text elixirValueText;
        [SerializeField] private Image elixirContinuousFill;
        [SerializeField] private GameObject doubleElixirBadge;
        [SerializeField] private Image[] elixirSegments;
        [SerializeField] private CardSlotUI[] cardSlots;
        [SerializeField] private Image nextCardIcon;
        [SerializeField] private Text nextCardCostText;
        [SerializeField] private Button pauseButton;

        [Header("Бойовий банер")]
        [SerializeField] private GameObject bannerContainer;
        [SerializeField] private Text bannerText;

        [Header("Пауза")]
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button pauseRestartButton;
        [SerializeField] private Button pauseMusicBtn;
        [SerializeField] private Text pauseMusicLabel;
        [SerializeField] private Button pauseSfxBtn;
        [SerializeField] private Text pauseSfxLabel;
        [SerializeField] private Button pauseMenuButton;

        [Header("Екран результату")]
        [SerializeField] private Text resultTitleText;
        [SerializeField] private Text resultSubtitleText;
        [SerializeField] private Text resultCrownsText;
        [SerializeField] private Button gameOverRestartBtn;
        [SerializeField] private Button gameOverMenuBtn;

        private int _selectedSlot = -1;
        private int _draggingSlot = -1;
        private Vector2 _dragStartScreenPos;
        private int _lastWholeElixir = 5;
        private float _elixirPulseTimer;
        private Coroutine _bannerRoutine;
        private Camera _mainCam;
        private Font _uiFont;

        public void ConfigurePanels(
            SplashScreenUI splash,
            GameObject mainMenu,
            DeckEncyclopediaUI deck,
            GameObject hud,
            GameObject pause,
            GameObject gameOver)
        {
            splashScreen = splash;
            mainMenuPanel = mainMenu;
            deckEncyclopedia = deck;
            battleHudPanel = hud;
            pausePanel = pause;
            gameOverPanel = gameOver;
        }

        public void ConfigureMainMenu(
            Button play, Button deck,
            Button dNorm, Button dTact, Button dMast, Text diffDesc,
            Button musBtn, Text musLbl,
            Button sfxBtn, Text sfxLbl)
        {
            playButton = play;
            deckButton = deck;
            diffNormalBtn = dNorm;
            diffTacticalBtn = dTact;
            diffMasterBtn = dMast;
            diffDescriptionText = diffDesc;
            menuMusicBtn = musBtn;
            menuMusicLabel = musLbl;
            menuSfxBtn = sfxBtn;
            menuSfxLabel = sfxLbl;
        }

        [Header("Спрайти перемикача складності")]
        [SerializeField] private Sprite activeDiffSprite;
        [SerializeField] private Sprite inactiveDiffSprite;

        public void ConfigureDifficultySprites(Sprite activeSp, Sprite inactiveSp)
        {
            activeDiffSprite = activeSp;
            inactiveDiffSprite = inactiveSp;
        }

        public void ConfigureBattleHud(
            ArenaInputOverlayUI inputOverlay,
            DeploymentZoneOverlay2D zoneOverlay,
            Text timer, Text crowns, Text elixirVal, Image continuousFill, GameObject dblBadge,
            Image[] segments, CardSlotUI[] slots, Image nextIcon, Text nextCost,
            Button pauseBtn, GameObject bannerObj, Text bannerLbl)
        {
            arenaInputOverlay = inputOverlay;
            deploymentOverlay = zoneOverlay;
            timerText = timer;
            crownsText = crowns;
            elixirValueText = elixirVal;
            elixirContinuousFill = continuousFill;
            doubleElixirBadge = dblBadge;
            elixirSegments = segments;
            cardSlots = slots;
            nextCardIcon = nextIcon;
            nextCardCostText = nextCost;
            pauseButton = pauseBtn;
            bannerContainer = bannerObj;
            bannerText = bannerLbl;
        }

        public void ConfigurePauseAndGameOver(
            Button resBtn, Button pRestart,
            Button pMus, Text pMusLbl, Button pSfx, Text pSfxLbl, Button pMenu,
            Text rTitle, Text rSub, Text rCrowns, Button goRestart, Button goMenu)
        {
            resumeButton = resBtn;
            pauseRestartButton = pRestart;
            pauseMusicBtn = pMus;
            pauseMusicLabel = pMusLbl;
            pauseSfxBtn = pSfx;
            pauseSfxLabel = pSfxLbl;
            pauseMenuButton = pMenu;
            resultTitleText = rTitle;
            resultSubtitleText = rSub;
            resultCrownsText = rCrowns;
            gameOverRestartBtn = goRestart;
            gameOverMenuBtn = goMenu;
        }

        private void Awake()
        {
            _mainCam = Camera.main;
            _uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BindStaticButtons();
            BindCardSlotEvents();
        }

        private void Start()
        {
            SubscribeGameEvents();
            RefreshSettingsLabels();
            UpdateDifficultyVisuals(GameManager.Instance != null ? GameManager.Instance.SelectedDifficulty : AIDifficulty.Tactical);

            if (bannerContainer != null)
                bannerContainer.SetActive(false);

            if (GameManager.Instance != null)
                HandleScreenStateChanged(GameManager.Instance.ScreenState);
        }

        private void Update()
        {
            float t = Time.unscaledTime;

            // Жива пульсація головної кнопки "В БІЙ!" у меню
            if (mainMenuPanel != null && mainMenuPanel.activeSelf && playButton != null)
            {
                float s = 1f + Mathf.Sin(t * 3.6f) * 0.032f;
                playButton.transform.localScale = Vector3.one * s;
            }

            // Пульсація бейджа 2X Еліксир та лічильника еліксиру
            if (doubleElixirBadge != null && doubleElixirBadge.activeSelf)
            {
                float p = 1f + Mathf.Sin(t * 6.5f) * 0.08f;
                doubleElixirBadge.transform.localScale = Vector3.one * p;
            }

            if (_elixirPulseTimer > 0f && elixirValueText != null)
            {
                _elixirPulseTimer -= Time.unscaledDeltaTime;
                float k = 1f - Mathf.Clamp01(_elixirPulseTimer / 0.22f);
                float boost = 1f + Mathf.Sin(k * Mathf.PI) * 0.28f;
                elixirValueText.transform.localScale = Vector3.one * boost;
            }
        }

        private void OnDestroy()
        {
            UnsubscribeGameEvents();
            UnbindCardSlotEvents();
        }

        private void BindStaticButtons()
        {
            if (splashScreen != null) splashScreen.OnContinueRequested += HandleSplashContinue;
            if (playButton != null)
            {
                playButton.onClick.AddListener(HandlePlayClicked);
                DragToBattleTriggerUI dragTrigger = playButton.GetComponent<DragToBattleTriggerUI>();
                if (dragTrigger != null)
                    dragTrigger.OnLaunchBattle += HandlePlayClicked;
            }
            if (deckButton != null) deckButton.onClick.AddListener(HandleDeckClicked);
            if (diffNormalBtn != null) diffNormalBtn.onClick.AddListener(HandleSelectNormal);
            if (diffTacticalBtn != null) diffTacticalBtn.onClick.AddListener(HandleSelectTactical);
            if (diffMasterBtn != null) diffMasterBtn.onClick.AddListener(HandleSelectMaster);
            if (menuMusicBtn != null) menuMusicBtn.onClick.AddListener(HandleToggleMusic);
            if (menuSfxBtn != null) menuSfxBtn.onClick.AddListener(HandleToggleSfx);

            if (pauseButton != null) pauseButton.onClick.AddListener(HandlePauseClicked);
            if (resumeButton != null) resumeButton.onClick.AddListener(HandleResumeClicked);
            if (pauseRestartButton != null) pauseRestartButton.onClick.AddListener(HandleRestartClicked);
            if (pauseMusicBtn != null) pauseMusicBtn.onClick.AddListener(HandleToggleMusic);
            if (pauseSfxBtn != null) pauseSfxBtn.onClick.AddListener(HandleToggleSfx);
            if (pauseMenuButton != null) pauseMenuButton.onClick.AddListener(HandleMenuClicked);

            if (gameOverRestartBtn != null) gameOverRestartBtn.onClick.AddListener(HandleRestartClicked);
            if (gameOverMenuBtn != null) gameOverMenuBtn.onClick.AddListener(HandleMenuClicked);

            if (arenaInputOverlay != null)
            {
                arenaInputOverlay.OnArenaPointerDown += HandleArenaPointerDown;
                arenaInputOverlay.OnArenaPointerMove += HandleArenaPointerMove;
            }
        }

        private void BindCardSlotEvents()
        {
            if (cardSlots == null) return;
            for (int i = 0; i < cardSlots.Length; i++)
            {
                if (cardSlots[i] == null) continue;
                cardSlots[i].OnSlotSelected += HandleSlotSelected;
                cardSlots[i].OnSlotDragStarted += HandleSlotDragStarted;
                cardSlots[i].OnSlotDragging += HandleSlotDragging;
                cardSlots[i].OnSlotDragEnded += HandleSlotDragEnded;
            }
        }

        private void UnbindCardSlotEvents()
        {
            if (splashScreen != null) splashScreen.OnContinueRequested -= HandleSplashContinue;
            if (playButton != null)
            {
                DragToBattleTriggerUI dragTrigger = playButton.GetComponent<DragToBattleTriggerUI>();
                if (dragTrigger != null)
                    dragTrigger.OnLaunchBattle -= HandlePlayClicked;
            }
            if (arenaInputOverlay != null)
            {
                arenaInputOverlay.OnArenaPointerDown -= HandleArenaPointerDown;
                arenaInputOverlay.OnArenaPointerMove -= HandleArenaPointerMove;
            }

            if (cardSlots == null) return;
            for (int i = 0; i < cardSlots.Length; i++)
            {
                if (cardSlots[i] == null) continue;
                cardSlots[i].OnSlotSelected -= HandleSlotSelected;
                cardSlots[i].OnSlotDragStarted -= HandleSlotDragStarted;
                cardSlots[i].OnSlotDragging -= HandleSlotDragging;
                cardSlots[i].OnSlotDragEnded -= HandleSlotDragEnded;
            }
        }

        private void SubscribeGameEvents()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null) return;

            gm.OnScreenStateChanged += HandleScreenStateChanged;
            gm.OnTimerUpdated += HandleTimerUpdated;
            gm.OnCrownsChanged += HandleCrownsChanged;
            gm.OnDoubleElixirStarted += HandleDoubleElixirStarted;
            gm.OnBattleBannerRequested += HandleBannerRequested;
            gm.OnMatchEnded += HandleMatchEnded;

            if (gm.PlayerMana != null)
                gm.PlayerMana.OnManaChanged += HandleManaChanged;

            if (gm.PlayerDeck != null)
                gm.PlayerDeck.OnHandChanged += HandleHandChanged;
        }

        private void UnsubscribeGameEvents()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null) return;

            gm.OnScreenStateChanged -= HandleScreenStateChanged;
            gm.OnTimerUpdated -= HandleTimerUpdated;
            gm.OnCrownsChanged -= HandleCrownsChanged;
            gm.OnDoubleElixirStarted -= HandleDoubleElixirStarted;
            gm.OnBattleBannerRequested -= HandleBannerRequested;
            gm.OnMatchEnded -= HandleMatchEnded;

            if (gm.PlayerMana != null)
                gm.PlayerMana.OnManaChanged -= HandleManaChanged;

            if (gm.PlayerDeck != null)
                gm.PlayerDeck.OnHandChanged -= HandleHandChanged;
        }

        private void HandleScreenStateChanged(GameScreenState state)
        {
            if (splashScreen != null) splashScreen.gameObject.SetActive(state == GameScreenState.Splash);
            if (mainMenuPanel != null) mainMenuPanel.SetActive(state == GameScreenState.MainMenu);
            if (battleHudPanel != null) battleHudPanel.SetActive(state == GameScreenState.Battle || state == GameScreenState.Paused);
            if (pausePanel != null) pausePanel.SetActive(state == GameScreenState.Paused);
            if (gameOverPanel != null) gameOverPanel.SetActive(state == GameScreenState.GameOver);

            if (state != GameScreenState.MainMenu && deckEncyclopedia != null)
                deckEncyclopedia.Hide();

            if (state != GameScreenState.Battle)
            {
                ClearSelection();
                if (_bannerRoutine != null)
                {
                    StopCoroutine(_bannerRoutine);
                    _bannerRoutine = null;
                }
                if (bannerContainer != null)
                    bannerContainer.SetActive(false);
            }

            if (state == GameScreenState.Battle)
            {
                _lastWholeElixir = 5;
                if (doubleElixirBadge != null && GameManager.Instance != null)
                    doubleElixirBadge.SetActive(GameManager.Instance.IsDoubleElixir);
                HandleHandChanged();
                if (GameManager.Instance != null && GameManager.Instance.PlayerMana != null)
                    HandleManaChanged(GameManager.Instance.PlayerMana.CurrentMana, GameManager.Instance.PlayerMana.MaxMana);
            }

            RefreshSettingsLabels();
        }

        private void HandleSplashContinue()
        {
            AudioManager.Instance?.PlaySfx(SfxType.UiClick, 0.7f);
            GameManager.Instance?.GoToMainMenu();
        }

        private void HandlePlayClicked()
        {
            AudioManager.Instance?.PlaySfx(SfxType.UiClick, 0.8f);
            GameManager.Instance?.StartNewBattle();
        }

        private void HandleDeckClicked()
        {
            AudioManager.Instance?.PlaySfx(SfxType.UiClick, 0.7f);
            if (deckEncyclopedia != null && GameManager.Instance != null && GameManager.Instance.Config != null)
                deckEncyclopedia.Show(GameManager.Instance.Config.DeckCards, _uiFont);
        }

        private void HandleSelectNormal() => SetDifficulty(AIDifficulty.Normal);
        private void HandleSelectTactical() => SetDifficulty(AIDifficulty.Tactical);
        private void HandleSelectMaster() => SetDifficulty(AIDifficulty.Master);

        private void SetDifficulty(AIDifficulty diff)
        {
            AudioManager.Instance?.PlaySfx(SfxType.UiClick, 0.65f);
            GameManager.Instance?.SetDifficulty(diff);
            UpdateDifficultyVisuals(diff);
        }

        private void UpdateDifficultyVisuals(AIDifficulty diff)
        {
            SetButtonState(diffNormalBtn, diff == AIDifficulty.Normal);
            SetButtonState(diffTacticalBtn, diff == AIDifficulty.Tactical);
            SetButtonState(diffMasterBtn, diff == AIDifficulty.Master);

            if (diffDescriptionText != null)
            {
                diffDescriptionText.text = diff switch
                {
                    AIDifficulty.Normal => "Рекрут: спокійний темп гри та базові атаки по лініях",
                    AIDifficulty.Tactical => "Тактик: розумний захист веж і комбінації військ із заклинаннями",
                    _ => "Майстер: швидка реакція, пресинг слабшої вежі та збереження еліксиру"
                };
            }
        }

        private void SetButtonState(Button btn, bool active)
        {
            if (btn == null) return;
            Image img = btn.GetComponent<Image>();
            if (img != null)
            {
                if (active && activeDiffSprite != null) img.sprite = activeDiffSprite;
                else if (!active && inactiveDiffSprite != null) img.sprite = inactiveDiffSprite;
                img.color = Color.white;
            }
            btn.transform.localScale = active ? Vector3.one * 1.05f : Vector3.one;
        }

        private void HandleToggleMusic()
        {
            AudioManager.Instance?.PlaySfx(SfxType.UiClick, 0.7f);
            AudioManager.Instance?.ToggleMusic();
            RefreshSettingsLabels();
        }

        private void HandleToggleSfx()
        {
            AudioManager.Instance?.ToggleSfx();
            AudioManager.Instance?.PlaySfx(SfxType.UiClick, 0.7f);
            RefreshSettingsLabels();
        }

        private void RefreshSettingsLabels()
        {
            bool musOn = AudioManager.Instance == null || AudioManager.Instance.IsMusicEnabled;
            string musTxt = musOn ? "МУЗИКА: ВКЛ" : "МУЗИКА: ВИКЛ";
            if (menuMusicLabel != null) menuMusicLabel.text = musTxt;
            if (pauseMusicLabel != null) pauseMusicLabel.text = musTxt;

            bool sfxOn = AudioManager.Instance == null || AudioManager.Instance.IsSfxEnabled;
            string sfxTxt = sfxOn ? "ЗВУКИ: ВКЛ" : "ЗВУКИ: ВИКЛ";
            if (menuSfxLabel != null) menuSfxLabel.text = sfxTxt;
            if (pauseSfxLabel != null) pauseSfxLabel.text = sfxTxt;
        }

        private void HandlePauseClicked()
        {
            AudioManager.Instance?.PlaySfx(SfxType.UiClick, 0.7f);
            GameManager.Instance?.PauseBattle();
        }

        private void HandleResumeClicked()
        {
            AudioManager.Instance?.PlaySfx(SfxType.UiClick, 0.7f);
            GameManager.Instance?.ResumeBattle();
        }

        private void HandleRestartClicked()
        {
            AudioManager.Instance?.PlaySfx(SfxType.UiClick, 0.8f);
            GameManager.Instance?.StartNewBattle();
        }

        private void HandleMenuClicked()
        {
            AudioManager.Instance?.PlaySfx(SfxType.UiClick, 0.7f);
            GameManager.Instance?.GoToMainMenu();
        }

        private void HandleTimerUpdated(float remaining)
        {
            if (timerText == null) return;
            int totalSec = Mathf.CeilToInt(Mathf.Max(0f, remaining));
            int mins = totalSec / 60;
            int secs = totalSec % 60;
            timerText.text = $"{mins}:{secs:00}";
            timerText.color = remaining <= 60f ? new Color(1f, 0.80f, 0.26f) : Color.white;
        }

        private void HandleCrownsChanged(int playerCrowns, int aiCrowns)
        {
            if (crownsText != null)
                crownsText.text = $"{playerCrowns}  :  {aiCrowns}";
        }

        private void HandleDoubleElixirStarted()
        {
            if (doubleElixirBadge != null)
                doubleElixirBadge.SetActive(true);
        }

        private void HandleManaChanged(float current, float max)
        {
            int whole = Mathf.FloorToInt(current);
            if (whole > _lastWholeElixir)
                _elixirPulseTimer = 0.22f;
            _lastWholeElixir = whole;

            if (elixirValueText != null)
                elixirValueText.text = whole.ToString();

            if (elixirContinuousFill != null)
                elixirContinuousFill.fillAmount = max > 0f ? Mathf.Clamp01(current / max) : 0f;

            if (elixirSegments != null)
            {
                for (int i = 0; i < elixirSegments.Length; i++)
                {
                    if (elixirSegments[i] == null) continue;
                    float segFill = Mathf.Clamp01(current - i);
                    elixirSegments[i].fillAmount = segFill;
                    elixirSegments[i].color = segFill >= 0.99f
                        ? Color.white
                        : new Color(0.85f, 0.72f, 1f, 0.88f);
                }
            }

            if (cardSlots != null)
            {
                for (int i = 0; i < cardSlots.Length; i++)
                {
                    if (cardSlots[i] != null)
                        cardSlots[i].UpdateAffordability(current);
                }
            }
        }

        private void HandleHandChanged()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.PlayerDeck == null) return;

            if (cardSlots != null)
            {
                for (int i = 0; i < cardSlots.Length; i++)
                {
                    if (cardSlots[i] == null) continue;
                    CardData card = gm.PlayerDeck.GetCardInSlot(i);
                    cardSlots[i].BindCard(card);
                    if (gm.PlayerMana != null)
                        cardSlots[i].UpdateAffordability(gm.PlayerMana.CurrentMana);
                }
            }

            CardData next = gm.PlayerDeck.NextCard;
            if (nextCardIcon != null)
            {
                nextCardIcon.enabled = next != null;
                if (next != null) nextCardIcon.sprite = next.Icon;
            }
            if (nextCardCostText != null)
                nextCardCostText.text = next != null ? next.ManaCost.ToString() : "-";
        }

        private void HandleSlotSelected(int slotIndex)
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || !gm.IsBattleActive) return;

            if (_selectedSlot == slotIndex)
            {
                ClearSelection();
                return;
            }

            CardData card = gm.PlayerDeck.GetCardInSlot(slotIndex);
            if (card == null) return;

            _selectedSlot = slotIndex;
            RefreshSlotSelectionVisuals();
            deploymentOverlay?.ShowForCard(card);
            AudioManager.Instance?.PlaySfx(SfxType.UiClick, 0.5f);
        }

        private void HandleSlotDragStarted(int slotIndex, Vector2 screenPos)
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || !gm.IsBattleActive) return;

            CardData card = gm.PlayerDeck.GetCardInSlot(slotIndex);
            if (card == null) return;

            _draggingSlot = slotIndex;
            _dragStartScreenPos = screenPos;
            _selectedSlot = slotIndex;
            RefreshSlotSelectionVisuals();
            deploymentOverlay?.ShowForCard(card);
            UpdatePreviewAtScreenPos(card, screenPos);
        }

        private void HandleSlotDragging(int slotIndex, Vector2 screenPos)
        {
            if (_draggingSlot != slotIndex) return;
            GameManager gm = GameManager.Instance;
            if (gm == null || !gm.IsBattleActive) return;

            CardData card = gm.PlayerDeck.GetCardInSlot(slotIndex);
            UpdatePreviewAtScreenPos(card, screenPos);
        }

        private void HandleSlotDragEnded(int slotIndex, Vector2 screenPos)
        {
            if (_draggingSlot != slotIndex) return;
            _draggingSlot = -1;

            // Захист від мікро-зсуву пальця/тачпада під час кліку на карту:
            // якщо зсув < 55px, трактуємо це як вибір карти для подальшого кліку на арені!
            if (Vector2.Distance(_dragStartScreenPos, screenPos) < 55f)
            {
                _selectedSlot = slotIndex;
                RefreshSlotSelectionVisuals();
                return;
            }

            TryDeploySlotAtScreenPos(slotIndex, screenPos);
            ClearSelection();
        }

        private void HandleArenaPointerMove(Vector2 screenPos)
        {
            if (_selectedSlot < 0 || _draggingSlot >= 0) return;
            GameManager gm = GameManager.Instance;
            if (gm == null || !gm.IsBattleActive) return;

            CardData card = gm.PlayerDeck.GetCardInSlot(_selectedSlot);
            UpdatePreviewAtScreenPos(card, screenPos);
        }

        private void HandleArenaPointerDown(Vector2 screenPos)
        {
            if (_selectedSlot < 0 || _draggingSlot >= 0) return;
            if (TryDeploySlotAtScreenPos(_selectedSlot, screenPos))
            {
                ClearSelection();
            }
        }

        private void UpdatePreviewAtScreenPos(CardData card, Vector2 screenPos)
        {
            if (card == null || deploymentOverlay == null) return;
            Vector2 worldPos = ScreenToWorld2D(screenPos);
            bool valid = DeploymentValidator.CanDeploy(Team.Blue, card, worldPos, BattleRegistry.Instance);
            deploymentOverlay.UpdateCursorPreview(card, worldPos, valid);
        }

        private bool TryDeploySlotAtScreenPos(int slotIndex, Vector2 screenPos)
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || !gm.IsBattleActive) return false;

            Vector2 worldPos = ScreenToWorld2D(screenPos);
            CardData card = gm.PlayerDeck.GetCardInSlot(slotIndex);
            if (card == null) return false;

            if (!gm.PlayerMana.HasEnoughMana(card.ManaCost))
            {
                if (ArenaLayout.IsInsideArena(worldPos))
                    ArcaneTowers.VFX.VFXManager.Instance?.SpawnFloatingNumber(worldPos, "МАЛО ЕЛІКСИРУ!", new Color(0.96f, 0.44f, 1f), 0.92f);
                return false;
            }

            if (!DeploymentValidator.CanDeploy(Team.Blue, card, worldPos, BattleRegistry.Instance))
            {
                if (ArenaLayout.IsInsideArena(worldPos))
                    ArcaneTowers.VFX.VFXManager.Instance?.SpawnFloatingNumber(worldPos, "СЮДИ НЕ МОЖНА!", new Color(1f, 0.36f, 0.36f), 0.92f);
                return false;
            }

            return gm.TryPlayPlayerCard(slotIndex, worldPos);
        }

        private Vector2 ScreenToWorld2D(Vector2 screenPos)
        {
            if (_mainCam == null) _mainCam = Camera.main;
            if (_mainCam == null) return Vector2.zero;

            Vector3 wp = _mainCam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -_mainCam.transform.position.z));
            return new Vector2(wp.x, wp.y);
        }

        private void ClearSelection()
        {
            _selectedSlot = -1;
            _draggingSlot = -1;
            RefreshSlotSelectionVisuals();
            deploymentOverlay?.HideAll();
        }

        private void RefreshSlotSelectionVisuals()
        {
            if (cardSlots == null) return;
            for (int i = 0; i < cardSlots.Length; i++)
            {
                if (cardSlots[i] != null)
                    cardSlots[i].SetSelected(i == _selectedSlot);
            }
        }

        private void HandleBannerRequested(string message, Color color)
        {
            if (bannerContainer == null || bannerText == null) return;

            if (_bannerRoutine != null)
                StopCoroutine(_bannerRoutine);

            _bannerRoutine = StartCoroutine(ShowBannerRoutine(message, color));
        }

        private IEnumerator ShowBannerRoutine(string message, Color color)
        {
            bannerContainer.SetActive(true);
            bannerText.text = message;
            bannerText.color = color;

            // Пружна overshoot-анімація появи банера
            float popTime = 0.22f;
            float t = 0f;
            while (t < popTime)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / popTime);
                float scale = k < 0.65f
                    ? Mathf.Lerp(0.35f, 1.15f, k / 0.65f)
                    : Mathf.Lerp(1.15f, 1.0f, (k - 0.65f) / 0.35f);
                bannerContainer.transform.localScale = Vector3.one * scale;
                yield return null;
            }
            bannerContainer.transform.localScale = Vector3.one;

            float holdDuration = message.Length <= 2 ? 0.55f : 1.35f;
            yield return new WaitForSecondsRealtime(holdDuration);

            bannerContainer.SetActive(false);
            _bannerRoutine = null;
        }

        private void HandleMatchEnded(MatchResult result, int playerCrowns, int aiCrowns)
        {
            ClearSelection();

            if (resultTitleText != null)
            {
                resultTitleText.text = result switch
                {
                    MatchResult.Victory => "ПЕРЕМОГА!",
                    MatchResult.Defeat => "ПОРАЗКА",
                    _ => "НІЧИЯ"
                };
                resultTitleText.color = result switch
                {
                    MatchResult.Victory => new Color(1f, 0.84f, 0.25f),
                    MatchResult.Defeat => new Color(1f, 0.36f, 0.36f),
                    _ => new Color(0.8f, 0.88f, 1f)
                };
            }

            if (resultSubtitleText != null)
            {
                resultSubtitleText.text = result switch
                {
                    MatchResult.Victory => "Ворожа оборона зламана!",
                    MatchResult.Defeat => "Ваша фортеця не витримала натиску",
                    _ => "Рівна битва до останньої секунди"
                };
            }

            if (resultCrownsText != null)
                resultCrownsText.text = $"Корони:   {playerCrowns}  :  {aiCrowns}";
        }
    }
}
