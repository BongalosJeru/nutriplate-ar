using System;
using UnityEngine;
using NutriPlateAR.AR;
using NutriPlateAR.Food;
using NutriPlateAR.Missions;
using NutriPlateAR.Scoring;
using NutriPlateAR.Recipes;
using NutriPlateAR.UI;

namespace NutriPlateAR.Core
{
    public enum GameState
    {
        MainMenu,
        Scanning,
        Gameplay,
        MissionResult,
        FinalResults
    }

    public class GameManager : MonoBehaviour
    {
        private static GameManager _instance;
        public static GameManager Instance
        {
            get => _instance != null ? _instance : null;
            set => _instance = value;
        }

        [Header("State")]
        [SerializeField] private GameState currentState = GameState.MainMenu;
        public GameState CurrentState => currentState;

        [Header("Mission Selection")]
        [SerializeField] private MissionType selectedMission = MissionType.Mission1_BalancedMeal;
        public MissionType SelectedMission => selectedMission;

        public event Action<GameState> OnGameStateChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            // Target smooth 60 FPS for responsive mobile AR gameplay
            Application.targetFrameRate = 60;

            // Ensure RecipeManager is active
            if (GetComponent<RecipeManager>() == null)
            {
                gameObject.AddComponent<RecipeManager>();
            }
        }

        private void Start()
        {
            // Subscribe to AR tracking events
            if (ARManager.Instance != null)
            {
                ARManager.Instance.OnTargetFound += HandleTargetFound;
                ARManager.Instance.OnTargetLost += HandleTargetLost;
            }

            ChangeState(GameState.MainMenu);
        }

        public void ChangeState(GameState newState)
        {
            currentState = newState;
            Debug.Log($"[GameManager] State changed to: {newState}");
            OnGameStateChanged?.Invoke(newState);
        }

        public void StartGame(MissionType mission = MissionType.Mission1_BalancedMeal)
        {
            selectedMission = mission;

            // Every new game run starts with score 0 and 0 coins
            if (mission == MissionType.Mission1_BalancedMeal)
            {
                ScoreManager.Instance?.ResetRun();
            }
            else if (mission == MissionType.Mission3_BudgetChallenge)
            {
                ScoreManager.Instance?.PrepareMission3();
            }

            // Start scanning for game mat
            ChangeState(GameState.Scanning);

            // If already tracked or simulated, transition directly to gameplay
            if (ARManager.Instance != null && ARManager.Instance.IsTargetTracked)
            {
                StartMission(selectedMission);
            }
        }

        public void StartMission(MissionType mission)
        {
            selectedMission = mission;
            ScoreManager.Instance?.ResetMissionScoredItems();

            if (mission == MissionType.Mission3_BudgetChallenge)
            {
                ScoreManager.Instance?.PrepareMission3();
            }

            MissionManager.Instance?.StartMission(mission);
            ChangeState(GameState.Gameplay);
        }

        public void HandleTargetFound()
        {
            if (currentState == GameState.Scanning)
            {
                // Launch the selected mission once Game Mat is detected
                Debug.Log($"[GameManager] Game Mat detected! Starting {selectedMission}");
                StartMission(selectedMission);
            }
            else if (currentState == GameState.Gameplay)
            {
                Debug.Log("[GameManager] Game Mat re-acquired during Gameplay.");
                PlateManager.Instance?.SetFoodInstancesVisible(true);
            }
        }

        public void HandleTargetLost()
        {
            Debug.Log("[GameManager] AR Target Lost");
            PlateManager.Instance?.SetFoodInstancesVisible(false);
        }

        public void SubmitMeal()
        {
            if (MissionManager.Instance != null)
            {
                var result = MissionManager.Instance.ValidateCurrentMission();
                ChangeState(GameState.MissionResult);
                UIManager.Instance?.ShowMissionResult(result);
            }
        }

