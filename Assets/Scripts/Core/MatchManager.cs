using System;
using ArcaneTowers.Audio;
using ArcaneTowers.Gameplay;
using ArcaneTowers.Systems;
using ArcaneTowers.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArcaneTowers.Core
{
    public enum MatchState
    {
        Playing = 0,
        Ended = 1
    }

    public enum MatchResult
    {
        None = 0,
        Victory = 1,
        Defeat = 2,
        Draw = 3
    }

    /// <summary>
    /// Controls the 4-minute match lifecycle, double-energy last minute,
    /// fortress destruction immediate victory/defeat, timeout tiebreakers, and clean Restart.
    /// </summary>
    public class MatchManager : MonoBehaviour
    {
        [Header("Match Rules")]
        [SerializeField] private float matchDurationSeconds = 240f;
        [SerializeField] private float doubleEnergyThresholdSeconds = 60f;
        [SerializeField] private string battleSceneName = "BattleArena";
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        [Header("Buildings")]
        [SerializeField] private Building playerMainFortress;
        [SerializeField] private Building playerLeftTower;
        [SerializeField] private Building playerRightTower;
        [SerializeField] private Building aiMainFortress;
        [SerializeField] private Building aiLeftTower;
        [SerializeField] private Building aiRightTower;

        [Header("Systems & UI")]
        [SerializeField] private EnergySystem playerEnergy;
        [SerializeField] private EnergySystem aiEnergy;
        [SerializeField] private AIController aiController;
        [SerializeField] private BattleHUDController hudController;
        [SerializeField] private ResultPanel resultPanel;

        private float remainingTime;
        private MatchState state = MatchState.Playing;
        private MatchResult result = MatchResult.None;
        private bool doubleEnergyTriggered;

        public MatchState State => state;
        public MatchResult Result => result;
        public bool IsMatchPlaying => state == MatchState.Playing;
        public float RemainingTime => remainingTime;

        public event Action<MatchResult, string> OnMatchEnded;

        private void Awake()
        {
            Time.timeScale = 1f;
            remainingTime = matchDurationSeconds;
            state = MatchState.Playing;
            result = MatchResult.None;
            doubleEnergyTriggered = false;
        }

        private void OnEnable()
        {
            if (playerMainFortress != null)
            {
                playerMainFortress.OnDestroyed += HandlePlayerFortressDestroyed;
            }

            if (aiMainFortress != null)
            {
                aiMainFortress.OnDestroyed += HandleAiFortressDestroyed;
            }

            if (resultPanel != null)
            {
                resultPanel.Hide();
            }

            if (hudController != null)
            {
                hudController.SetTimerDisplay(remainingTime);
            }
        }

        private void OnDisable()
        {
            if (playerMainFortress != null)
            {
                playerMainFortress.OnDestroyed -= HandlePlayerFortressDestroyed;
            }

            if (aiMainFortress != null)
            {
                aiMainFortress.OnDestroyed -= HandleAiFortressDestroyed;
            }
        }

        private void Update()
        {
            if (state != MatchState.Playing)
            {
                return;
            }

            TickTimer(Time.deltaTime);
        }

        public void TickTimer(float deltaTime)
        {
            if (state != MatchState.Playing || deltaTime <= 0f)
            {
                return;
            }

            remainingTime = Mathf.Max(0f, remainingTime - deltaTime);

            if (hudController != null)
            {
                hudController.SetTimerDisplay(remainingTime);
            }

            if (!doubleEnergyTriggered && remainingTime <= doubleEnergyThresholdSeconds)
            {
                doubleEnergyTriggered = true;
                if (playerEnergy != null) playerEnergy.SetDoubleRegen(true);
                if (aiEnergy != null) aiEnergy.SetDoubleRegen(true);
                AudioManager.Instance?.SetDoubleTimeMusic(true);
            }

            if (remainingTime <= 0f)
            {
                EvaluateTimeoutResult();
            }
        }

        public void EvaluateTimeoutResult()
        {
            if (state != MatchState.Playing)
            {
                return;
            }

            // 1. Compare destroyed enemy defense towers
            int playerDestroyedAiTowers = CountDestroyedDefenseTowers(aiLeftTower, aiRightTower);
            int aiDestroyedPlayerTowers = CountDestroyedDefenseTowers(playerLeftTower, playerRightTower);

            if (playerDestroyedAiTowers > aiDestroyedPlayerTowers)
            {
                EndMatch(MatchResult.Victory, $"Час вийшов • Знищено башт: {playerDestroyedAiTowers} проти {aiDestroyedPlayerTowers}");
                return;
            }

            if (aiDestroyedPlayerTowers > playerDestroyedAiTowers)
            {
                EndMatch(MatchResult.Defeat, $"Час вийшов • Знищено башт: {playerDestroyedAiTowers} проти {aiDestroyedPlayerTowers}");
                return;
            }

            // 2. Tie-breaker: total remaining HP of all 3 buildings per side
            float playerTotalHp = SumBuildingHp(playerMainFortress, playerLeftTower, playerRightTower);
            float aiTotalHp = SumBuildingHp(aiMainFortress, aiLeftTower, aiRightTower);

            if (Mathf.Abs(playerTotalHp - aiTotalHp) > 0.01f)
            {
                if (playerTotalHp > aiTotalHp)
                {
                    EndMatch(MatchResult.Victory, $"Більше сумарного HP: {Mathf.CeilToInt(playerTotalHp)} проти {Mathf.CeilToInt(aiTotalHp)}");
                }
                else
                {
                    EndMatch(MatchResult.Defeat, $"Менше сумарного HP: {Mathf.CeilToInt(playerTotalHp)} проти {Mathf.CeilToInt(aiTotalHp)}");
                }
                return;
            }

            // 3. Complete tie -> Draw
            EndMatch(MatchResult.Draw, $"Рівність башт і HP ({Mathf.CeilToInt(playerTotalHp)})");
        }

        public void RestartMatch()
        {
            Time.timeScale = 1f;
            TargetingUtility.Clear();
            AudioManager.Instance?.SetDoubleTimeMusic(false);
            SceneManager.LoadScene(battleSceneName);
        }

        public void ReturnToMainMenu()
        {
            Time.timeScale = 1f;
            TargetingUtility.Clear();
            AudioManager.Instance?.SetDoubleTimeMusic(false);
            SceneManager.LoadScene(mainMenuSceneName);
        }

        private void HandleAiFortressDestroyed(Building _)
        {
            EndMatch(MatchResult.Victory, "Ворожу Реакторну Фортецю знищено!");
        }

        private void HandlePlayerFortressDestroyed(Building _)
        {
            EndMatch(MatchResult.Defeat, "Вашу Реакторну Фортецю знищено.");
        }

        private void EndMatch(MatchResult matchResult, string reason)
        {
            if (state == MatchState.Ended)
            {
                return;
            }

            state = MatchState.Ended;
            result = matchResult;

            if (playerEnergy != null) playerEnergy.SetRegenerating(false);
            if (aiEnergy != null) aiEnergy.SetRegenerating(false);
            if (aiController != null) aiController.SetActive(false);
            if (hudController != null) hudController.ClearSelection();

            Time.timeScale = 0f;

            AudioManager.Instance?.SetDoubleTimeMusic(false);
            AudioManager.Instance?.StopBackgroundMusic();
            if (matchResult == MatchResult.Victory) AudioManager.Instance?.PlaySfx(SfxType.Victory);
            else if (matchResult == MatchResult.Defeat) AudioManager.Instance?.PlaySfx(SfxType.Defeat);
            else AudioManager.Instance?.PlaySfx(SfxType.Draw);

            if (resultPanel != null)
            {
                resultPanel.Show(matchResult, reason);
            }

            OnMatchEnded?.Invoke(matchResult, reason);
        }

        private static int CountDestroyedDefenseTowers(Building leftTower, Building rightTower)
        {
            int destroyed = 0;
            if (leftTower != null && !leftTower.IsAlive) destroyed++;
            if (rightTower != null && !rightTower.IsAlive) destroyed++;
            return destroyed;
        }

        private static float SumBuildingHp(Building fortress, Building leftTower, Building rightTower)
        {
            float sum = 0f;
            if (fortress != null && fortress.Health != null) sum += fortress.Health.CurrentHealth;
            if (leftTower != null && leftTower.Health != null) sum += leftTower.Health.CurrentHealth;
            if (rightTower != null && rightTower.Health != null) sum += rightTower.Health.CurrentHealth;
            return sum;
        }
    }
}
