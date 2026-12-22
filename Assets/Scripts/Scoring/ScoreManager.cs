using System;
using System.Collections.Generic;
using UnityEngine;
using NutriPlateAR.Food;

namespace NutriPlateAR.Scoring
{
    public class ScoreManager : MonoBehaviour
    {
        private static ScoreManager _instance;
        public static ScoreManager Instance
        {
            get => _instance != null ? _instance : null;
            set => _instance = value;
        }

        [Header("Runtime Points")]
        [SerializeField] private int currentSessionScore = 0;
        public int CurrentSessionScore => currentSessionScore;

        [Header("Coin Budget System (Connected from M1 & M2 to M3)")]
        [SerializeField] private int availableCoins = 0;
        public int AvailableCoins => availableCoins;

        [SerializeField] private int totalCoinsEarned = 0;
        public int TotalCoinsEarned => totalCoinsEarned;

        [SerializeField] private int totalCoinsSpent = 0;
        public int TotalCoinsSpent => totalCoinsSpent;

        [Header("Per-Mission Run Performance")]
        public int Mission1Score { get; private set; } = 0;
        public int Mission1Stars { get; private set; } = 0;
        public bool Mission1Passed { get; private set; } = false;

        public int Mission2Score { get; private set; } = 0;
        public int Mission2Stars { get; private set; } = 0;
        public bool Mission2Passed { get; private set; } = false;

        public int Mission3Score { get; private set; } = 0;
        public int Mission3Stars { get; private set; } = 0;
        public bool Mission3Passed { get; private set; } = false;
        public string Mission3RecipeName { get; private set; } = "";

        [Header("Run Learning Statistics")]
        public int CorrectSelectionsCount { get; private set; } = 0;
        public int IncorrectSelectionsCount { get; private set; } = 0;
        public int JunkFoodSelectionsCount { get; private set; } = 0;

        public HashSet<FoodGroup> CorrectFoodGroups { get; } = new HashSet<FoodGroup>();
        public List<string> SelectedJunkFoodNames { get; } = new List<string>();

        // Tracks items already awarded points in the active mission to prevent duplicate farming
        private HashSet<string> scoredFoodIds = new HashSet<string>();
        private HashSet<string> penalizedFoodIds = new HashSet<string>();
        private int currentMissionPenalties = 0;
        public const int MaxMissionPenaltyCap = 20;

        public int CurrentMissionPenalties => currentMissionPenalties;

        // Run tracking for clean per-mission retries and rollbacks
        [SerializeField] private int m1CoinsAwarded = 0;
        public int M1CoinsAwarded => m1CoinsAwarded;
        [SerializeField] private int m2CoinsAwarded = 0;
        public int M2CoinsAwarded => m2CoinsAwarded;
        [SerializeField] private int m3StartingCoins = 0;
        public int M3StartingCoins => m3StartingCoins;

        public event Action<int> OnScoreChanged;
        public event Action<int> OnCoinsChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void AddScore(int points)
        {
            if (points <= 0) return;
            currentSessionScore += points;
            OnScoreChanged?.Invoke(currentSessionScore);
        }

        public void DeductScore(int points)
        {
            if (points <= 0) return;
            currentSessionScore = Mathf.Max(0, currentSessionScore - points);
            OnScoreChanged?.Invoke(currentSessionScore);
        }

        public void RecordMissionSuccess(int missionId, int score, int stars)
        {
            SaveManager.SaveMissionResult(missionId, score, stars);

            if (missionId == 1)
            {
                Mission1Score = score;
                Mission1Stars = stars;
                Mission1Passed = true;
                ConvertMissionScoreToCoins(1, score);
            }
            else if (missionId == 2)
            {
                Mission2Score = score;
                Mission2Stars = stars;
                Mission2Passed = true;
                ConvertMissionScoreToCoins(2, score);
            }
            else if (missionId == 3)
            {
                Mission3Score = score;
                Mission3Stars = stars;
                Mission3Passed = true;
            }

            // Total session score is the exact sum of completed mission scores
            currentSessionScore = Mission1Score + Mission2Score + Mission3Score;
            OnScoreChanged?.Invoke(currentSessionScore);
        }

