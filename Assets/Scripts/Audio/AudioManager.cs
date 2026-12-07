using UnityEngine;

namespace ArcaneTowers.Audio
{
    public enum SfxType
    {
        UiClick,
        CardDeploy,
        SwordHit,
        BowShot,
        CannonShot,
        ArcaneShot,
        FireballBoom,
        HealChime,
        FreezeBlast,
        ChargeRush,
        IntroClash,
        KingWake,
        TowerDestroy,
        CrownFanfare,
        DoubleElixir,
        Victory,
        Defeat
    }

    public enum MusicTrack
    {
        None,
        Menu,
        Battle1x,
        Battle2x
    }

    /// <summary>
    /// Менеджер музики та звукових ефектів із підтримкою перемикачів Музика / Звуки.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Джерела звуку")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;

        [Header("Музичні теми")]
        [SerializeField] private AudioClip musicMenu;
        [SerializeField] private AudioClip musicBattle1x;
        [SerializeField] private AudioClip musicBattle2x;

        [Header("Звукові ефекти")]
        [SerializeField] private AudioClip sfxUiClick;
        [SerializeField] private AudioClip sfxCardDeploy;
        [SerializeField] private AudioClip sfxSwordHit;
        [SerializeField] private AudioClip sfxBowShot;
        [SerializeField] private AudioClip sfxCannonShot;
        [SerializeField] private AudioClip sfxArcaneShot;
        [SerializeField] private AudioClip sfxFireballBoom;
        [SerializeField] private AudioClip sfxHealChime;
        [SerializeField] private AudioClip sfxFreezeBlast;
        [SerializeField] private AudioClip sfxChargeRush;
        [SerializeField] private AudioClip sfxIntroClash;
        [SerializeField] private AudioClip sfxKingWake;
        [SerializeField] private AudioClip sfxTowerDestroy;
        [SerializeField] private AudioClip sfxCrownFanfare;
        [SerializeField] private AudioClip sfxDoubleElixir;
        [SerializeField] private AudioClip sfxVictory;
        [SerializeField] private AudioClip sfxDefeat;

        private const string PrefMusic = "AT_MusicEnabled";
        private const string PrefSfx = "AT_SfxEnabled";

        public bool IsMusicEnabled { get; private set; } = true;
        public bool IsSfxEnabled { get; private set; } = true;
        private MusicTrack _currentTrack = MusicTrack.None;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (musicSource == null)
            {
                musicSource = gameObject.AddComponent<AudioSource>();
                musicSource.loop = true;
                musicSource.playOnAwake = false;
                musicSource.volume = 0.42f;
            }

            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.loop = false;
                sfxSource.playOnAwake = false;
                sfxSource.volume = 0.68f;
            }

            IsMusicEnabled = PlayerPrefs.GetInt(PrefMusic, 1) == 1;
            IsSfxEnabled = PlayerPrefs.GetInt(PrefSfx, 1) == 1;
            musicSource.mute = !IsMusicEnabled;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void SetClips(
            AudioClip mMenu, AudioClip m1x, AudioClip m2x,
            AudioClip uiClick, AudioClip deploy, AudioClip sword, AudioClip bow,
            AudioClip cannon, AudioClip arcane, AudioClip fireball, AudioClip heal,
            AudioClip freeze, AudioClip charge, AudioClip introClash,
            AudioClip kingWake, AudioClip towerDest, AudioClip crown, AudioClip doubleElix,
            AudioClip victory, AudioClip defeat)
        {
            musicMenu = mMenu;
            musicBattle1x = m1x;
            musicBattle2x = m2x;
            sfxUiClick = uiClick;
            sfxCardDeploy = deploy;
            sfxSwordHit = sword;
            sfxBowShot = bow;
            sfxCannonShot = cannon;
            sfxArcaneShot = arcane;
            sfxFireballBoom = fireball;
            sfxHealChime = heal;
            sfxFreezeBlast = freeze;
            sfxChargeRush = charge;
            sfxIntroClash = introClash;
            sfxKingWake = kingWake;
            sfxTowerDestroy = towerDest;
            sfxCrownFanfare = crown;
            sfxDoubleElixir = doubleElix;
            sfxVictory = victory;
            sfxDefeat = defeat;
        }

        public void PlayMusic(MusicTrack track)
        {
            if (_currentTrack == track && musicSource != null && musicSource.isPlaying)
                return;

            _currentTrack = track;
            if (musicSource == null) return;

            AudioClip clip = track switch
            {
                MusicTrack.Menu => musicMenu,
                MusicTrack.Battle1x => musicBattle1x,
                MusicTrack.Battle2x => musicBattle2x,
                _ => null
            };

            if (clip == null)
            {
                musicSource.Stop();
                return;
            }

            musicSource.clip = clip;
            musicSource.mute = !IsMusicEnabled;
            musicSource.Play();
        }

        public void PlaySfx(SfxType type, float volumeScale = 1f)
        {
            if (!IsSfxEnabled || sfxSource == null) return;

            AudioClip clip = type switch
            {
                SfxType.UiClick => sfxUiClick,
                SfxType.CardDeploy => sfxCardDeploy,
                SfxType.SwordHit => sfxSwordHit,
                SfxType.BowShot => sfxBowShot,
                SfxType.CannonShot => sfxCannonShot,
                SfxType.ArcaneShot => sfxArcaneShot,
                SfxType.FireballBoom => sfxFireballBoom,
                SfxType.HealChime => sfxHealChime,
                SfxType.FreezeBlast => sfxFreezeBlast,
                SfxType.ChargeRush => sfxChargeRush,
                SfxType.IntroClash => sfxIntroClash,
                SfxType.KingWake => sfxKingWake,
                SfxType.TowerDestroy => sfxTowerDestroy,
                SfxType.CrownFanfare => sfxCrownFanfare,
                SfxType.DoubleElixir => sfxDoubleElixir,
                SfxType.Victory => sfxVictory,
                SfxType.Defeat => sfxDefeat,
                _ => null
            };

            if (clip != null)
            {
                sfxSource.pitch = Random.Range(0.95f, 1.05f);
                sfxSource.PlayOneShot(clip, volumeScale);
            }
        }

        public void ToggleMusic()
        {
            IsMusicEnabled = !IsMusicEnabled;
            PlayerPrefs.SetInt(PrefMusic, IsMusicEnabled ? 1 : 0);
            if (musicSource != null)
                musicSource.mute = !IsMusicEnabled;
        }

        public void ToggleSfx()
        {
            IsSfxEnabled = !IsSfxEnabled;
            PlayerPrefs.SetInt(PrefSfx, IsSfxEnabled ? 1 : 0);
        }
    }
}
