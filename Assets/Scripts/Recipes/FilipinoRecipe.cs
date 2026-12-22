using System;
using System.Collections.Generic;
using UnityEngine;
using NutriPlateAR.Food;

namespace NutriPlateAR.Recipes
{
    [Serializable]
    public class FilipinoRecipe
    {
        public string recipeId;
        public string recipeName;
        [TextArea(2, 3)]
        public string description;
        public List<string> requiredFoodIds = new List<string>();
        [TextArea(2, 4)]
        public string educationalExplanation;
        public int budgetLimit = 50;
        public GameObject finishedDishPrefab; // Optional finished dish 3D model (Option B)

        public bool IsCombinationComplete(List<FoodItem> currentFoods)
        {
            if (currentFoods == null || currentFoods.Count < requiredFoodIds.Count) return false;

            var placedIds = new HashSet<string>();
            foreach (var f in currentFoods)
            {
                if (f != null) placedIds.Add(f.foodId);
            }

            foreach (var reqId in requiredFoodIds)
            {
                if (!placedIds.Contains(reqId)) return false;
            }

            return true;
        }

        public List<string> GetMissingIngredientNames(List<FoodItem> currentFoods, Func<string, string> nameLookup)
        {
            var placedIds = new HashSet<string>();
            if (currentFoods != null)
            {
                foreach (var f in currentFoods)
                {
                    if (f != null) placedIds.Add(f.foodId);
                }
            }

            var missing = new List<string>();
            foreach (var reqId in requiredFoodIds)
            {
                if (!placedIds.Contains(reqId))
                {
                    string name = nameLookup != null ? nameLookup(reqId) : reqId;
                    missing.Add(name);
                }
            }
            return missing;
        }
    }
}

