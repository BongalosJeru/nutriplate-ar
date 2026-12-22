using System.Collections.Generic;
using UnityEngine;

namespace NutriPlateAR.Food
{
    public class FoodManager : MonoBehaviour
    {
        private static FoodManager _instance;
        public static FoodManager Instance
        {
            get => _instance != null ? _instance : null;
            set => _instance = value;
        }

        [Header("Food Database Items")]
        [SerializeField] private List<FoodItem> foodItems = new List<FoodItem>();

        private Dictionary<string, FoodItem> foodMap = new Dictionary<string, FoodItem>();
        private List<FoodItem> currentInventoryOrder = new List<FoodItem>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            InitializeDatabase();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void InitializeDatabase()
        {
            if (_instance == null) _instance = this;
            foodMap.Clear();

            // Load all FoodItem assets from Resources/Foods
            var loaded = Resources.LoadAll<FoodItem>("Foods");
            if (loaded != null && loaded.Length > 0)
            {
                foreach (var item in loaded)
                {
                    if (item != null && !foodItems.Contains(item))
                    {
                        foodItems.Add(item);
                    }
                }
            }

            // Ensure all items have simplified, age-appropriate DOST-FNRI nutrition data
            foreach (var item in foodItems)
            {
                if (item != null && !string.IsNullOrEmpty(item.foodId))
                {
                    PopulateDefaultEducationalDataIfMissing(item);
                    foodMap[item.foodId] = item;
                }
            }

            // Ensure distractor items exist in database
            EnsureDistractorsExist();

            // Initial random shuffle of inventory
            ShuffleInventoryOrder();

            Debug.Log($"[FoodManager] Database initialized with {foodItems.Count} foods ({GetCoreFoods().Count} core, {GetDistractorFoods().Count} junk/distractors).");
        }

        /// <summary>
        /// Randomizes the unified inventory food card order using Fisher-Yates shuffle.
        /// Mixes regular foods and junk foods together in unpredictable order.
        /// Preserves the order throughout active gameplay in the current round.
        /// </summary>
        public void ShuffleInventoryOrder()
        {
            currentInventoryOrder = new List<FoodItem>(foodItems);
            for (int i = currentInventoryOrder.Count - 1; i > 0; i--)
            {
                int r = Random.Range(0, i + 1);
                var temp = currentInventoryOrder[i];
                currentInventoryOrder[i] = currentInventoryOrder[r];
                currentInventoryOrder[r] = temp;
            }
            Debug.Log("[FoodManager] Inventory food cards randomized for new round.");
        }

        private void EnsureDistractorsExist()
        {
            string[] distractorIds = { "distractor_chips", "distractor_soda", "distractor_chocolate", "distractor_fries" };
            foreach (var id in distractorIds)
            {
                if (!foodMap.ContainsKey(id))
                {
                    var item = ScriptableObject.CreateInstance<FoodItem>();
                    item.foodId = id;
                    item.isDistractor = true;
                    PopulateDefaultEducationalDataIfMissing(item);
                    foodItems.Add(item);
                    foodMap[id] = item;
                }
            }
        }

