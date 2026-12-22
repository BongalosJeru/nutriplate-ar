using System;
using System.Collections.Generic;
using UnityEngine;
using NutriPlateAR.Food;
using NutriPlateAR.Recipes;
using NutriPlateAR.Scoring;

namespace NutriPlateAR.Missions
{
    public enum MissionType
    {
        Mission1_BalancedMeal = 1,
        Mission2_MissingGroup = 2,
        Mission3_BudgetChallenge = 3
    }

    public class MissionResult
    {
        public bool isSuccess;
        public int missionId;
        public string title;
        public string feedbackMessage;
        public int scoreEarned;
        public int starsEarned;
    }

    public class MissionManager : MonoBehaviour
    {
        private static MissionManager _instance;
        public static MissionManager Instance
        {
            get => _instance != null ? _instance : null;
            set => _instance = value;
        }

        [Header("Current Mission State")]
        [SerializeField] private MissionType currentMission = MissionType.Mission1_BalancedMeal;
        public MissionType CurrentMission => currentMission;

        [Header("Mission 2 Setup Settings")]
        private FoodGroup mission2MissingGroup = FoodGroup.Glow;
        public FoodGroup Mission2MissingGroup => mission2MissingGroup;
        private string mission2Clue = "";
        public string Mission2Clue => mission2Clue;
        private string[] mission2Hints = new string[3];
        private int currentHintLevel = 0;
        public int CurrentHintLevel => currentHintLevel;
        public int MaxHints => 3;
        public bool HasMoreHints => currentHintLevel < 3;
        private string mission2StartingFoodAId = "";
        private string mission2StartingFoodBId = "";
        public string StartingFoodAId => mission2StartingFoodAId;
        public string StartingFoodBId => mission2StartingFoodBId;

        [Header("Classification Tracking (Mission 1)")]
        private HashSet<string> classifiedFoodIds = new HashSet<string>();

        private bool isCurrentSubmissionScored = false;

        public event Action<MissionType> OnMissionStarted;
        public event Action<MissionResult> OnMissionCompleted;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            if (PlateManager.Instance != null)
            {
                PlateManager.Instance.OnPlateContentsChanged += HandlePlateContentsChanged;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            if (PlateManager.Instance != null)
            {
                PlateManager.Instance.OnPlateContentsChanged -= HandlePlateContentsChanged;
            }
        }

        private void HandlePlateContentsChanged()
        {
            isCurrentSubmissionScored = false;
        }

        [Header("Mission 3 Adaptive Retries")]
        [SerializeField] private int mission3FailCount = 0;
        public int Mission3FailCount => mission3FailCount;
        public void ResetMission3FailCount() => mission3FailCount = 0;

        public void StartMission(MissionType mission, bool forceNewRandomSetup = true)
        {
            if (_instance == null) _instance = this;
            currentMission = mission;
            isCurrentSubmissionScored = false;
            classifiedFoodIds.Clear();
            PlateManager.Instance?.ClearPlate(clearLocked: true);

            switch (mission)
            {
                case MissionType.Mission1_BalancedMeal:
                    SetupMission1();
                    break;
                case MissionType.Mission2_MissingGroup:
                    SetupMission2();
                    break;
                case MissionType.Mission3_BudgetChallenge:
                    SetupMission3(forceNewRandomSetup);
                    break;
            }

            Debug.Log($"[MissionManager] Started {mission} (forceNew: {forceNewRandomSetup})");
            OnMissionStarted?.Invoke(mission);
        }

        public void StartMission(MissionType mission)
        {
            StartMission(mission, true);
        }

        private void SetupMission1()
        {
            // Empty plate, player must classify foods before placement
        }

