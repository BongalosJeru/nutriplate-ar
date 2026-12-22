using System;
using System.Collections.Generic;
using UnityEngine;
using NutriPlateAR.AR;

namespace NutriPlateAR.Food
{
    public class PlateManager : MonoBehaviour
    {
        private static PlateManager _instance;
        public static PlateManager Instance
        {
            get => _instance != null ? _instance : null;
            set => _instance = value;
        }

        [System.Serializable]
        public class FoodSlot
        {
            public string slotName;
            public FoodGroup allowedGroup;
            public Transform slotTransform;
            [HideInInspector] public FoodItem currentFood;
            [HideInInspector] public GameObject currentInstance;
            public bool isLocked;
        }

        [Header("Placement Slots (Relative to Game Mat Plate)")]
        [Tooltip("Six calibrated slots corresponding to Go, Grow, and Glow areas on the printed plate")]
        [SerializeField] private List<FoodSlot> slots = new List<FoodSlot>();

        [Header("Plate Root Transform")]
        [SerializeField] private Transform plateAnchor;

        [Header("Placed Food Items")]
        private List<FoodItem> currentFoods = new List<FoodItem>();

        public event Action OnPlateContentsChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (plateAnchor == null)
            {
                plateAnchor = this.transform;
            }

            // Remove any legacy test cylinder placeholder so printed plate remains unobstructed
            var testMarker = plateAnchor.Find("TestFoodIndicator");
            if (testMarker != null)
            {
                Destroy(testMarker.gameObject);
            }

            SetupDefaultSlotsIfMissing();
        }