        private void PopulateDefaultEducationalDataIfMissing(FoodItem item)
        {
            if (item == null) return;

            switch (item.foodId)
            {
                // GO FOODS
                case "go_rice":
                    if (string.IsNullOrEmpty(item.foodName)) item.foodName = "White Rice";
                    item.foodGroup = FoodGroup.Go;
                    item.isDistractor = false;
                    item.shortDescription = "A staple grain that provides carbohydrates for energy.";
                    item.keyNutrients = "• Carbohydrates\n• B-Vitamins (Thiamine)\n• Minerals";
                    item.educationalBenefits = "Provides carbohydrates that supply energy for daily activities.";
                    item.inGameCost = 4;
                    break;

                case "go_corn":
                    if (string.IsNullOrEmpty(item.foodName)) item.foodName = "Corn";
                    item.foodGroup = FoodGroup.Go;
                    item.isDistractor = false;
                    item.shortDescription = "A sweet golden grain rich in carbohydrates and dietary fiber.";
                    item.keyNutrients = "• Carbohydrates\n• Dietary Fiber\n• B-Vitamins";
                    item.educationalBenefits = "Supplies carbohydrates for energy and dietary fiber.";
                    item.inGameCost = 5;
                    break;

                case "go_potato":
                    if (string.IsNullOrEmpty(item.foodName)) item.foodName = "Sweet Potato (Kamote)";
                    item.foodGroup = FoodGroup.Go;
                    item.isDistractor = false;
                    item.shortDescription = "A root crop rich in carbohydrates, potassium, and fiber.";
                    item.keyNutrients = "• Carbohydrates\n• Dietary Fiber\n• Vitamin A & Potassium";
                    item.educationalBenefits = "Provides carbohydrates for energy, along with vitamin A and potassium.";
                    item.inGameCost = 6;
                    break;

                // GROW FOODS
                case "grow_fish":
                    if (string.IsNullOrEmpty(item.foodName)) item.foodName = "Fish";
                    item.foodGroup = FoodGroup.Grow;
                    item.isDistractor = false;
                    item.shortDescription = "A protein-rich food that supports growth and tissue maintenance.";
                    item.keyNutrients = "• Protein\n• Healthy Fats\n• Phosphorus & Iodine";
                    item.educationalBenefits = "Provides dietary protein and minerals that help build and maintain body tissues.";
                    item.inGameCost = 6;
                    break;

                case "grow_chicken":
                    if (string.IsNullOrEmpty(item.foodName)) item.foodName = "Chicken";
                    item.foodGroup = FoodGroup.Grow;
                    item.isDistractor = false;
                    item.shortDescription = "A lean poultry meat rich in dietary protein.";
                    item.keyNutrients = "• Protein\n• B-Vitamins (Niacin & B6)\n• Phosphorus";
                    item.educationalBenefits = "Provides protein that supports normal body growth and muscle maintenance.";
                    item.inGameCost = 7;
                    break;

                case "grow_egg":
                    if (string.IsNullOrEmpty(item.foodName)) item.foodName = "Boiled Egg";
                    item.foodGroup = FoodGroup.Grow;
                    item.isDistractor = false;
                    item.shortDescription = "A nutrient-packed food rich in complete protein.";
                    item.keyNutrients = "• Complete Protein\n• Choline\n• Vitamin A & Iron";
                    item.educationalBenefits = "Provides high-quality protein, vitamins, and minerals.";
                    item.inGameCost = 5;
                    break;

                case "grow_tofu":
                    if (string.IsNullOrEmpty(item.foodName)) item.foodName = "Tofu (Tokwa)";
                    item.foodGroup = FoodGroup.Grow;
                    item.isDistractor = false;
                    item.shortDescription = "A soy-based food that provides plant protein and minerals.";
                    item.keyNutrients = "• Plant Protein\n• Calcium\n• Iron";
                    item.educationalBenefits = "Provides plant-based protein, iron, and calcium.";
                    item.inGameCost = 5;
                    break;

                // GLOW FOODS
                case "glow_cabbage":
                    if (string.IsNullOrEmpty(item.foodName)) item.foodName = "Cabbage";
                    item.foodGroup = FoodGroup.Glow;
                    item.isDistractor = false;
                    item.shortDescription = "A leafy green vegetable that provides vitamins and dietary fiber.";
                    item.keyNutrients = "• Vitamin C\n• Vitamin K\n• Dietary Fiber";
                    item.educationalBenefits = "Provides vitamin C, vitamin K, and fiber that help keep your body healthy.";
                    item.inGameCost = 4;
                    break;

                case "glow_carrot":
                    if (string.IsNullOrEmpty(item.foodName)) item.foodName = "Carrot";
                    item.foodGroup = FoodGroup.Glow;
                    item.isDistractor = false;
                    item.shortDescription = "A crunchy root vegetable rich in beta-carotene.";
                    item.keyNutrients = "• Beta-Carotene (Vitamin A)\n• Dietary Fiber\n• Vitamin K1";
                    item.educationalBenefits = "Provides beta-carotene, which the body converts into vitamin A.";
                    item.inGameCost = 4;
                    break;

                case "glow_banana":
                    if (string.IsNullOrEmpty(item.foodName)) item.foodName = "Banana";
                    item.foodGroup = FoodGroup.Glow;
                    item.isDistractor = false;
                    item.shortDescription = "A fruit that provides vitamins, potassium, and dietary fiber.";
                    item.keyNutrients = "• Potassium\n• Vitamin B6 & C\n• Dietary Fiber";
                    item.educationalBenefits = "Provides potassium, vitamin B6, and dietary fiber that help support normal body functions.";
                    item.inGameCost = 3;
                    break;

                case "glow_tomato":
                    if (string.IsNullOrEmpty(item.foodName)) item.foodName = "Tomato (Kamatis)";
                    item.foodGroup = FoodGroup.Glow;
                    item.isDistractor = false;
                    item.shortDescription = "A Glow food rich in vitamin C, potassium, and lycopene.";
                    item.keyNutrients = "• Lycopene\n• Vitamin C\n• Potassium";
                    item.educationalBenefits = "Provides vitamin C, potassium, and plant nutrients that help keep your body healthy.";
                    item.inGameCost = 4;
                    break;

                case "glow_eggplant":
                    if (string.IsNullOrEmpty(item.foodName)) item.foodName = "Eggplant (Talong)";
                    item.foodGroup = FoodGroup.Glow;
                    item.isDistractor = false;
                    item.shortDescription = "A popular vegetable that provides dietary fiber and minerals.";
                    item.keyNutrients = "• Dietary Fiber\n• Plant Nutrients\n• Manganese";
                    item.educationalBenefits = "Provides dietary fiber and minerals that help keep your body healthy.";
                    item.inGameCost = 5;
                    break;

                // JUNK FOODS / DISTRACTORS
                case "distractor_chips":
                    item.foodName = "Potato Chips";
                    item.isDistractor = true;
                    item.shortDescription = "A packaged potato snack made with cooking oil and salt.";
                    item.keyNutrients = "• Carbohydrates\n• Sodium\n• Fats";
                    item.educationalBenefits = "Contains fats and sodium; whole foods provide a wider variety of vitamins and minerals.";
                    item.inGameCost = 8;
                    break;

                case "distractor_soda":
                    item.foodName = "Soft Drink";
                    item.isDistractor = true;
                    item.shortDescription = "A carbonated beverage sweetened with added sugars.";
                    item.keyNutrients = "• Added Sugars\n• Calories\n• Water";
                    item.educationalBenefits = "Contains added sugars with minimal vitamins or minerals; water is recommended for daily hydration.";
                    item.inGameCost = 8;
                    break;

                case "distractor_chocolate":
                    item.foodName = "Chocolate Bar";
                    item.isDistractor = true;
                    item.shortDescription = "A sweet confectionery treat made with sugar and cocoa butter.";
                    item.keyNutrients = "• Sugars\n• Fats\n• Calories";
                    item.educationalBenefits = "Provides sweet flavor and calories; best enjoyed occasionally as an extra treat.";
                    item.inGameCost = 9;
                    break;

                case "distractor_fries":
                    item.foodName = "French Fries";
                    item.isDistractor = true;
                    item.shortDescription = "Fried potato strips prepared with cooking oil and salt.";
                    item.keyNutrients = "• Carbohydrates\n• Cooking Oils / Fats\n• Sodium";
                    item.educationalBenefits = "Fried foods contain extra oils and sodium; whole boiled or steamed root crops offer more vitamins.";
                    item.inGameCost = 9;
                    break;
            }
        }

