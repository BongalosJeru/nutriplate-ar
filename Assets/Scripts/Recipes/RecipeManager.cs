using System;
using System.Collections.Generic;
using UnityEngine;
using NutriPlateAR.Food;
using NutriPlateAR.Scoring;

namespace NutriPlateAR.Recipes
{
    public class RecipeManager : MonoBehaviour
    {
        private static RecipeManager _instance;
        public static RecipeManager Instance
        {
            get => _instance != null ? _instance : null;
            set => _instance = value;
        }

        [Header("Recipe Database")]
        [SerializeField] private List<FilipinoRecipe> recipes = new List<FilipinoRecipe>();

        [Header("Current Recipe")]
        [SerializeField] private int currentRecipeIndex = 0;
        public FilipinoRecipe CurrentRecipe
        {
            get
            {
                InitializeDefaultRecipesIfEmpty();
                return (recipes != null && recipes.Count > 0 && currentRecipeIndex < recipes.Count) ? recipes[currentRecipeIndex] : null;
            }
        }

        public event Action<FilipinoRecipe> OnRecipeChanged;
        public event Action<FilipinoRecipe> OnRecipeCompleted;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            InitializeDefaultRecipesIfEmpty();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void InitializeDefaultRecipesIfEmpty()
        {
            if (_instance == null) _instance = this;
            if (recipes != null && recipes.Count > 0) return;

            recipes = new List<FilipinoRecipe>
            {
                new FilipinoRecipe
                {
                    recipeId = "recipe_tortang_talong",
                    recipeName = "Tortang Talong with Rice & Tomato Salad",
                    description = "Smoky grilled eggplant coated in egg, served with warm rice and fresh sliced tomatoes.",
                    requiredFoodIds = new List<string> { "go_rice", "grow_egg", "glow_eggplant", "glow_tomato" },
                    budgetLimit = 26,
                    educationalExplanation = "Go: Rice (carbohydrates for fuel). Grow: Egg (protein for body repair). Glow: Eggplant and Tomato (fiber, vitamin A, and lycopene)."
                },
                new FilipinoRecipe
                {
                    recipeId = "recipe_fish_cabbage",
                    recipeName = "Fish with Ginisang Cabbage & Rice",
                    description = "Pan-fried fish paired with sautéed shredded cabbage and sweet carrots over rice.",
                    requiredFoodIds = new List<string> { "go_rice", "grow_fish", "glow_cabbage", "glow_carrot" },
                    budgetLimit = 26,
                    educationalExplanation = "Go: Rice (energy). Grow: Fish (lean protein & omega-3). Glow: Cabbage and Carrot (dietary fiber, vitamin C, and beta-carotene)."
                },
                new FilipinoRecipe
                {
                    recipeId = "recipe_chicken_adobo",
                    recipeName = "Chicken Adobo with Rice & Tomato",
                    description = "Tender savory chicken adobo accompanied by steamed white rice and juicy tomato slices.",
                    requiredFoodIds = new List<string> { "go_rice", "grow_chicken", "glow_tomato" },
                    budgetLimit = 26,
                    educationalExplanation = "Go: Rice (energy-giving carbs). Grow: Chicken (body-building protein). Glow: Tomato (antioxidants & vitamins)."
                },
                new FilipinoRecipe
                {
                    recipeId = "recipe_tofu_sisig",
                    recipeName = "Tofu Sisig with Rice & Carrots",
                    description = "Crispy golden tokwa seasoned with Filipino spices, served with rice and sweet carrots.",
                    requiredFoodIds = new List<string> { "go_rice", "grow_tofu", "glow_carrot" },
                    budgetLimit = 26,
                    educationalExplanation = "Go: Rice (carbohydrates). Grow: Tofu (healthy plant-based protein). Glow: Carrot (vitamin A for eyesight and skin)."
                },
                new FilipinoRecipe
                {
                    recipeId = "recipe_fish_sarciado",
                    recipeName = "Fish Sarciado with Rice",
                    description = "Fried fish simmered in a comforting sauce of fresh tomatoes and beaten egg over rice.",
                    requiredFoodIds = new List<string> { "go_rice", "grow_fish", "grow_egg", "glow_tomato" },
                    budgetLimit = 26,
                    educationalExplanation = "Go: Rice (energy). Grow: Fish & Egg (protein for tissue maintenance). Glow: Tomato (body-regulating vitamin C)."
                },
                new FilipinoRecipe
                {
                    recipeId = "recipe_chicken_soup",
                    recipeName = "Chicken Vegetable Soup with Sweet Potato",
                    description = "Hearty chicken soup enriched with sweet potato cubes, tender cabbage, and carrots.",
                    requiredFoodIds = new List<string> { "go_potato", "grow_chicken", "glow_cabbage", "glow_carrot" },
                    budgetLimit = 26,
                    educationalExplanation = "Go: Sweet Potato (complex carbs & energy). Grow: Chicken (muscle-building protein). Glow: Cabbage & Carrot (minerals & vitamins)."
                },
                new FilipinoRecipe
                {
                    recipeId = "recipe_chicken_fried_rice",
                    recipeName = "Chicken Fried Rice with Eggplant & Tomato",
                    description = "Savory chicken fried rice tossed with sweet corn, eggplant, and tomato.",
                    requiredFoodIds = new List<string> { "go_rice", "go_corn", "grow_chicken", "glow_eggplant", "glow_tomato" },
                    budgetLimit = 26,
                    educationalExplanation = "Go: Rice & Corn (diverse energy). Grow: Chicken (protein). Glow: Eggplant & Tomato (fiber and essential minerals)."
                },
                new FilipinoRecipe
                {
                    recipeId = "recipe_fish_escabeche",
                    recipeName = "Fish Escabeche with Rice & Corn",
                    description = "Filipino sweet and sour fish plated with carrots, cabbage, corn, and steamed rice.",
                    requiredFoodIds = new List<string> { "go_rice", "go_corn", "grow_fish", "glow_carrot", "glow_cabbage" },
                    budgetLimit = 26,
                    educationalExplanation = "Go: Rice & Corn (energy). Grow: Fish (protein & minerals). Glow: Carrot & Cabbage (immune-boosting vitamins)."
                },
                new FilipinoRecipe
                {
                    recipeId = "recipe_tofu_stirfry",
                    recipeName = "Tofu & Vegetable Stir-Fry with Kamote",
                    description = "Golden tofu stir-fried with cabbage and carrots, served with rice and sweet potato.",
                    requiredFoodIds = new List<string> { "go_rice", "go_potato", "grow_tofu", "glow_cabbage", "glow_carrot" },
                    budgetLimit = 26,
                    educationalExplanation = "Go: Rice & Kamote (endurance carbohydrates). Grow: Tofu (plant-based protein). Glow: Cabbage & Carrot (fiber & micronutrients)."
                },
                new FilipinoRecipe
                {
                    recipeId = "recipe_adobo_feast",
                    recipeName = "Chicken Adobo Feast with Tomato-Cabbage Salad",
                    description = "A celebratory meal of chicken adobo, sweet corn, rice, and fresh tomato-cabbage slaw.",
                    requiredFoodIds = new List<string> { "go_rice", "go_corn", "grow_chicken", "glow_tomato", "glow_cabbage" },
                    budgetLimit = 26,
                    educationalExplanation = "Go: Rice & Corn (energy). Grow: Chicken (protein). Glow: Tomato & Cabbage (antioxidants, vitamins, and digestion support)."
                }
            };
        }