        private void Start()
        {
            if (ARManager.Instance != null)
            {
                ARManager.Instance.OnTargetFound += HandleTargetFound;
                ARManager.Instance.OnTargetLost += HandleTargetLost;
                SetFoodInstancesVisible(ARManager.Instance.IsTargetTracked);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            if (ARManager.Instance != null)
            {
                ARManager.Instance.OnTargetFound -= HandleTargetFound;
                ARManager.Instance.OnTargetLost -= HandleTargetLost;
            }
        }

        private void HandleTargetFound()
        {
            SetFoodInstancesVisible(true);
        }

        private void HandleTargetLost()
        {
            SetFoodInstancesVisible(false);
        }

        public void SetFoodInstancesVisible(bool visible)
        {
            if (slots == null) return;
            foreach (var slot in slots)
            {
                if (slot.currentInstance != null)
                {
                    slot.currentInstance.SetActive(visible);
                }
            }
        }

        private void SetupDefaultSlotsIfMissing()
        {
            if (slots == null || slots.Count == 0)
            {
                slots = new List<FoodSlot>();

                // Create Go slots (left side of plate, x < 0)
                var go1 = GetOrCreateSlotTransform("Slot_Go_1", new Vector3(-0.046f, 0.005f, 0.030f));
                slots.Add(new FoodSlot { slotName = "Slot_Go_1", allowedGroup = FoodGroup.Go, slotTransform = go1 });

                var go2 = GetOrCreateSlotTransform("Slot_Go_2", new Vector3(-0.046f, 0.005f, -0.030f));
                slots.Add(new FoodSlot { slotName = "Slot_Go_2", allowedGroup = FoodGroup.Go, slotTransform = go2 });

                // Create Grow slots (top-right side of plate, x > 0, z > 0)
                var grow1 = GetOrCreateSlotTransform("Slot_Grow_1", new Vector3(0.022f, 0.005f, 0.048f));
                slots.Add(new FoodSlot { slotName = "Slot_Grow_1", allowedGroup = FoodGroup.Grow, slotTransform = grow1 });

                var grow2 = GetOrCreateSlotTransform("Slot_Grow_2", new Vector3(0.050f, 0.005f, 0.020f));
                slots.Add(new FoodSlot { slotName = "Slot_Grow_2", allowedGroup = FoodGroup.Grow, slotTransform = grow2 });

                // Create Glow slots (bottom-right side of plate, x > 0, z < 0)
                var glow1 = GetOrCreateSlotTransform("Slot_Glow_1", new Vector3(0.050f, 0.005f, -0.020f));
                slots.Add(new FoodSlot { slotName = "Slot_Glow_1", allowedGroup = FoodGroup.Glow, slotTransform = glow1 });

                var glow2 = GetOrCreateSlotTransform("Slot_Glow_2", new Vector3(0.022f, 0.005f, -0.048f));
                slots.Add(new FoodSlot { slotName = "Slot_Glow_2", allowedGroup = FoodGroup.Glow, slotTransform = glow2 });
            }
        }

        private Transform GetOrCreateSlotTransform(string name, Vector3 defaultLocalPos)
        {
            var child = plateAnchor.Find(name);
            if (child == null)
            {
                var go = new GameObject(name);
                go.transform.SetParent(plateAnchor, false);
                go.transform.localPosition = defaultLocalPos;
                return go.transform;
            }
            return child;
        }

        public void Initialize()
        {
            if (this == null) return;
            _instance = this;
            if (plateAnchor == null) plateAnchor = this.transform;
            SetupDefaultSlotsIfMissing();
        }

        public bool AddFood(FoodItem food, bool isLocked = false)
        {
            if (food == null) return false;
            Initialize();

            // Check if already on plate
            if (currentFoods.Contains(food))
            {
                Debug.Log($"[PlateManager] {food.foodName} is already on the plate.");
                return false;
            }

            // Plate capacity is 6 slots
            if (currentFoods.Count >= 6)
            {
                Debug.LogWarning("[PlateManager] Plate is full (maximum 6 foods). Remove a food first.");
                return false;
            }

            // STRICT AR MAT DETECTION GUARD:
            // Food cannot be placed if the Game Mat is not actively detected
            if (ARManager.Instance != null && !ARManager.Instance.IsTargetTracked && !isLocked)
            {
                Debug.LogWarning("[PlateManager] Cannot place food: AR Game Mat is not detected.");
                return false;
            }

            // 1. Try to find an EMPTY slot corresponding to this food's group (regular foods only)
            FoodSlot targetSlot = null;
            if (!food.isDistractor)
            {
                foreach (var slot in slots)
                {
                    if (slot.allowedGroup == food.foodGroup && slot.currentFood == null)
                    {
                        targetSlot = slot;
                        break;
                    }
                }
            }

            // 2. If no empty slot in matching group (or food is distractor/junk), find ANY empty slot on the plate
            if (targetSlot == null)
            {
                foreach (var slot in slots)
                {
                    if (slot.currentFood == null)
                    {
                        targetSlot = slot;
                        break;
                    }
                }
            }

            // 3. Fallback: if all slots are occupied, replace the first unlocked slot of this group (regular foods only)
            if (targetSlot == null && !food.isDistractor)
            {
                foreach (var slot in slots)
                {
                    if (slot.allowedGroup == food.foodGroup && !slot.isLocked)
                    {
                        targetSlot = slot;
                        break;
                    }
                }
            }

            // 4. Fallback: replace any unlocked occupied slot on the plate
            if (targetSlot == null)
            {
                foreach (var slot in slots)
                {
                    if (!slot.isLocked)
                    {
                        targetSlot = slot;
                        break;
                    }
                }
            }

            if (targetSlot == null)
            {
                Debug.LogWarning("[PlateManager] No available unlocked slot on the plate!");
                return false;
            }

            // If replacing an existing food in this slot, clean it up
            if (targetSlot.currentFood != null)
            {
                RemoveFoodFromSlot(targetSlot);
            }

            // Assign food to slot
            targetSlot.currentFood = food;
            targetSlot.isLocked = isLocked;
            currentFoods.Add(food);

            // Instantiate 3D Model
            if (food.modelPrefab != null)
            {
                GameObject instance = Instantiate(food.modelPrefab, targetSlot.slotTransform);
                instance.name = food.foodName + "_Instance";
                instance.transform.localPosition = new Vector3(0, food.heightOffset, 0);
                instance.transform.localRotation = Quaternion.Euler(food.localRotationOffset);
                instance.transform.localScale = food.localScale;
                targetSlot.currentInstance = instance;
            }
            else
            {
                // Fallback primitive marker if prefab not yet assigned
                GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                marker.name = food.foodName + "_Placeholder";
                marker.transform.SetParent(targetSlot.slotTransform, false);
                marker.transform.localScale = Vector3.one * 0.03f;
                Color col = food.foodGroup == FoodGroup.Go ? new Color(0.95f, 0.75f, 0.2f) :
                            food.foodGroup == FoodGroup.Grow ? new Color(0.9f, 0.3f, 0.25f) :
                            new Color(0.3f, 0.8f, 0.35f);
                var rend = marker.GetComponent<Renderer>();
                if (rend != null) rend.material.color = col;
                targetSlot.currentInstance = marker;
            }

            bool isTracked = ARManager.Instance == null || ARManager.Instance.IsTargetTracked;
            if (targetSlot.currentInstance != null)
            {
                targetSlot.currentInstance.SetActive(isTracked);
            }

            // Dynamically rebalance positions and clearances across all placed foods
            RebalancePlateLayout();

            Debug.Log($"[PlateManager] Placed {food.foodName} in {food.foodGroup} slot (Locked={isLocked}, Total Foods={currentFoods.Count}).");
            OnPlateContentsChanged?.Invoke();
            return true;
        }

        public bool IsFoodLocked(FoodItem food)
        {
            if (food == null) return false;
            foreach (var slot in slots)
            {
                if (slot.currentFood == food && slot.isLocked)
                {
                    return true;
                }
            }
            return false;
        }

        public bool RemoveFood(FoodItem food)
        {
            if (food == null || !currentFoods.Contains(food)) return false;

            foreach (var slot in slots)
            {
                if (slot.currentFood == food)
                {
                    if (slot.isLocked)
                    {
                        Debug.LogWarning($"[PlateManager] Food '{food.foodName}' is LOCKED and cannot be removed!");
                        return false;
                    }
                    RemoveFoodFromSlot(slot);
                    break;
                }
            }

            // Immediately rebalance the remaining placed foods
            RebalancePlateLayout();

            OnPlateContentsChanged?.Invoke();
            return true;
        }

        private void RemoveFoodFromSlot(FoodSlot slot)
        {
            if (slot.currentFood != null)
            {
                string removedName = slot.currentFood.foodName;
                currentFoods.Remove(slot.currentFood);
                slot.currentFood = null;
                slot.isLocked = false;
                Debug.Log($"[PlateManager] Removed {removedName} from {slot.allowedGroup} slot. Slot is now free.");
            }

            if (slot.currentInstance != null)
            {
                Destroy(slot.currentInstance);
                slot.currentInstance = null;
            }
        }

        public void ClearPlate(bool clearLocked = false)
        {
            Initialize();
            var foodsToRemove = new List<FoodItem>(currentFoods);
            foreach (var food in foodsToRemove)
            {
                foreach (var slot in slots)
                {
                    if (slot.currentFood == food)
                    {
                        if (clearLocked || !slot.isLocked)
                        {
                            RemoveFoodFromSlot(slot);
                        }
                        break;
                    }
                }
            }

            RebalancePlateLayout();
            OnPlateContentsChanged?.Invoke();
        }

        /// <summary>
        /// Adaptively calculates distinct, non-overlapping positions for every placed food model on the printed plate.
        /// Preserves model rotation corrections, vertical offsets, and respects DOST-FNRI plate sectors.
        /// </summary>
        public void RebalancePlateLayout()
        {
            if (slots == null || slots.Count == 0) return;

            // Gather currently placed items by food group and distractors
            var goSlots = new List<FoodSlot>();
            var growSlots = new List<FoodSlot>();
            var glowSlots = new List<FoodSlot>();
            var distractorSlots = new List<FoodSlot>();

            foreach (var slot in slots)
            {
                if (slot.currentFood != null)
                {
                    if (slot.currentFood.isDistractor)
                    {
                        distractorSlots.Add(slot);
                    }
                    else
                    {
                        switch (slot.currentFood.foodGroup)
                        {
                            case FoodGroup.Go: goSlots.Add(slot); break;
                            case FoodGroup.Grow: growSlots.Add(slot); break;
                            case FoodGroup.Glow: glowSlots.Add(slot); break;
                        }
                    }
                }
            }

            int totalPlaced = currentFoods.Count;
            // Dynamic scale adjustment only for 5 or 6 items to ensure zero overlap while preserving model proportions
            float scaleMultiplier = totalPlaced >= 6 ? 0.80f : (totalPlaced == 5 ? 0.88f : 1.0f);

            // 1. Position Go foods (Left side, x < 0)
            PositionFoodGroupSlots(goSlots, GetGoPositions(goSlots.Count), scaleMultiplier);

            // 2. Position Grow foods (Top-right quadrant, x > 0, z > 0)
            PositionFoodGroupSlots(growSlots, GetGrowPositions(growSlots.Count), scaleMultiplier);

            // 3. Position Glow foods (Bottom-right quadrant, x > 0, z < 0)
            PositionFoodGroupSlots(glowSlots, GetGlowPositions(glowSlots.Count), scaleMultiplier);

            // 4. Position Distractor/Junk foods in open areas on the plate (R <= 0.050m)
            PositionFoodGroupSlots(distractorSlots, GetDistractorPositions(distractorSlots.Count), scaleMultiplier);
        }

        private Vector3[] GetDistractorPositions(int count)
        {
            return new Vector3[]
            {
                new Vector3(0.000f, 0.005f, 0.045f),
                new Vector3(0.000f, 0.005f, -0.045f),
                new Vector3(-0.018f, 0.005f, 0.000f),
                new Vector3(0.035f, 0.005f, 0.000f)
            };
        }

        private void PositionFoodGroupSlots(List<FoodSlot> groupSlots, Vector3[] targetPositions, float scaleMultiplier)
        {
            for (int i = 0; i < groupSlots.Count; i++)
            {
                var slot = groupSlots[i];
                if (slot.slotTransform == null) continue;

                Vector3 targetPos = (i < targetPositions.Length) ? targetPositions[i] : targetPositions[targetPositions.Length - 1];
                slot.slotTransform.localPosition = targetPos;

                if (slot.currentInstance != null && slot.currentFood != null)
                {
                    slot.currentInstance.transform.localPosition = new Vector3(0, slot.currentFood.heightOffset, 0);
                    slot.currentInstance.transform.localRotation = Quaternion.Euler(slot.currentFood.localRotationOffset);
                    slot.currentInstance.transform.localScale = slot.currentFood.localScale * scaleMultiplier;
                }
            }
        }

        private Vector3[] GetGoPositions(int count)
        {
            if (count <= 1)
            {
                // Single Go food: Centered in left energy area
                return new Vector3[] { new Vector3(-0.045f, 0.005f, 0.000f) };
            }
            if (count == 2)
            {
                // 2 Go foods (e.g. Rice + Corn or Rice + Kamote): 6cm vertical clearance prevents any overlap with large rice bowl
                return new Vector3[]
                {
                    new Vector3(-0.046f, 0.005f, 0.030f),
                    new Vector3(-0.046f, 0.005f, -0.030f)
                };
            }
            // 3 or more Go foods: Spread across Go semicircle
            return new Vector3[]
            {
                new Vector3(-0.044f, 0.005f, 0.036f),
                new Vector3(-0.052f, 0.005f, 0.000f),
                new Vector3(-0.044f, 0.005f, -0.036f)
            };
        }

        private Vector3[] GetGrowPositions(int count)
        {
            if (count <= 1)
            {
                // Single Grow food: Centered in top-right body-building quadrant
                return new Vector3[] { new Vector3(0.038f, 0.005f, 0.036f) };
            }
            if (count == 2)
            {
                // 2 Grow foods: Staggered along quadrant arc (4cm clearance)
                return new Vector3[]
                {
                    new Vector3(0.022f, 0.005f, 0.048f),
                    new Vector3(0.050f, 0.005f, 0.020f)
                };
            }
            // 3 or more Grow foods
            return new Vector3[]
            {
                new Vector3(0.016f, 0.005f, 0.052f),
                new Vector3(0.038f, 0.005f, 0.036f),
                new Vector3(0.054f, 0.005f, 0.014f)
            };
        }

        private Vector3[] GetGlowPositions(int count)
        {
            if (count <= 1)
            {
                // Single Glow food: Centered in bottom-right body-regulating quadrant
                return new Vector3[] { new Vector3(0.038f, 0.005f, -0.036f) };
            }
            if (count == 2)
            {
                // 2 Glow foods: Staggered along quadrant arc (4cm clearance)
                return new Vector3[]
                {
                    new Vector3(0.050f, 0.005f, -0.020f),
                    new Vector3(0.022f, 0.005f, -0.048f)
                };
            }
            // 3 or more Glow foods
            return new Vector3[]
            {
                new Vector3(0.054f, 0.005f, -0.014f),
                new Vector3(0.038f, 0.005f, -0.036f),
                new Vector3(0.016f, 0.005f, -0.052f)
            };
        }

        public List<FoodItem> GetCurrentFoods()
        {
            Initialize();
            return new List<FoodItem>(currentFoods);
        }

        public bool HasFood(FoodItem item)
        {
            return currentFoods.Contains(item);
        }

        public int GetTotalCost()
        {
            int total = 0;
            foreach (var food in currentFoods)
            {
                total += food.inGameCost;
            }
            return total;
        }

        public HashSet<FoodGroup> GetRepresentedGroups()
        {
            var groups = new HashSet<FoodGroup>();
            foreach (var food in currentFoods)
            {
                groups.Add(food.foodGroup);
            }
            return groups;
        }

        public bool HasGroup(FoodGroup group)
        {
            foreach (var food in currentFoods)
            {
                if (food.foodGroup == group) return true;
            }
            return false;
        }
    }
}