        private void SetupMission2()
        {
            currentHintLevel = 0;
            // Preset 2 food groups with varied realistic combinations
            int combo = UnityEngine.Random.Range(0, 4);
            string foodAId, foodBId;

            switch (combo)
            {
                case 0:
                    // Has Go + Grow -> Missing Glow
                    foodAId = "go_rice";
                    foodBId = "grow_fish";
                    mission2MissingGroup = FoodGroup.Glow;
                    mission2Clue = "Detective Clue: Your meal already has food that gives you energy and food that helps build your body. What kind of food is still missing?";
                    mission2Hints = new string[]
                    {
                        "Think about colorful fruits and vegetables that provide vitamins and minerals to help keep your body healthy.",
                        "Look for foods such as cabbage, carrot, banana, tomato, or eggplant in your inventory.",
                        "The missing group is GLOW (Body-Regulating foods)!"
                    };
                    break;
                case 1:
                    // Has Grow + Glow -> Missing Go
                    foodAId = "grow_chicken";
                    foodBId = "glow_cabbage";
                    mission2MissingGroup = FoodGroup.Go;
                    mission2Clue = "Detective Clue: Your meal already has food that helps build your body and food that regulates body functions. What kind of food is still missing?";
                    mission2Hints = new string[]
                    {
                        "Think about grains, rice, or root crops that keep you energized throughout the day.",
                        "Look for foods such as white rice, sweet corn, or sweet potato (kamote) in your inventory.",
                        "The missing group is GO (Energy-Giving foods)!"
                    };
                    break;
                case 2:
                    // Has Go + Glow -> Missing Grow
                    foodAId = "go_potato";
                    foodBId = "glow_carrot";
                    mission2MissingGroup = FoodGroup.Grow;
                    mission2Clue = "Detective Clue: Your meal already has food that gives you energy and food that regulates body functions. What kind of food is still missing?";
                    mission2Hints = new string[]
                    {
                        "Think about protein-rich foods that help repair tissues, strengthen bones, and build muscles.",
                        "Look for foods such as fish, chicken, boiled egg, or tofu (tokwa) in your inventory.",
                        "The missing group is GROW (Body-Building foods)!"
                    };
                    break;
                default:
                    // Has Go + Grow -> Missing Glow (Eggplant/Tomato)
                    foodAId = "go_corn";
                    foodBId = "grow_egg";
                    mission2MissingGroup = FoodGroup.Glow;
                    mission2Clue = "Detective Clue: Your meal already has food that gives you energy and food that helps build your body. What kind of food is still missing?";
                    mission2Hints = new string[]
                    {
                        "Think about colorful fruits and vegetables that provide vitamins and minerals to help keep your body healthy.",
                        "Look for foods such as cabbage, carrot, banana, tomato, or eggplant in your inventory.",
                        "The missing group is GLOW (Body-Regulating foods)!"
                    };
                    break;
            }

            mission2StartingFoodAId = foodAId;
            mission2StartingFoodBId = foodBId;

            var foodA = FoodManager.Instance?.GetFoodById(foodAId);
            var foodB = FoodManager.Instance?.GetFoodById(foodBId);

            if (foodA != null) PlateManager.Instance?.AddFood(foodA, isLocked: true);
            if (foodB != null) PlateManager.Instance?.AddFood(foodB, isLocked: true);
        }

        public string RevealNextHint()
        {
            if (mission2Hints == null || mission2Hints.Length == 0) return "";
            if (currentHintLevel < mission2Hints.Length)
            {
                currentHintLevel++;
            }
            return GetLatestHint();
        }

        public string GetLatestHint()
        {
            if (mission2Hints == null || currentHintLevel <= 0 || currentHintLevel > mission2Hints.Length) return "";
            return mission2Hints[currentHintLevel - 1];
        }

        public string GetCurrentHintSummary()
        {
            if (mission2Hints == null || currentHintLevel <= 0) return "";
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < currentHintLevel && i < mission2Hints.Length; i++)
            {
                sb.AppendLine($"• Hint {i + 1}: {mission2Hints[i]}");
            }
            return sb.ToString().TrimEnd();
        }

        private void SetupMission3(bool randomizeRecipe = true)
        {
            if (RecipeManager.Instance != null)
            {
                if (randomizeRecipe || RecipeManager.Instance.CurrentRecipe == null)
                {
                    RecipeManager.Instance.SelectRandomRecipe();
                }
            }
        }

        public bool IsFoodClassified(string foodId)
        {
            return classifiedFoodIds.Contains(foodId);
        }

        public void MarkFoodClassified(string foodId)
        {
            classifiedFoodIds.Add(foodId);
        }

        public MissionResult ValidateCurrentMission()
        {
            var foods = PlateManager.Instance != null ? PlateManager.Instance.GetCurrentFoods() : new List<FoodItem>();
            var groups = PlateManager.Instance != null ? PlateManager.Instance.GetRepresentedGroups() : new HashSet<FoodGroup>();
            int totalCost = PlateManager.Instance != null ? PlateManager.Instance.GetTotalCost() : 0;

            var result = new MissionResult
            {
                missionId = (int)currentMission,
                title = GetMissionTitle(currentMission)
            };

            switch (currentMission)
            {
                case MissionType.Mission1_BalancedMeal:
                    ValidateMission1(foods, groups, result);
                    break;

                case MissionType.Mission2_MissingGroup:
                    ValidateMission2(foods, groups, result);
                    break;

                case MissionType.Mission3_BudgetChallenge:
                    ValidateMission3(foods, groups, totalCost, result);
                    break;
            }

            // Award score and save only if not already scored for this submission
            if (!isCurrentSubmissionScored)
            {
                if (result.isSuccess)
                {
                    ScoreManager.Instance?.RecordMissionSuccess(result.missionId, result.scoreEarned, result.starsEarned);
                }
                else if (result.missionId == 3 && RecipeManager.Instance?.CurrentRecipe != null)
                {
                    ScoreManager.Instance?.RecordMission3Outcome(RecipeManager.Instance.CurrentRecipe.recipeName, result.scoreEarned, result.starsEarned, false);
                }
                isCurrentSubmissionScored = true;
            }
            else
            {
                Debug.Log("[MissionManager] Meal already submitted and scored. Duplicate score prevented.");
            }

            OnMissionCompleted?.Invoke(result);
            return result;
        }