        public List<FilipinoRecipe> GetAllRecipes()
        {
            InitializeDefaultRecipesIfEmpty();
            return new List<FilipinoRecipe>(recipes);
        }

        public void SelectRecipe(int index)
        {
            InitializeDefaultRecipesIfEmpty();
            if (recipes == null || recipes.Count == 0) return;
            currentRecipeIndex = Mathf.Clamp(index, 0, recipes.Count - 1);
            OnRecipeChanged?.Invoke(CurrentRecipe);
        }

        public void SelectRandomRecipe()
        {
            InitializeDefaultRecipesIfEmpty();
            if (recipes == null || recipes.Count == 0) return;
            if (recipes.Count > 1)
            {
                int newIndex;
                do
                {
                    newIndex = UnityEngine.Random.Range(0, recipes.Count);
                } while (newIndex == currentRecipeIndex && recipes.Count > 1);
                currentRecipeIndex = newIndex;
            }
            else
            {
                currentRecipeIndex = 0;
            }
            Debug.Log($"[RecipeManager] Selected random recipe ({currentRecipeIndex + 1}/{recipes.Count}): {CurrentRecipe?.recipeName}");
            OnRecipeChanged?.Invoke(CurrentRecipe);
        }

        public static int GetEffectiveBudget()
        {
            int playerCoins = ScoreManager.Instance != null ? ScoreManager.Instance.AvailableCoins : 0;
            return playerCoins > 0 ? Mathf.Max(ScoreManager.SafetyFloorCoins, playerCoins) : ScoreManager.SafetyFloorCoins;
        }

        public bool CheckRecipeComplete(List<FoodItem> currentFoods, int currentCost)
        {
            var recipe = CurrentRecipe;
            if (recipe == null) return false;

            int effectiveBudget = GetEffectiveBudget();
            bool ingredientsComplete = recipe.IsCombinationComplete(currentFoods);
            bool withinBudget = currentCost <= effectiveBudget;

            if (ingredientsComplete && withinBudget)
            {
                OnRecipeCompleted?.Invoke(recipe);
                return true;
            }
            return false;
        }

        public void ApplyDishTransformation(Transform plateAnchor)
        {
            var recipe = CurrentRecipe;
            if (recipe == null || plateAnchor == null) return;

            // Option B: If a finished dish 3D model prefab exists, instantiate it and hide ingredients
            if (recipe.finishedDishPrefab != null)
            {
                Debug.Log($"[RecipeManager] Option B: Swapping ingredients for finished dish model '{recipe.recipeName}'.");
                // Clear individual food instances
                PlateManager.Instance?.ClearPlate();

                // Spawn finished dish model
                var dishInstance = Instantiate(recipe.finishedDishPrefab, plateAnchor);
                dishInstance.name = recipe.recipeName + "_FinishedDish";
                dishInstance.transform.localPosition = new Vector3(0, 0.005f, 0);
                dishInstance.transform.localScale = Vector3.one * 0.06f;
            }
            else
            {
                // Option A: Keep ingredient models visible on the plate
                Debug.Log($"[RecipeManager] Option A: Keeping individual 3D food models visible for '{recipe.recipeName}'.");
            }
        }
    }
}
