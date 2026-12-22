using UnityEngine;

namespace NutriPlateAR.Food
{
    public enum FoodGroup
    {
        Go,
        Grow,
        Glow
    }

    [CreateAssetMenu(fileName = "NewFoodItem", menuName = "NutriPlateAR/Food Item")]
    public class FoodItem : ScriptableObject
    {
        [Header("Food Identity")]
        public string foodId;
        public string foodName;
        public FoodGroup foodGroup;
        [TextArea(2, 4)]
        public string educationalDescription;
        public Sprite icon;

        [Header("Educational Information (Right-Side Info Panel)")]
        [TextArea(2, 3)]
        public string shortDescription;
        [TextArea(2, 5)]
        public string keyNutrients;
        [TextArea(2, 5)]
        public string educationalBenefits;

        [Header("Distractor Setup")]
        [Tooltip("If true, this item is a distractor and cannot be placed on the plate or classified as Go/Grow/Glow")]
        public bool isDistractor = false;

        [Header("3D Model Setup")]
        public GameObject modelPrefab;
        public Vector3 localScale = Vector3.one;
        public Vector3 localRotationOffset = Vector3.zero;
        public float heightOffset = 0f;

        [Header("Gameplay (Mission 3 Budget)")]
        [Tooltip("Fictional in-game cost for Mission 3 challenge")]
        public int inGameCost = 15;

        public string GetDescription()
        {
            if (!string.IsNullOrEmpty(shortDescription)) return shortDescription;
            if (!string.IsNullOrEmpty(educationalDescription)) return educationalDescription;
            return $"{foodName} is an important food option in the meal planning inventory.";
        }

        public string GetKeyNutrients()
        {
            if (!string.IsNullOrEmpty(keyNutrients)) return keyNutrients;
            return "• Essential vitamins\n• Minerals\n• Dietary nutrients";
        }

        public string GetEducationalBenefits()
        {
            if (!string.IsNullOrEmpty(educationalBenefits)) return educationalBenefits;
            return $"{foodName} provides nutrients that support normal body functions.";
        }
    }
}