        public void RetryCurrentMission()
        {
            if (MissionManager.Instance != null)
            {
                var cur = MissionManager.Instance.CurrentMission;

                if (cur == MissionType.Mission1_BalancedMeal)
                {
                    // Mission 1: Complete run reset. Score returns to 0, coins return to 0.
                    ScoreManager.Instance?.ResetRun();
                    PlateManager.Instance?.ClearPlate(clearLocked: true);
                    MissionManager.Instance.StartMission(MissionType.Mission1_BalancedMeal, forceNewRandomSetup: true);
                    ChangeState(GameState.Gameplay);
                    UIManager.Instance?.ShowToast("Starting fresh run on Mission 1.");
                    return;
                }
                else if (cur == MissionType.Mission2_MissingGroup)
                {
                    // Mission 2: Retry Mission 2 only. Preserves Mission 1 score and progress.
                    // Rolls back any Mission 2 points/coins and starts a clean detective puzzle.
                    ScoreManager.Instance?.ResetMission2Retry();
                    PlateManager.Instance?.ClearPlate(clearLocked: true);
                    MissionManager.Instance.StartMission(MissionType.Mission2_MissingGroup, forceNewRandomSetup: true);
                    ChangeState(GameState.Gameplay);
                    UIManager.Instance?.ShowToast("Retrying Mission 2 with a new detective clue.");
                    return;
                }
                else if (cur == MissionType.Mission3_BudgetChallenge)
                {
                    // Mission 3: Retrying a recipe refunds spent coins for that attempt,
                    // preserving earlier earned scores and coins without duplication.
                    ScoreManager.Instance?.ResetMission3Retry();

                    if (MissionManager.Instance.Mission3FailCount >= 2)
                    {
                        // Player failed 2 times on this recipe! Trigger friendly adaptive swap
                        if (RecipeManager.Instance != null)
                        {
                            RecipeManager.Instance.SelectRandomRecipe();
                        }
                        MissionManager.Instance.ResetMission3FailCount();
                        PlateManager.Instance?.ClearPlate(clearLocked: true);
                        MissionManager.Instance.StartMission(MissionType.Mission3_BudgetChallenge, forceNewRandomSetup: false);
                        ChangeState(GameState.Gameplay);

                        string newDish = RecipeManager.Instance?.CurrentRecipe?.recipeName ?? "New Filipino Recipe";
                        UIManager.Instance?.ShowRecipeSwappedModal(newDish);
                        return;
                    }
                    else
                    {
                        // Retry the SAME recipe!
                        PlateManager.Instance?.ClearPlate(clearLocked: true);
                        MissionManager.Instance.StartMission(MissionType.Mission3_BudgetChallenge, forceNewRandomSetup: false);
                        ChangeState(GameState.Gameplay);
                        UIManager.Instance?.ShowToast($"Retrying {RecipeManager.Instance?.CurrentRecipe?.recipeName} (Attempt {MissionManager.Instance.Mission3FailCount + 1}/2).");
                        return;
                    }
                }

                StartMission(cur);
            }
        }

        public void ChangeMission3RecipeAndRetry()
        {
            // Refund attempt coins and reset M3 attempt
            ScoreManager.Instance?.ResetMission3Retry();
            if (RecipeManager.Instance != null)
            {
                RecipeManager.Instance.SelectRandomRecipe();
            }
            if (MissionManager.Instance != null)
            {
                MissionManager.Instance.ResetMission3FailCount();
            }
            PlateManager.Instance?.ClearPlate(clearLocked: true);
            MissionManager.Instance?.StartMission(MissionType.Mission3_BudgetChallenge, forceNewRandomSetup: false);
            ChangeState(GameState.Gameplay);
            UIManager.Instance?.ShowToast($"Switched recipe to: {RecipeManager.Instance?.CurrentRecipe?.recipeName}!");
        }

        public void NextMission()
        {
            if (MissionManager.Instance != null)
            {
                int nextId = (int)MissionManager.Instance.CurrentMission + 1;
                if (nextId <= 3)
                {
                    StartMission((MissionType)nextId);
                }
                else
                {
                    ShowFinalResults();
                }
            }
        }

        public void ShowFinalResults()
        {
            ChangeState(GameState.FinalResults);
            UIManager.Instance?.ShowFinalResults();
        }

        public void ReturnToMainMenu()
        {
            PlateManager.Instance?.ClearPlate();
            ARManager.Instance?.ResetTracking();
            ChangeState(GameState.MainMenu);
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }

            if (ARManager.Instance != null)
            {
                ARManager.Instance.OnTargetFound -= HandleTargetFound;
                ARManager.Instance.OnTargetLost -= HandleTargetLost;
            }
        }

        public void ExitGame()
        {
            Debug.Log("[GameManager] Exiting application...");
            Application.Quit();
        }
    }
}