        private void ValidateMission1(List<FoodItem> foods, HashSet<FoodGroup> groups, MissionResult result)
        {
            var distractorsOnPlate = foods.FindAll(f => f != null && f.isDistractor);
            bool hasJunkFood = distractorsOnPlate.Count > 0;

            // Only count non-distractor whole foods towards Go/Grow/Glow completeness
            var coreGroups = new HashSet<FoodGroup>();
            foreach (var f in foods)
            {
                if (f != null && !f.isDistractor)
                {
                    coreGroups.Add(f.foodGroup);
                }
            }

            bool hasGo = coreGroups.Contains(FoodGroup.Go);
            bool hasGrow = coreGroups.Contains(FoodGroup.Grow);
            bool hasGlow = coreGroups.Contains(FoodGroup.Glow);

            // Correct placement points: +10 per core group (max 30)
            int placementPoints = coreGroups.Count * 10;
            // Junk food deduction: -10 per junk food
            int junkDeduction = distractorsOnPlate.Count * 10;
            int penalties = ScoreManager.Instance != null ? ScoreManager.Instance.CurrentMissionPenalties : 0;

            if (hasGo && hasGrow && hasGlow)
            {
                if (distractorsOnPlate.Count >= 2)
                {
                    // Adding multiple junk foods prevents credit for a balanced meal
                    mission3FailCount++;
                    result.isSuccess = false;
                    result.starsEarned = 1;
                    int calculatedScore = Mathf.Clamp(placementPoints - junkDeduction - penalties, 0, 90);
                    result.scoreEarned = calculatedScore;
                    var junkNames = distractorsOnPlate.ConvertAll(d => d.foodName);
                    result.feedbackMessage = $"Your plate includes multiple packaged snacks ({string.Join(", ", junkNames)}). Even though Go, Grow, and Glow foods are present, excessive snacks prevent this from being a wholesome balanced meal. Enjoy snacks in moderation and make whole foods the focus!";
                }
                else if (distractorsOnPlate.Count == 1)
                {
                    // Single junk food: placement (30) - junk deduction (10) + completion bonus (40) = 60 pts, max 2 stars
                    result.isSuccess = true;
                    int completionBonus = 40;
                    int calculatedScore = Mathf.Clamp(placementPoints - junkDeduction + completionBonus - penalties, 0, 90);
                    result.scoreEarned = calculatedScore; // Exactly 60 pts if no penalties
                    result.starsEarned = 2;
                    var junkNames = distractorsOnPlate.ConvertAll(d => d.foodName);
                    result.feedbackMessage = $"Good effort assembling Go, Grow, and Glow foods! However, including snacks ({string.Join(", ", junkNames)}) adds extra sodium, sugars, and saturated fats. While snacks can be enjoyed occasionally in moderation, Pinggang Pinoy recommends building balanced daily meals around nutrient-dense whole foods.";
                }
                else
                {
                    // Flawless balanced meal: placement (30) + completion bonus (60) = 90 pts, 3 stars
                    result.isSuccess = true;
                    int completionBonus = 60;
                    int calculatedScore = Mathf.Clamp(placementPoints + completionBonus - penalties, 0, 90);
                    result.scoreEarned = calculatedScore; // Exactly 90 pts if no penalties
                    result.starsEarned = 3;
                    result.feedbackMessage = "Mabuhay! You successfully classified the foods and assembled a balanced Pinggang Pinoy meal with Go, Grow, and Glow foods!";
                }
            }
            else
            {
                mission3FailCount++;
                result.isSuccess = false;
                result.starsEarned = 0;
                int calculatedScore = Mathf.Clamp(placementPoints - junkDeduction - penalties, 0, 90);
                result.scoreEarned = calculatedScore;
                var missing = new List<string>();
                if (!hasGo) missing.Add("Go (Energy-Giving)");
                if (!hasGrow) missing.Add("Grow (Body-Building)");
                if (!hasGlow) missing.Add("Glow (Body-Regulating)");

                if (hasJunkFood)
                {
                    var junkNames = distractorsOnPlate.ConvertAll(d => d.foodName);
                    result.feedbackMessage = $"Your meal includes {string.Join(", ", junkNames)}, which can NEVER substitute for the missing {string.Join(", ", missing)} food group(s). Packaged snacks do not provide the essential nutrients needed to balance your plate. Choose wholesome Pinggang Pinoy foods!";
                }
                else
                {
                    result.feedbackMessage = $"Your meal is still missing: {string.Join(", ", missing)}. Make sure all 3 food groups are represented on the plate!";
                }
            }
        }

