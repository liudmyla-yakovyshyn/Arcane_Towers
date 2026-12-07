using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using ArcaneTowers.AI;
using ArcaneTowers.Audio;
using ArcaneTowers.Data;
using ArcaneTowers.Towers;

namespace ArcaneTowers.Core
{
    /// <summary>
    /// Головний менеджер гри: керує станами екранів (Заставка, Меню, Бій, Пауза, Результат),
    /// таймером матчу, 2x еліксиром, коронами та заморозкою рахунку після GameOver.
    /// </summary>
    public class GameManager : MonoBehaviour, IBattleStateProvider
    {
        public static GameManager Instance { get; private set; }

        [Header("Конфігурація")]
        [SerializeField] private GameConfig config;
        [SerializeField] private AppEnvironmentMode environmentModeOverride = AppEnvironmentMode.Production;
        [SerializeField] private bool useEnvironmentOverride = false;

        [Header("Посилання на системи")]
        [SerializeField] private BattleSpawnService spawnService;
        [SerializeField] private AIController aiController;
        [SerializeField] private List<TowerController> sceneTowers = new List<TowerController>();

        public GameConfig Config => config;
        public BattleSpawnService SpawnService => spawnService;
        public ManaSystem PlayerMana { get; private set; }
        public ManaSystem AiMana { get; private set; }
        public CardDeckBuffer PlayerDeck { get; private set; }
        public CardDeckBuffer AiDeck { get; private set; }

        public GameScreenState ScreenState { get; private set; } = GameScreenState.Splash;
        public AIDifficulty SelectedDifficulty { get; private set; } = AIDifficulty.Tactical;
        public MatchResult LastMatchResult { get; private set; } = MatchResult.None;

        public bool IsBattleActive => ScreenState == GameScreenState.Battle;
        public bool IsPaused => ScreenState == GameScreenState.Paused;
        public bool IsDoubleElixir { get; private set; }
        public float RemainingTime { get; private set; }
        public int PlayerCrowns { get; private set; }
        public int AiCrowns { get; private set; }

        public AppEnvironmentMode EnvironmentMode =>
            useEnvironmentOverride
                ? environmentModeOverride
                : (config != null ? config.EnvironmentMode : AppEnvironmentMode.Production);

        public event Action<GameScreenState> OnScreenStateChanged;
        public event Action<float> OnTimerUpdated;
        public event Action<int, int> OnCrownsChanged;
        public event Action OnDoubleElixirStarted;
        public event Action<string, Color> OnBattleBannerRequested;
        public event Action<MatchResult, int, int> OnMatchEnded;

        private int _lastCountdownSecond = -1;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            PlayerDeck = new CardDeckBuffer();
            AiDeck = new CardDeckBuffer();

            float startMana = config != null ? config.StartingMana : 5f;
            float maxMana = config != null ? config.MaxMana : 10f;
            float normRegen = config != null ? config.NormalManaRegenPerSec : 0.5f;
            float dblRegen = config != null ? config.DoubleManaRegenPerSec : 1.0f;

            PlayerMana = new ManaSystem(startMana, maxMana, normRegen, dblRegen);
            AiMana = new ManaSystem(startMana, maxMana, normRegen, dblRegen);
        }

        private void Start()
        {
            SubscribeTowers();
            SetScreenState(GameScreenState.Splash);
            AudioManager.Instance?.PlayMusic(MusicTrack.Menu);
        }

        private void OnDestroy()
        {
            UnsubscribeTowers();
            if (Instance == this) Instance = null;
        }

        public void ConfigureReferences(GameConfig cfg, BattleSpawnService spawner, AIController ai, List<TowerController> towers)
        {
            config = cfg;
            spawnService = spawner;
            aiController = ai;
            sceneTowers = towers ?? new List<TowerController>();
        }

        private void Update()
        {
            // Обробка Esc для паузи через новий Input System
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (ScreenState == GameScreenState.Battle)
                    PauseBattle();
                else if (ScreenState == GameScreenState.Paused)
                    ResumeBattle();
            }

            if (!IsBattleActive)
                return;

            float dt = Time.deltaTime;
            RemainingTime = Mathf.Max(0f, RemainingTime - dt);
            OnTimerUpdated?.Invoke(RemainingTime);

