using ArcaneTowers.Audio;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ArcaneTowers.UI
{
    public class MainMenuUI : MonoBehaviour
    {
        [SerializeField] private string battleSceneName = "BattleArena";
        [SerializeField] private Button startBattleButton;
        [SerializeField] private Button howToPlayButton;
        [SerializeField] private Button quitButton;

        [Header("How To Play Modal")]
        [SerializeField] private GameObject howToPlayPanel;
        [SerializeField] private Button closeHowToPlayButton;

        [Header("Audio Toggles")]
        [SerializeField] private Button musicToggleButton;
        [SerializeField] private Text musicToggleText;
        [SerializeField] private Button sfxToggleButton;
        [SerializeField] private Text sfxToggleText;

        private void Awake()
        {
            if (startBattleButton != null) startBattleButton.onClick.AddListener(StartBattle);
            if (howToPlayButton != null) howToPlayButton.onClick.AddListener(OpenHowToPlay);
            if (closeHowToPlayButton != null) closeHowToPlayButton.onClick.AddListener(CloseHowToPlay);
            if (quitButton != null) quitButton.onClick.AddListener(QuitGame);
            if (musicToggleButton != null) musicToggleButton.onClick.AddListener(ToggleMusic);
            if (sfxToggleButton != null) sfxToggleButton.onClick.AddListener(ToggleSfx);

            if (howToPlayPanel != null) howToPlayPanel.SetActive(false);
        }

        private void Start()
        {
            RefreshAudioLabels();
        }

        private void OnDestroy()
        {
            if (startBattleButton != null) startBattleButton.onClick.RemoveListener(StartBattle);
            if (howToPlayButton != null) howToPlayButton.onClick.RemoveListener(OpenHowToPlay);
            if (closeHowToPlayButton != null) closeHowToPlayButton.onClick.RemoveListener(CloseHowToPlay);
            if (quitButton != null) quitButton.onClick.RemoveListener(QuitGame);
            if (musicToggleButton != null) musicToggleButton.onClick.RemoveListener(ToggleMusic);
            if (sfxToggleButton != null) sfxToggleButton.onClick.RemoveListener(ToggleSfx);
        }

        public void StartBattle()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(battleSceneName);
        }

        public void OpenHowToPlay()
        {
            AudioManager.Instance?.PlaySfx(SfxType.CardSelect);
            if (howToPlayPanel != null) howToPlayPanel.SetActive(true);
        }

        public void CloseHowToPlay()
        {
            AudioManager.Instance?.PlaySfx(SfxType.CardSelect);
            if (howToPlayPanel != null) howToPlayPanel.SetActive(false);
        }

        public void ToggleMusic()
        {
            if (AudioManager.Instance == null) return;
            AudioManager.Instance.ToggleMusicMute();
            RefreshAudioLabels();
        }

        public void ToggleSfx()
        {
            if (AudioManager.Instance == null) return;
            AudioManager.Instance.ToggleSfxMute();
            AudioManager.Instance.PlaySfx(SfxType.CardSelect);
            RefreshAudioLabels();
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void RefreshAudioLabels()
        {
            AudioManager am = AudioManager.Instance;
            if (am == null) return;

            if (musicToggleText != null)
            {
                musicToggleText.text = am.IsMusicMuted ? "Музика: ВИМК" : "Музика: УВІМК";
            }

            if (sfxToggleText != null)
            {
                sfxToggleText.text = am.IsSfxMuted ? "Звуки: ВИМК" : "Звуки: УВІМК";
            }
        }
    }
}