        private void ValidateMission2(List<FoodItem> foods, HashSet<FoodGroup> groups, MissionResult result)
        {
            var distractorsOnPlate = foods.FindAll(f => f != null && f.isDistractor);
            bool hasJunkFood = distractorsOnPlate.Count > 0;

            var coreGroups = new HashSet<FoodGroup>();
            foreach (var f in foods)
            {
                if (f != null && !f.isDistractor)
                {
                    coreGroups.Add(f.foodGroup);
                }
            }

            bool hasGo = coreGroups.Contains(FoodGroup.Go);
            bool hasGrow = coreGroups.Contains(FoodGroup.Grow);
            bool hasGlow = coreGroups.Contains(FoodGroup.Glow);
            bool addedMissing = coreGroups.Contains(mission2MissingGroup);

            bool hasStartingA = foods.Exists(f => f.foodId == mission2StartingFoodAId);
            bool hasStartingB = foods.Exists(f => f.foodId == mission2StartingFoodBId);

            if (hasJunkFood)
            {
                // Junk food placed: does not count as correct answer for missing group, score penalty applied
                mission3FailCount++;
                result.isSuccess = false;
                result.starsEarned = 0;
                result.scoreEarned = 0;
                var junkNames = distractorsOnPlate.ConvertAll(d => d.foodName);
                result.feedbackMessage = $"{string.Join(", ", junkNames)} is an extra snack and never counts as the missing {mission2MissingGroup} food group. Pinggang Pinoy requires a wholesome, nutrient-dense {mission2MissingGroup} food to complete the meal!";
            }
            else if (hasGo && hasGrow && hasGlow && addedMissing && hasStartingA && hasStartingB)
            {
                result.isSuccess = true;
                // Base 90 points minus 10 points per hint revealed (max 3 hints = -30 points)
                int baseScore = Mathf.Max(30, 90 - (currentHintLevel * 10));
                int penalties = ScoreManager.Instance != null ? ScoreManager.Instance.CurrentMissionPenalties : 0;
                int calculatedScore = Mathf.Clamp(baseScore - penalties, 30, 90);
                result.scoreEarned = calculatedScore;
                result.starsEarned = result.scoreEarned >= 80 ? 3 : (result.scoreEarned >= 65 ? 2 : 1);
                result.feedbackMessage = $"Brilliant detective work! You correctly solved the clue and added a {mission2MissingGroup} food to complete the Pinggang Pinoy meal.";
            }
            else if (!hasStartingA || !hasStartingB)
            {
                result.isSuccess = false;
                result.starsEarned = 0;
                result.scoreEarned = 0;
                result.feedbackMessage = "The original starting ingredients are required and must remain on the plate!";
            }
            else
            {
                mission3FailCount++;
                result.isSuccess = false;
                result.starsEarned = 1;
                result.scoreEarned = 20;
                result.feedbackMessage = $"Not quite! The meal still needs a food from the {mission2MissingGroup} food group. Read the detective clue and inspect your plate!";
            }
        }