            // Перевірка активації 2x Еліксиру за 60с до кінця
            float doubleThreshold = config != null ? config.DoubleElixirStartRemaining : 60f;
            if (!IsDoubleElixir && RemainingTime <= doubleThreshold)
            {
                ActivateDoubleElixir();
            }

            // Фінальний відлік 10..1
            if (RemainingTime <= 10.05f && RemainingTime > 0f)
            {
                int sec = Mathf.CeilToInt(RemainingTime);
                if (sec != _lastCountdownSecond && sec >= 1 && sec <= 10)
                {
                    _lastCountdownSecond = sec;
                    OnBattleBannerRequested?.Invoke(sec.ToString(), new Color(1f, 0.34f, 0.28f));
                }
            }

            PlayerMana.Tick(dt);
            AiMana.Tick(dt);

            if (RemainingTime <= 0f)
            {
                EvaluateTimeUpResult();
            }
        }

        public void GoToMainMenu()
        {
            Time.timeScale = 1f;
            ArcaneTowers.Spells.SpellExecutor.Instance?.CancelAllSpells();
            BattleRegistry.Instance?.ClearAllUnits();
            ResetAllTowersForPreview();
            SetScreenState(GameScreenState.MainMenu);
            AudioManager.Instance?.PlayMusic(MusicTrack.Menu);
        }

        public void SetDifficulty(AIDifficulty difficulty)
        {
            SelectedDifficulty = difficulty;
        }

        public void StartNewBattle()
        {
            Time.timeScale = 1f;
            ArcaneTowers.Spells.SpellExecutor.Instance?.CancelAllSpells();
            BattleRegistry.Instance?.ClearAllUnits();

            PlayerCrowns = 0;
            AiCrowns = 0;
            IsDoubleElixir = false;
            LastMatchResult = MatchResult.None;
            _lastCountdownSecond = -1;
            RemainingTime = config != null ? config.MatchDurationSeconds : 240f;

            PlayerMana.Reset();
            AiMana.Reset();

            if (config != null && config.DeckCards != null && config.DeckCards.Count > 0)
            {
                PlayerDeck.Initialize(config.DeckCards, true);
                AiDeck.Initialize(config.DeckCards, true);
            }

            for (int i = 0; i < sceneTowers.Count; i++)
            {
                if (sceneTowers[i] != null)
                    sceneTowers[i].InitializeForBattle(this);
            }

            aiController?.InitializeAI(SelectedDifficulty, AiDeck, AiMana, spawnService, this);

            SetScreenState(GameScreenState.Battle);
            OnCrownsChanged?.Invoke(PlayerCrowns, AiCrowns);
            OnTimerUpdated?.Invoke(RemainingTime);
            OnBattleBannerRequested?.Invoke("БІЙ ПОЧАВСЯ!", new Color(1f, 0.84f, 0.25f));
            AudioManager.Instance?.PlayMusic(MusicTrack.Battle1x);
        }

        public void PauseBattle()
        {
            if (ScreenState != GameScreenState.Battle) return;
            Time.timeScale = 0f;
            SetScreenState(GameScreenState.Paused);
        }

        public void ResumeBattle()
        {
            if (ScreenState != GameScreenState.Paused) return;
            Time.timeScale = 1f;
            SetScreenState(GameScreenState.Battle);
        }

        public void ActivateDoubleElixir()
        {
            if (IsDoubleElixir || !IsBattleActive) return;

            IsDoubleElixir = true;
            PlayerMana.SetDoubleElixir(true);
            AiMana.SetDoubleElixir(true);
            OnDoubleElixirStarted?.Invoke();
            OnBattleBannerRequested?.Invoke("2X ЕЛІКСИР!", new Color(0.86f, 0.36f, 1f));
            AudioManager.Instance?.PlaySfx(SfxType.DoubleElixir, 0.85f);
            AudioManager.Instance?.PlayMusic(MusicTrack.Battle2x);
        }

        public bool TryPlayPlayerCard(int slotIndex, Vector2 worldPos)
        {
            if (!IsBattleActive || spawnService == null)
                return false;

            return spawnService.TryPlayCard(Team.Blue, slotIndex, worldPos, PlayerDeck, PlayerMana, this);
        }

        private void SubscribeTowers()
        {
            for (int i = 0; i < sceneTowers.Count; i++)
            {
                if (sceneTowers[i] != null)
                    sceneTowers[i].OnTowerDestroyed += HandleTowerDestroyed;
            }
        }

        private void UnsubscribeTowers()
        {
            for (int i = 0; i < sceneTowers.Count; i++)
            {
                if (sceneTowers[i] != null)
                    sceneTowers[i].OnTowerDestroyed -= HandleTowerDestroyed;
            }
        }

        /// <summary>
        /// Іменований обробник події руйнування башти з жорсткою перевіркою IsBattleActive.
        /// Після GameOver рахунок корон більше ніколи не змінюється.
        /// </summary>
        private void HandleTowerDestroyed(TowerController destroyedTower)
        {
            if (!IsBattleActive || destroyedTower == null)
                return;

            bool enemyTowerDestroyed = destroyedTower.Team == Team.Red;

            if (destroyedTower.Kind == TowerKind.King)
            {
                if (enemyTowerDestroyed)
                {
                    PlayerCrowns = 3;
                    OnCrownsChanged?.Invoke(PlayerCrowns, AiCrowns);
                    FinishMatch(MatchResult.Victory);
                }
                else
                {
                    AiCrowns = 3;
                    OnCrownsChanged?.Invoke(PlayerCrowns, AiCrowns);
                    FinishMatch(MatchResult.Defeat);
                }
                return;
            }

            // Знищена Вежа Принцеси -> +1 корона та пробудження союзного Короля цієї сторони
            if (enemyTowerDestroyed)
            {
                PlayerCrowns = Mathf.Min(3, PlayerCrowns + 1);
                OnBattleBannerRequested?.Invoke("+1 КОРОНА!", new Color(0.28f, 0.78f, 1f));
            }
            else
            {
                AiCrowns = Mathf.Min(3, AiCrowns + 1);
                OnBattleBannerRequested?.Invoke("ВЕЖУ ВТРАЧЕНО!", new Color(1f, 0.35f, 0.35f));
            }

            OnCrownsChanged?.Invoke(PlayerCrowns, AiCrowns);
            AudioManager.Instance?.PlaySfx(SfxType.CrownFanfare, 0.75f);

            TowerController teamKing = BattleRegistry.Instance?.GetTower(destroyedTower.Team, TowerKind.King);
            teamKing?.WakeUpKing();
        }

        private void EvaluateTimeUpResult()
        {
            if (!IsBattleActive) return;

            if (PlayerCrowns > AiCrowns)
            {
                FinishMatch(MatchResult.Victory);
                return;
            }
            if (AiCrowns > PlayerCrowns)
            {
                FinishMatch(MatchResult.Defeat);
                return;
            }

            float blueHp = BattleRegistry.Instance != null ? BattleRegistry.Instance.GetTotalTowerHealth(Team.Blue) : 0f;
            float redHp = BattleRegistry.Instance != null ? BattleRegistry.Instance.GetTotalTowerHealth(Team.Red) : 0f;

            if (Mathf.Abs(blueHp - redHp) < 0.5f)
                FinishMatch(MatchResult.Draw);
            else if (blueHp > redHp)
                FinishMatch(MatchResult.Victory);
            else
                FinishMatch(MatchResult.Defeat);
        }

        private void FinishMatch(MatchResult result)
        {
            if (!IsBattleActive) return;

            LastMatchResult = result;
            SetScreenState(GameScreenState.GameOver);

            // Миттєво зупиняємо всі активні заклинання та снаряди, щоб бій на 100% заморозився
            ArcaneTowers.Spells.SpellExecutor.Instance?.CancelAllSpells();
            BattleRegistry.Instance?.ClearAllProjectiles();

            AudioManager.Instance?.PlayMusic(MusicTrack.Menu);
            if (result == MatchResult.Victory)
                AudioManager.Instance?.PlaySfx(SfxType.Victory, 0.9f);
            else if (result == MatchResult.Defeat)
                AudioManager.Instance?.PlaySfx(SfxType.Defeat, 0.9f);

            OnMatchEnded?.Invoke(result, PlayerCrowns, AiCrowns);
        }

        private void ResetAllTowersForPreview()
        {
            for (int i = 0; i < sceneTowers.Count; i++)
            {
                if (sceneTowers[i] != null)
                    sceneTowers[i].InitializeForBattle(this);
            }
        }

        private void SetScreenState(GameScreenState next)
        {
            ScreenState = next;
            OnScreenStateChanged?.Invoke(next);
        }
    }
}