        public void RecordMission3Outcome(string recipeName, int score, int stars, bool passed)
        {
            Mission3RecipeName = recipeName;
            Mission3Score = passed ? score : 0;
            Mission3Stars = stars;
            Mission3Passed = passed;
            if (passed)
            {
                SaveManager.SaveMissionResult(3, score, stars);
                currentSessionScore = Mission1Score + Mission2Score + Mission3Score;
                OnScoreChanged?.Invoke(currentSessionScore);
            }
        }

        /// <summary>
        /// Converts score earned from Missions 1 & 2 into coins that fund the player's budget for Mission 3.
        /// Balanced conversion:
        /// - Mission 1: 8 base grant + 0.08x score (Low: 8-10, Avg: 13-14, High: 15 coins)
        /// - Mission 2: 7 base grant + 0.10x score (Low: 7-9, Avg: 13-14, High: 16 coins)
        /// Total M1+M2 Budget: Low: 15-22 (safety floor guarantees 26) | Avg: 27-29 | High: 31 coins.
        /// </summary>
        public void ConvertMissionScoreToCoins(int missionId, int scoreEarned)
        {
            int earnedCoins = 0;
            if (missionId == 1)
            {
                // Balanced conversion: 8 base + 0.08x score (Low: 8-10, Avg: 13-14, High: 15 coins)
                earnedCoins = 8 + Mathf.RoundToInt(Mathf.Max(0, scoreEarned) * 0.08f);
                m1CoinsAwarded = earnedCoins;
            }
            else if (missionId == 2)
            {
                // Balanced conversion: 7 base + 0.10x score (Low: 7-9, Avg: 13-14, High: 16 coins)
                earnedCoins = 7 + Mathf.RoundToInt(Mathf.Max(0, scoreEarned) * 0.10f);
                m2CoinsAwarded = earnedCoins;
            }

            availableCoins += earnedCoins;
            totalCoinsEarned += earnedCoins;
            OnCoinsChanged?.Invoke(availableCoins);
            Debug.Log($"[ScoreManager] Mission {missionId} score ({scoreEarned}) rewarded {earnedCoins} Coins! Available Coins: {availableCoins}");
        }

        public const int SafetyFloorCoins = 26;

        /// <summary>
        /// Establishes the starting budget for Mission 3 with the 26-coin safety floor.
        /// Ensures every player can afford even the largest 5-ingredient recipes (up to 25 coins).
        /// </summary>
        public void PrepareMission3()
        {
            if (availableCoins < SafetyFloorCoins)
            {
                int grant = SafetyFloorCoins - availableCoins;
                availableCoins += grant;
                totalCoinsEarned += grant;
            }
            m3StartingCoins = availableCoins;
            OnCoinsChanged?.Invoke(availableCoins);
            Debug.Log($"[ScoreManager] Mission 3 prepared with {m3StartingCoins} Starting Coins (Safety floor: {SafetyFloorCoins}).");
        }

        public void EnsureStarterCoinsForMission3IfEmpty()
        {
            PrepareMission3();
        }

        /// <summary>
        /// Retries Mission 2 only: keeps completed Mission 1 score and coins intact,
        /// while resetting Mission 2 score, stars, attempt counters, and rolling back any Mission 2 coins.
        /// </summary>
        public void ResetMission2Retry()
        {
            currentSessionScore = Mission1Score;
            availableCoins = m1CoinsAwarded;
            totalCoinsEarned = m1CoinsAwarded;
            totalCoinsSpent = 0;
            m2CoinsAwarded = 0;

            Mission2Score = 0;
            Mission2Stars = 0;
            Mission2Passed = false;
            scoredFoodIds.Clear();
            ResetMissionPenalties();

            OnScoreChanged?.Invoke(currentSessionScore);
            OnCoinsChanged?.Invoke(availableCoins);
            Debug.Log($"[ScoreManager] Mission 2 retrying cleanly. Preserved M1 Score: {Mission1Score}, M1 Coins: {m1CoinsAwarded}.");
        }