        public List<FoodItem> GetAllFoods()
        {
            if (currentInventoryOrder == null || currentInventoryOrder.Count == 0)
            {
                currentInventoryOrder = new List<FoodItem>(foodItems);
            }
            return new List<FoodItem>(currentInventoryOrder);
        }

        public List<FoodItem> GetCoreFoods()
        {
            var result = new List<FoodItem>();
            foreach (var item in foodItems)
            {
                if (item != null && !item.isDistractor)
                {
                    result.Add(item);
                }
            }
            return result;
        }

        public List<FoodItem> GetDistractorFoods()
        {
            var result = new List<FoodItem>();
            foreach (var item in foodItems)
            {
                if (item != null && item.isDistractor)
                {
                    result.Add(item);
                }
            }
            return result;
        }

        public List<FoodItem> GetFoodsByGroup(FoodGroup group)
        {
            var result = new List<FoodItem>();
            foreach (var item in foodItems)
            {
                if (item != null && !item.isDistractor && item.foodGroup == group)
                {
                    result.Add(item);
                }
            }
            return result;
        }

        public FoodItem GetFoodById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (foodMap.TryGetValue(id, out var item))
            {
                return item;
            }
            return null;
        }

        public void RegisterFood(FoodItem item)
        {
            if (item != null && !foodItems.Contains(item))
            {
                foodItems.Add(item);
                foodMap[item.foodId] = item;
            }
        }
    }
}
