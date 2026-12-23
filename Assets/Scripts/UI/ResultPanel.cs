using ArcaneTowers.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers.UI
{
    public class ResultPanel : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private MatchManager matchManager;
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Text titleText;
        [SerializeField] private Text reasonText;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button mainMenuButton;

        [Header("Theme Colors")]
        [SerializeField] private Color victoryColor = new Color(0.56f, 0.88f, 0.94f, 1f);
        [SerializeField] private Color defeatColor = new Color(0.95f, 0.35f, 0.38f, 1f);
        [SerializeField] private Color drawColor = new Color(0.88f, 0.69f, 0.36f, 1f);

        private void Awake()
        {
            if (restartButton != null)
            {
                restartButton.onClick.AddListener(HandleRestart);
            }

            if (mainMenuButton != null)
            {
                mainMenuButton.onClick.AddListener(HandleMainMenu);
            }
        }

        private void OnDestroy()
        {
            if (restartButton != null)
            {
                restartButton.onClick.RemoveListener(HandleRestart);
            }

            if (mainMenuButton != null)
            {
                mainMenuButton.onClick.RemoveListener(HandleMainMenu);
            }
        }

        public void Show(MatchResult result, string reason)
        {
            if (panelRoot != null)
            {
                panelRoot.SetActive(true);
            }

            if (titleText != null)
            {
                switch (result)
                {
                    case MatchResult.Victory:
                        titleText.text = "VICTORY";
                        titleText.color = victoryColor;
                        break;
                    case MatchResult.Defeat:
                        titleText.text = "DEFEAT";
                        titleText.color = defeatColor;
                        break;
                    default:
                        titleText.text = "DRAW";
                        titleText.color = drawColor;
                        break;
                }
            }

            if (reasonText != null)
            {
                reasonText.text = reason;
            }
        }

        public void Hide()
        {
            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }
        }

        private void HandleRestart()
        {
            if (matchManager != null)
            {
                matchManager.RestartMatch();
            }
        }

        private void HandleMainMenu()
        {
            if (matchManager != null)
            {
                matchManager.ReturnToMainMenu();
            }
        }
    }
}