        /// <summary>
        /// Retries a recipe in Mission 3: refunds any coins spent on the failed recipe attempt,
        /// restores the starting M3 coin balance, and resets M3 attempt stats without modifying M1/M2 results.
        /// </summary>
        public void ResetMission3Retry()
        {
            availableCoins = m3StartingCoins > 0 ? m3StartingCoins : SafetyFloorCoins;
            totalCoinsSpent = 0;

            Mission3Score = 0;
            Mission3Stars = 0;
            Mission3Passed = false;
            scoredFoodIds.Clear();
            ResetMissionPenalties();

            OnCoinsChanged?.Invoke(availableCoins);
            Debug.Log($"[ScoreManager] Mission 3 retry: refunded coins back to {availableCoins}. M1 and M2 progress preserved.");
        }

        public void SpendCoins(int amount)
        {
            int actual = Mathf.Min(amount, availableCoins);
            availableCoins -= actual;
            totalCoinsSpent += actual;
            OnCoinsChanged?.Invoke(availableCoins);
        }

        public void RefundCoins(int amount)
        {
            availableCoins += amount;
            totalCoinsSpent = Mathf.Max(0, totalCoinsSpent - amount);
            OnCoinsChanged?.Invoke(availableCoins);
        }

        public void RecordFoodSelection(FoodItem food, bool isCorrect)
        {
            if (food == null) return;

            if (food.isDistractor)
            {
                JunkFoodSelectionsCount++;
                if (!SelectedJunkFoodNames.Contains(food.foodName))
                {
                    SelectedJunkFoodNames.Add(food.foodName);
                }
            }
            else if (isCorrect)
            {
                CorrectSelectionsCount++;
                CorrectFoodGroups.Add(food.foodGroup);
            }
            else
            {
                IncorrectSelectionsCount++;
            }
        }

        public bool CanScoreFoodItem(string foodId)
        {
            if (string.IsNullOrEmpty(foodId)) return false;
            return !scoredFoodIds.Contains(foodId);
        }

        public void MarkFoodItemScored(string foodId)
        {
            if (!string.IsNullOrEmpty(foodId))
            {
                scoredFoodIds.Add(foodId);
            }
        }

        public void ResetMissionScoredItems()
        {
            scoredFoodIds.Clear();
            ResetMissionPenalties();
        }

        public bool CanPenalizeFoodItem(string foodId)
        {
            if (string.IsNullOrEmpty(foodId)) return false;
            if (penalizedFoodIds.Contains(foodId)) return false;
            if (currentMissionPenalties >= MaxMissionPenaltyCap) return false;
            return true;
        }

        public int RecordFoodPenalty(string foodId, int penaltyPoints)
        {
            if (!string.IsNullOrEmpty(foodId))
            {
                penalizedFoodIds.Add(foodId);
            }
            int actualDeduction = Mathf.Min(penaltyPoints, MaxMissionPenaltyCap - currentMissionPenalties);
            if (actualDeduction > 0)
            {
                currentMissionPenalties += actualDeduction;
                DeductScore(actualDeduction);
            }
            return actualDeduction;
        }

        public void ResetMissionPenalties()
        {
            penalizedFoodIds.Clear();
            currentMissionPenalties = 0;
        }

        /// <summary>
        /// Resets all session scores and performance metrics to 0 for a fresh game run.
        /// </summary>
        public void ResetRun()
        {
            currentSessionScore = 0;
            availableCoins = 0;
            totalCoinsEarned = 0;
            totalCoinsSpent = 0;
            m1CoinsAwarded = 0;
            m2CoinsAwarded = 0;
            m3StartingCoins = 0;

            Mission1Score = 0;
            Mission1Stars = 0;
            Mission1Passed = false;

            Mission2Score = 0;
            Mission2Stars = 0;
            Mission2Passed = false;

            Mission3Score = 0;
            Mission3Stars = 0;
            Mission3Passed = false;
            Mission3RecipeName = "";

            CorrectSelectionsCount = 0;
            IncorrectSelectionsCount = 0;
            JunkFoodSelectionsCount = 0;

            CorrectFoodGroups.Clear();
            SelectedJunkFoodNames.Clear();
            scoredFoodIds.Clear();
            ResetMissionPenalties();

            OnScoreChanged?.Invoke(currentSessionScore);
            OnCoinsChanged?.Invoke(availableCoins);

            Debug.Log("[ScoreManager] Fresh run started. Scores, coins, and counters reset to 0.");
        }

        public void ResetSessionScore()
        {
            ResetRun();
        }

        public int GetTotalCareerScore()
        {
            return SaveManager.GetTotalScore();
        }
    }
}