        private void ValidateMission3(List<FoodItem> foods, HashSet<FoodGroup> groups, int totalCost, MissionResult result)
        {
            var recipe = RecipeManager.Instance?.CurrentRecipe;
            if (recipe == null)
            {
                result.isSuccess = false;
                result.feedbackMessage = "No recipe selected.";
                return;
            }

            int effectiveBudget = RecipeManager.GetEffectiveBudget();

            var distractorsOnPlate = foods.FindAll(f => f != null && f.isDistractor);
            if (distractorsOnPlate.Count > 0)
            {
                // Junk food included in recipe: forces challenge failure with explanation
                mission3FailCount++;
                result.isSuccess = false;
                result.starsEarned = 1;
                result.scoreEarned = 15;
                var junkNames = distractorsOnPlate.ConvertAll(d => d.foodName);
                result.feedbackMessage = $"Recipe challenge failed! Authentic {recipe.recipeName} is cooked with traditional wholesome ingredients. Packaged snacks like {string.Join(", ", junkNames)} do not belong in this recipe!";
                ScoreManager.Instance?.RecordMission3Outcome(recipe.recipeName, result.scoreEarned, result.starsEarned, false);
                return;
            }

            bool recipeComplete = recipe.IsCombinationComplete(foods);
            bool withinBudget = totalCost <= effectiveBudget;
            bool hasAllGroups = groups.Contains(FoodGroup.Go) && groups.Contains(FoodGroup.Grow) && groups.Contains(FoodGroup.Glow);

            if (recipeComplete && withinBudget)
            {
                mission3FailCount = 0;
                result.isSuccess = true;
                // Base score: 10 per ingredient + 20 objective + 10 all groups + 30 completion
                int baseScore = (recipe.requiredFoodIds.Count * 10) + 60;
                // Budget bonus if spent under budget
                if (totalCost < effectiveBudget) baseScore += 10;

                result.scoreEarned = baseScore;
                result.starsEarned = totalCost <= (effectiveBudget - 10) ? 3 : 2;

                string dishName = recipe.recipeName;
                result.feedbackMessage = $"Outstanding Chef! You successfully prepared {dishName} within budget (Spent: {totalCost}/{effectiveBudget} coins)!\n\n{recipe.educationalExplanation}";

                ScoreManager.Instance?.RecordMission3Outcome(recipe.recipeName, result.scoreEarned, result.starsEarned, true);
                ScoreManager.Instance?.SpendCoins(totalCost);

                // Trigger dish transformation check (Option A / Option B)
                Transform plateAnchor = PlateManager.Instance != null ? PlateManager.Instance.transform : null;
                RecipeManager.Instance?.ApplyDishTransformation(plateAnchor);
            }
            else if (!recipeComplete)
            {
                mission3FailCount++;
                result.isSuccess = false;
                result.starsEarned = 1;
                result.scoreEarned = 20;

                var missingNames = recipe.GetMissingIngredientNames(foods, id =>
                {
                    var item = FoodManager.Instance?.GetFoodById(id);
                    return item != null ? item.foodName : id;
                });

                result.feedbackMessage = $"Recipe incomplete! To make {recipe.recipeName}, you still need to add: {string.Join(", ", missingNames)}.";
                ScoreManager.Instance?.RecordMission3Outcome(recipe.recipeName, result.scoreEarned, result.starsEarned, false);
            }
            else
            {
                mission3FailCount++;
                result.isSuccess = false;
                result.starsEarned = 1;
                result.scoreEarned = 30;
                result.feedbackMessage = $"Your meal has all ingredients for {recipe.recipeName}, but exceeds your available budget of {effectiveBudget} coins! Total cost: {totalCost} coins.";
                ScoreManager.Instance?.RecordMission3Outcome(recipe.recipeName, result.scoreEarned, result.starsEarned, false);
            }
        }

        public string GetMissionTitle(MissionType mission)
        {
            switch (mission)
            {
                case MissionType.Mission1_BalancedMeal:
                    return "Mission 1: The Meal Planner";
                case MissionType.Mission2_MissingGroup:
                    return "Mission 2: The Meal Detective";
                case MissionType.Mission3_BudgetChallenge:
                    var recipe = RecipeManager.Instance?.CurrentRecipe;
                    return recipe != null ? $"Mission 3: {recipe.recipeName}" : "Mission 3: Filipino Recipe Builder";
                default:
                    return "NutriPlate AR Mission";
            }
        }

        public string GetMissionInstructions(MissionType mission)
        {
            switch (mission)
            {
                case MissionType.Mission1_BalancedMeal:
                    return "Classify foods into Go, Grow, or Glow, and assemble a balanced Pinggang Pinoy meal with at least one food from each group.";
                case MissionType.Mission2_MissingGroup:
                    return !string.IsNullOrEmpty(mission2Clue) ? mission2Clue : "Examine the partially completed plate, identify the missing nutrient group, and add a food to complete it!";
                case MissionType.Mission3_BudgetChallenge:
                    var recipe = RecipeManager.Instance?.CurrentRecipe;
                    int effectiveBudget = RecipeManager.GetEffectiveBudget();
                    if (recipe != null)
                    {
                        return $"Recipe Challenge: Recreate {recipe.recipeName}!\n{recipe.description} (Budget: {effectiveBudget} Coins)";
                    }
                    return $"Recreate the assigned Filipino recipe on the plate while staying within your {effectiveBudget} Coin budget.";
                default:
                    return "";
            }
        }
    }
}
