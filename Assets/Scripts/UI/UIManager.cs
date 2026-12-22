using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using NutriPlateAR.AR;
using NutriPlateAR.Core;
using NutriPlateAR.Food;
using NutriPlateAR.Missions;
using NutriPlateAR.Recipes;
using NutriPlateAR.Scoring;

namespace NutriPlateAR.UI
{
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        [Header("UI Canvas")]
        [SerializeField] private Canvas mainCanvas;

        [Header("Panels")]
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject scanningPanel;
        [SerializeField] private GameObject gameplayPanel;
        [SerializeField] private GameObject missionResultsPanel;
        [SerializeField] private GameObject finalResultsPanel;
        [SerializeField] private GameObject instructionsModal;
        [SerializeField] private GameObject classificationModal;

        [Header("Scanning Screen Elements")]
        [SerializeField] private TextMeshProUGUI scanningStatusText;

        [Header("Gameplay Screen Elements")]
        [SerializeField] private TextMeshProUGUI missionTitleText;
        [SerializeField] private TextMeshProUGUI missionInstructionsText;
        [SerializeField] private TextMeshProUGUI scoreText;
        [SerializeField] private TextMeshProUGUI budgetText;
        [SerializeField] private GameObject budgetBadgeObj;
        [SerializeField] private GameObject recipeHudContainer;
        [SerializeField] private TextMeshProUGUI recipeTitleText;
        [SerializeField] private TextMeshProUGUI recipeDescText;
        [SerializeField] private TextMeshProUGUI recipeChecklistText;
        [SerializeField] private Button checklistToggleBtn;
        [SerializeField] private TextMeshProUGUI checklistToggleBtnText;
        [SerializeField] private Button hintBtn;
        [SerializeField] private TextMeshProUGUI hintBtnText;
        [SerializeField] private Transform foodButtonsContainer;
        [SerializeField] private Transform plateItemsContainer;

        [Header("Unified Bottom Inventory Drawer")]
        [SerializeField] private RectTransform inventoryDrawerRect;
        [SerializeField] private TextMeshProUGUI drawerHandleText;
        [SerializeField] private Scrollbar inventoryScrollbar;
        [SerializeField] private ScrollRect inventoryScrollRect;
        [SerializeField] private GameObject inventoryScrollViewport;
        private bool isDrawerExpanded = true;
        private const float DRAWER_EXPANDED_HEIGHT = 240f;
        private const float DRAWER_COLLAPSED_HEIGHT = 58f;

        [Header("Toast Notification")]
        [SerializeField] private GameObject toastBannerObj;
        [SerializeField] private TextMeshProUGUI toastText;

        [Header("AR Tracking Warning Banner")]
        [SerializeField] private GameObject trackingWarningBanner;

        [Header("Classification Modal Elements")]
        [SerializeField] private TextMeshProUGUI classFoodTitleText;
        [SerializeField] private TextMeshProUGUI classQuestionText;
        [SerializeField] private TextMeshProUGUI classFeedbackText;
        private FoodItem pendingClassificationFood;

        [Header("Results Screen Elements")]
        [SerializeField] private TextMeshProUGUI resultHeaderStatusText;
        [SerializeField] private TextMeshProUGUI resultStarsText;
        [SerializeField] private TextMeshProUGUI resultScoreText;
        [SerializeField] private TextMeshProUGUI resultFeedbackText;
        [SerializeField] private Button nextMissionBtn;
        [SerializeField] private Button retryResultsBtn;
        [SerializeField] private Button mainMenuResultsBtn;
        [SerializeField] private Button tryAnotherResultsBtn;
        [SerializeField] private GameObject retryBtnObj;
        [SerializeField] private GameObject tryAnotherBtnObj;

        [Header("Recipe Swapped Modal")]
        [SerializeField] private GameObject recipeSwappedModal;
        [SerializeField] private TextMeshProUGUI recipeSwappedDishNameText;

        [Header("Right-Side Food Information Panel")]
        [SerializeField] private GameObject foodInfoPanel;
        [SerializeField] private Image foodInfoIconImage;
        [SerializeField] private TextMeshProUGUI foodInfoNameText;
        [SerializeField] private TextMeshProUGUI foodInfoGroupBadgeText;
        [SerializeField] private Image foodInfoGroupBadgeBg;
        [SerializeField] private TextMeshProUGUI foodInfoDescText;
        [SerializeField] private TextMeshProUGUI foodInfoNutrientsText;
        [SerializeField] private TextMeshProUGUI foodInfoBenefitsText;
        [SerializeField] private Button foodInfoCloseBtn;

        [Header("Final Results Screen Elements")]
        [SerializeField] private TextMeshProUGUI finalScoreText;
        [SerializeField] private TextMeshProUGUI finalStarsText;
        [SerializeField] private TextMeshProUGUI finalCompletedMissionsText;
        [SerializeField] private TextMeshProUGUI finalStatsText;
        [SerializeField] private TextMeshProUGUI finalSummaryText;

        [Header("Main Menu Elements")]
        [SerializeField] private Transform missionListContainer;
        [SerializeField] private Button primaryPlayBtn;
        [SerializeField] private TextMeshProUGUI primaryPlayBtnText;

        private bool isRecipeChecklistVisible = false;
        private TMP_FontAsset uiTMPFont;

        [SerializeField] private Image classFoodIconImage;
        private Image[] resultStarImages;
        private Image drawerHandleIconImage;

        private static Dictionary<string, Sprite> cachedSprites = new Dictionary<string, Sprite>();
        private static Dictionary<string, Sprite> cachedUISprites = new Dictionary<string, Sprite>();

        public static Sprite GetUISprite(string iconName)
        {
            if (string.IsNullOrEmpty(iconName)) return null;
            if (cachedUISprites.TryGetValue(iconName, out var cached) && cached != null)
            {
                return cached;
            }

            // 1. Try Resources.Load<Sprite>("UIIcons/...")
            var resSprite = Resources.Load<Sprite>($"UIIcons/{iconName}");
            if (resSprite != null)
            {
                cachedUISprites[iconName] = resSprite;
                return resSprite;
            }

            // 2. Try loading from disk in Assets/Resources/UIIcons
            string iconPath = System.IO.Path.Combine(Application.dataPath, "Resources", "UIIcons", iconName + ".png");
            if (System.IO.File.Exists(iconPath))
            {
                try
                {
                    byte[] bytes = System.IO.File.ReadAllBytes(iconPath);
                    var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    if (tex.LoadImage(bytes))
                    {
                        var s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                        s.name = iconName;
                        cachedUISprites[iconName] = s;
                        return s;
                    }
                }
                catch { }
            }

            return null;
        }

        public static Sprite GetFoodSprite(FoodItem food)
        {
            if (food == null) return null;
            if (food.icon != null) return food.icon;

            string id = food.foodId;
            if (cachedSprites.TryGetValue(id, out var cached) && cached != null)
            {
                return cached;
            }

            string iconName = GetIconNameForFood(id);
            // 1. Try Resources.Load<Sprite>("FoodIcons/...")
            var resSprite = Resources.Load<Sprite>($"FoodIcons/{iconName}");
            if (resSprite != null)
            {
                cachedSprites[id] = resSprite;
                return resSprite;
            }

            // 2. Try loading from disk in Assets/Materials
            string matPath = System.IO.Path.Combine(Application.dataPath, "Materials", iconName + ".png");
            if (System.IO.File.Exists(matPath))
            {
                try
                {
                    byte[] bytes = System.IO.File.ReadAllBytes(matPath);
                    var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    if (tex.LoadImage(bytes))
                    {
                        var s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
                        s.name = iconName;
                        cachedSprites[id] = s;
                        return s;
                    }
                }
                catch { }
            }

            return null;
        }

        public static string GetIconNameForFood(string foodId)
        {
            switch (foodId)
            {
                case "go_rice": return "rice-bowl";
                case "go_corn": return "corn";
                case "go_potato": return "sweet-potato";
                case "grow_fish": return "fish";
                case "grow_chicken": return "roast-chicken";
                case "grow_egg": return "boiled-egg";
                case "grow_tofu": return "tofu";
                case "glow_cabbage": return "cabbage";
                case "glow_carrot": return "carrot";
                case "glow_banana": return "banana";
                case "glow_tomato": return "tomato";
                case "glow_eggplant": return "eggplant";
                case "distractor_chips": return "potato-chips";
                case "distractor_soda": return "soft-drink";
                case "distractor_chocolate": return "chocolate-bar";
                case "distractor_fries": return "french-fries";
                default: return "rice-bowl";
            }
        }

        public static string GetFoodEmoji(string foodId)
        {
            return ""; // Clean string fallback; actual sprite icons are used for visual rendering
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            // Configure mobile screen orientation: Lock to Landscape (auto-rotate between LandscapeLeft and LandscapeRight)
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.AutoRotation;

            // Keep screen awake during mobile AR gameplay
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            EnsureEventSystem();

            // Load Electronic Highway Sign SDF font asset from Resources for the preferred gamey arcade aesthetic
            uiTMPFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/Electronic Highway Sign SDF");
            if (uiTMPFont == null)
            {
                uiTMPFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            }

            BuildUIHierarchyIfMissing();
        }

        private void EnsureEventSystem()
        {
            var existing = UnityEngine.Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>();
            if (existing == null)
            {
                var esObj = new GameObject("EventSystem");
                existing = esObj.AddComponent<UnityEngine.EventSystems.EventSystem>();
                esObj.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
                Debug.Log("[UIManager] Created runtime EventSystem with StandaloneInputModule.");
            }
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;
            }

            if (ARManager.Instance != null)
            {
                ARManager.Instance.OnTrackingStatusMessageChanged += UpdateTrackingStatusText;
                ARManager.Instance.OnTargetFound += HandleTargetFound;
                ARManager.Instance.OnTargetLost += HandleTargetLost;
            }

            if (PlateManager.Instance != null)
            {
                PlateManager.Instance.OnPlateContentsChanged += RefreshGameplayPlateDisplay;
                PlateManager.Instance.OnPlateContentsChanged += RefreshInventoryDrawer;
            }

            if (MissionManager.Instance != null)
            {
                MissionManager.Instance.OnMissionStarted += HandleMissionStarted;
            }

            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.OnScoreChanged += UpdateScoreDisplay;
            }

            if (RecipeManager.Instance != null)
            {
                RecipeManager.Instance.OnRecipeChanged += HandleRecipeChanged;
            }

            ShowPanel(mainMenuPanel);
            RefreshMainMenu();
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
            }

            if (ARManager.Instance != null)
            {
                ARManager.Instance.OnTrackingStatusMessageChanged -= UpdateTrackingStatusText;
                ARManager.Instance.OnTargetFound -= HandleTargetFound;
                ARManager.Instance.OnTargetLost -= HandleTargetLost;
            }

            if (PlateManager.Instance != null)
            {
                PlateManager.Instance.OnPlateContentsChanged -= RefreshGameplayPlateDisplay;
                PlateManager.Instance.OnPlateContentsChanged -= RefreshInventoryDrawer;
            }

            if (MissionManager.Instance != null)
            {
                MissionManager.Instance.OnMissionStarted -= HandleMissionStarted;
            }

            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.OnScoreChanged -= UpdateScoreDisplay;
            }

            if (RecipeManager.Instance != null)
            {
                RecipeManager.Instance.OnRecipeChanged -= HandleRecipeChanged;
            }
        }

        private void HandleRecipeChanged(FilipinoRecipe recipe)
        {
            UpdateRecipeHudDisplay();
            UpdateBudgetDisplay();
        }

        private void HandleTargetFound()
        {
            if (trackingWarningBanner != null)
            {
                trackingWarningBanner.SetActive(false);
            }
            UpdateDrawerVisual();
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Gameplay)
            {
                ShowToast("Game Mat Detected! Plate is ready.");
            }
        }

        private void HandleTargetLost()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Gameplay)
            {
                if (trackingWarningBanner != null)
                {
                    trackingWarningBanner.SetActive(true);
                }
                UpdateDrawerVisual();
                ShowToast("Plate lost! Point your camera at the Game Mat.");
            }
        }

        private void HandleGameStateChanged(GameState state)
        {
            HideAllPanels();
            switch (state)
            {
                case GameState.MainMenu:
                    ShowPanel(mainMenuPanel);
                    RefreshMainMenu();
                    break;
                case GameState.Scanning:
                    ShowPanel(scanningPanel);
                    UpdateTrackingStatusText(ARManager.MSG_SCANNING);
                    break;
                case GameState.Gameplay:
                    ShowPanel(gameplayPanel);
                    isDrawerExpanded = true;
                    UpdateDrawerVisual();
                    RefreshMissionDisplay();
                    RefreshInventoryDrawer();
                    RefreshGameplayPlateDisplay();
                    if (trackingWarningBanner != null)
                    {
                        trackingWarningBanner.SetActive(ARManager.Instance != null && !ARManager.Instance.IsTargetTracked);
                    }
                    break;
                case GameState.MissionResult:
                    ShowPanel(missionResultsPanel);
                    break;
                case GameState.FinalResults:
                    ShowPanel(finalResultsPanel);
                    break;
            }
        }

        private void HandleMissionStarted(MissionType mission)
        {
            isRecipeChecklistVisible = false;
            HideFoodInfo();
            FoodManager.Instance?.ShuffleInventoryOrder();
            RefreshMissionDisplay();
            RefreshInventoryDrawer();
            RefreshGameplayPlateDisplay();
        }

        private void HideAllPanels()
        {
            if (mainMenuPanel) mainMenuPanel.SetActive(false);
            if (scanningPanel) scanningPanel.SetActive(false);
            if (gameplayPanel) gameplayPanel.SetActive(false);
            if (missionResultsPanel) missionResultsPanel.SetActive(false);
            if (finalResultsPanel) finalResultsPanel.SetActive(false);
            if (instructionsModal) instructionsModal.SetActive(false);
            if (classificationModal) classificationModal.SetActive(false);
            if (recipeSwappedModal) recipeSwappedModal.SetActive(false);
            if (foodInfoPanel) foodInfoPanel.SetActive(false);
            if (toastBannerObj) toastBannerObj.SetActive(false);
            if (trackingWarningBanner) trackingWarningBanner.SetActive(false);
        }

        private void ShowPanel(GameObject panel)
        {
            if (panel != null) panel.SetActive(true);
        }

        public void UpdateTrackingStatusText(string msg)
        {
            if (scanningStatusText != null)
            {
                scanningStatusText.text = msg;
            }
        }

        public void RefreshMissionDisplay()
        {
            if (MissionManager.Instance == null) return;

            var mission = MissionManager.Instance.CurrentMission;
            if (missionTitleText != null)
            {
                missionTitleText.text = MissionManager.Instance.GetMissionTitle(mission);
            }

            if (missionInstructionsText != null)
            {
                string baseInstructions = MissionManager.Instance.GetMissionInstructions(mission);
                if (mission == MissionType.Mission2_MissingGroup && MissionManager.Instance.CurrentHintLevel > 0)
                {
                    string latestHint = MissionManager.Instance.GetLatestHint();
                    baseInstructions += $"\n<color=#FFDE59><b>HINT {MissionManager.Instance.CurrentHintLevel}/3:</b> {latestHint}</color>";
                }
                missionInstructionsText.text = baseInstructions;
            }

            bool isMission3 = mission == MissionType.Mission3_BudgetChallenge;
            bool isMission2 = mission == MissionType.Mission2_MissingGroup;

            if (budgetBadgeObj != null)
            {
                budgetBadgeObj.SetActive(isMission3);
            }

            if (hintBtn != null)
            {
                hintBtn.gameObject.SetActive(isMission2);
                UpdateHintButtonDisplay();
            }

            if (recipeHudContainer != null)
            {
                recipeHudContainer.SetActive(isMission3);
                UpdateRecipeHudDisplay();
            }

            UpdateBudgetDisplay();

            if (scoreText != null && ScoreManager.Instance != null)
            {
                scoreText.text = $"SCORE: {ScoreManager.Instance.CurrentSessionScore} PTS";
            }
        }

        private void UpdateHintButtonDisplay()
        {
            if (hintBtnText == null || MissionManager.Instance == null) return;

            int currentLevel = MissionManager.Instance.CurrentHintLevel;
            if (currentLevel == 0)
            {
                hintBtnText.text = "NEED A HINT? (1/3)";
            }
            else if (currentLevel == 1)
            {
                hintBtnText.text = "NEED A HINT? (2/3)";
            }
            else if (currentLevel == 2)
            {
                hintBtnText.text = "NEED A HINT? (3/3)";
            }
            else
            {
                hintBtnText.text = "ALL HINTS REVEALED";
            }
        }

        public void HandleRevealHintClicked()
        {
            if (MissionManager.Instance == null) return;
            if (MissionManager.Instance.HasMoreHints)
            {
                MissionManager.Instance.RevealNextHint();
                RefreshMissionDisplay();
                UpdateHintButtonDisplay();
                string latest = MissionManager.Instance.GetLatestHint();
                ShowToast($"Hint {MissionManager.Instance.CurrentHintLevel}/3: {latest}");
            }
            else
            {
                ShowToast("All 3 detective hints are already revealed.");
            }
        }

        public void UpdateRecipeHudDisplay()
        {
            if (RecipeManager.Instance == null) return;

            var recipe = RecipeManager.Instance.CurrentRecipe;
            if (recipe == null) return;

            if (recipeTitleText != null)
            {
                recipeTitleText.text = $"Recipe: {recipe.recipeName}";
            }

            if (checklistToggleBtnText != null)
            {
                checklistToggleBtnText.text = isRecipeChecklistVisible ? "HIDE INGREDIENTS" : "SHOW INGREDIENTS";
            }

            if (recipeDescText != null)
            {
                recipeDescText.gameObject.SetActive(!isRecipeChecklistVisible);
                recipeDescText.text = $"\"{recipe.description}\"";
            }

            if (recipeChecklistText != null)
            {
                recipeChecklistText.gameObject.SetActive(isRecipeChecklistVisible);
                if (isRecipeChecklistVisible)
                {
                    var currentFoods = PlateManager.Instance != null ? PlateManager.Instance.GetCurrentFoods() : new List<FoodItem>();
                    var placedIds = new HashSet<string>();
                    foreach (var f in currentFoods) if (f != null) placedIds.Add(f.foodId);

                    var items = new List<string>();
                    foreach (var reqId in recipe.requiredFoodIds)
                    {
                        var food = FoodManager.Instance?.GetFoodById(reqId);
                        string name = food != null ? food.foodName : reqId;
                        bool hasIt = placedIds.Contains(reqId);
                        items.Add(hasIt ? $"<color=#50FF70>{name} (OK)</color>" : $"<color=#FFA070>{name} (need)</color>");
                    }
                    recipeChecklistText.text = $"Checklist:  {string.Join("   •   ", items)}";
                }
            }
        }

        public void HandleToggleChecklistClicked()
        {
            isRecipeChecklistVisible = !isRecipeChecklistVisible;
            UpdateRecipeHudDisplay();
        }

        #region Unified Pull-Up Inventory Drawer
        public void ToggleDrawer()
        {
            isDrawerExpanded = !isDrawerExpanded;
            UpdateDrawerVisual();
        }

        public void ExpandDrawer()
        {
            isDrawerExpanded = true;
            UpdateDrawerVisual();
        }

        public void CollapseDrawer()
        {
            isDrawerExpanded = false;
            UpdateDrawerVisual();
        }

        private void UpdateDrawerVisual()
        {
            if (inventoryDrawerRect != null)
            {
                float targetH = isDrawerExpanded ? DRAWER_EXPANDED_HEIGHT : DRAWER_COLLAPSED_HEIGHT;
                inventoryDrawerRect.sizeDelta = new Vector2(1100, targetH);
            }

            if (drawerHandleText != null)
            {
                int count = FoodManager.Instance != null ? FoodManager.Instance.GetAllFoods().Count : 16;
                bool isTracked = ARManager.Instance != null && ARManager.Instance.IsTargetTracked;
                if (!isTracked)
                {
                    if (drawerHandleIconImage != null) drawerHandleIconImage.sprite = GetUISprite("icon_warning");
                    drawerHandleText.text = isDrawerExpanded ?
                        "PLATE NOT DETECTED (Point camera at Game Mat to place food)" :
                        "PLATE NOT DETECTED - TAP TO VIEW FOODS";
                }
                else
                {
                    if (drawerHandleIconImage != null) drawerHandleIconImage.sprite = GetUISprite("icon_plate");
                    drawerHandleText.text = isDrawerExpanded ?
                        "CLOSE INVENTORY (Tap card for info - Drag upward to place)" :
                        $"FOOD INVENTORY ({count}) - TAP TO OPEN";
                }
            }

            if (inventoryScrollbar != null)
            {
                inventoryScrollbar.gameObject.SetActive(isDrawerExpanded);
                inventoryScrollbar.enabled = isDrawerExpanded;
                inventoryScrollbar.interactable = isDrawerExpanded;
                inventoryScrollbar.transform.localScale = isDrawerExpanded ? Vector3.one : Vector3.zero;
            }

            if (inventoryScrollRect != null)
            {
                inventoryScrollRect.horizontalScrollbar = isDrawerExpanded ? inventoryScrollbar : null;
            }

            // Note: inventoryScrollViewport is intentionally kept active in hierarchy
            // so active pointer/drag sessions are never destroyed or cancelled.
            // The RectMask2D on the viewport clips the cards when collapsed (58px).
        }

        public void RefreshInventoryDrawer()
        {
            if (foodButtonsContainer == null || FoodManager.Instance == null) return;

            foreach (Transform child in foodButtonsContainer)
            {
                Destroy(child.gameObject);
            }

            var allFoods = FoodManager.Instance.GetAllFoods();
            if (allFoods == null) return;

            foreach (var food in allFoods)
            {
                if (food != null)
                {
                    CreateInventoryFoodCard(food);
                }
            }
        }

        private void CreateInventoryFoodCard(FoodItem food)
        {
            if (food == null || foodButtonsContainer == null) return;

            var cardObj = new GameObject("Card_" + food.foodName);
            cardObj.transform.SetParent(foodButtonsContainer, false);

            bool isOnPlate = PlateManager.Instance != null && PlateManager.Instance.HasFood(food);

            var img = cardObj.AddComponent<Image>();
            Color cardColor;
            Color outlineColor;
            if (isOnPlate)
            {
                cardColor = food.isDistractor ? new Color(0.18f, 0.12f, 0.12f, 0.60f) : new Color(0.12f, 0.14f, 0.18f, 0.55f);
                outlineColor = new Color(0.4f, 0.35f, 0.35f, 0.45f);
            }
            else if (food.isDistractor)
            {
                // Distinct warm amber/reddish background & amber outline for junk foods
                cardColor = new Color(0.26f, 0.14f, 0.14f, 0.98f);
                outlineColor = new Color(0.95f, 0.50f, 0.25f, 0.85f);
            }
            else
            {
                cardColor = new Color(0.15f, 0.19f, 0.27f, 0.96f);
                outlineColor = new Color(0.4f, 0.55f, 0.75f, 0.55f);
            }
            img.color = cardColor;

            var outline = cardObj.AddComponent<Outline>();
            outline.effectColor = outlineColor;
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            var le = cardObj.AddComponent<LayoutElement>();
            le.minWidth = 140;
            le.minHeight = 140;
            le.preferredWidth = 145;
            le.preferredHeight = 145;

            var dragger = cardObj.AddComponent<FoodCardDragger>();
            dragger.foodItem = food;
            dragger.rootCanvas = mainCanvas;
            dragger.enabled = true;

            // Content Container
            var contentObj = new GameObject("Content");
            contentObj.transform.SetParent(cardObj.transform, false);
            var contentRect = contentObj.AddComponent<RectTransform>();
            contentRect.anchorMin = Vector2.zero;
            contentRect.anchorMax = Vector2.one;
            contentRect.sizeDelta = Vector2.zero;

            // Optional Top Pill Tag for Junk / Distractor items
            if (food.isDistractor)
            {
                var tagObj = new GameObject("DistractorTag");
                tagObj.transform.SetParent(contentObj.transform, false);
                var tagRect = tagObj.AddComponent<RectTransform>();
                tagRect.anchorMin = new Vector2(0.08f, 0.82f);
                tagRect.anchorMax = new Vector2(0.92f, 0.97f);
                tagRect.sizeDelta = Vector2.zero;

                var tagImg = tagObj.AddComponent<Image>();
                tagImg.color = new Color(0.78f, 0.24f, 0.18f, 0.85f);
                tagImg.raycastTarget = false;

                // Child GameObject for text so it never conflicts with Image MaskableGraphic
                var tagTextObj = new GameObject("TagText");
                tagTextObj.transform.SetParent(tagObj.transform, false);
                var ttRect = tagTextObj.AddComponent<RectTransform>();
                ttRect.anchorMin = Vector2.zero;
                ttRect.anchorMax = Vector2.one;
                ttRect.sizeDelta = Vector2.zero;

                var tagText = tagTextObj.AddComponent<TextMeshProUGUI>();
                if (uiTMPFont != null) tagText.font = uiTMPFont;
                tagText.fontSize = 9.5f;
                tagText.fontStyle = FontStyles.Bold;
                tagText.alignment = TextAlignmentOptions.Center;
                tagText.color = Color.white;
                tagText.text = "EXTRA / SNACK";
                tagText.raycastTarget = false;
            }

            // Food Image Icon (PNG from Assets/Materials or Resources)
            var iconObj = new GameObject("FoodIcon");
            iconObj.transform.SetParent(contentObj.transform, false);
            var iconRect = iconObj.AddComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0.5f, 0.68f);
            iconRect.anchorMax = new Vector2(0.5f, 0.68f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.sizeDelta = new Vector2(64, 64);

            var sprite = GetFoodSprite(food);
            var iconImg = iconObj.AddComponent<Image>();
            iconImg.sprite = sprite != null ? sprite : GetUISprite("icon_plate");
            iconImg.preserveAspect = true;
            iconImg.color = isOnPlate ? new Color(1f, 1f, 1f, 0.35f) : Color.white;
            iconImg.raycastTarget = false;

            // Food Name
            var nameObj = new GameObject("FoodName");
            nameObj.transform.SetParent(contentObj.transform, false);
            var nameText = nameObj.AddComponent<TextMeshProUGUI>();
            if (uiTMPFont != null) nameText.font = uiTMPFont;
            nameText.fontSize = 13.5f;
            nameText.fontStyle = FontStyles.Bold;
            nameText.alignment = TextAlignmentOptions.Center;
            nameText.color = isOnPlate ? new Color(0.65f, 0.65f, 0.65f, 0.7f) : (food.isDistractor ? new Color(1f, 0.9f, 0.85f) : Color.white);
            nameText.text = food.foodName;
            nameText.enableWordWrapping = true;
            nameText.lineSpacing = 10f;
            nameText.raycastTarget = false;

            var nameRect = nameObj.GetComponent<RectTransform>();
            nameRect.anchorMin = new Vector2(0.04f, 0.22f);
            nameRect.anchorMax = new Vector2(0.96f, 0.46f);
            nameRect.sizeDelta = Vector2.zero;

            // Bottom Subtitle (Cost or status)
            var subObj = new GameObject("Subtitle");
            subObj.transform.SetParent(contentObj.transform, false);
            var subText = subObj.AddComponent<TextMeshProUGUI>();
            if (uiTMPFont != null) subText.font = uiTMPFont;
            subText.fontSize = 11.5f;
            subText.fontStyle = FontStyles.Bold;
            subText.alignment = TextAlignmentOptions.Center;
            subText.raycastTarget = false;

            var mission = MissionManager.Instance != null ? MissionManager.Instance.CurrentMission : MissionType.Mission1_BalancedMeal;
            if (isOnPlate)
            {
                subText.color = new Color(0.4f, 0.95f, 0.55f);
                subText.text = "ON PLATE";
            }
            else if (food.isDistractor)
            {
                subText.color = new Color(1f, 0.70f, 0.35f);
                subText.text = mission == MissionType.Mission3_BudgetChallenge ? $"{food.inGameCost} COINS · SNACK" : "Hold & Drag Up";
            }
            else if (mission == MissionType.Mission3_BudgetChallenge)
            {
                subText.color = new Color(1f, 0.88f, 0.35f);
                subText.text = $"{food.inGameCost} COINS";
            }
            else
            {
                subText.color = new Color(0.75f, 0.85f, 0.95f, 0.85f);
                subText.text = "Hold & Drag Up";
            }

            var subRect = subObj.GetComponent<RectTransform>();
            subRect.anchorMin = new Vector2(0, 0.02f);
            subRect.anchorMax = new Vector2(1, 0.22f);
            subRect.sizeDelta = Vector2.zero;
        }

        public void HandleFoodCardDropped(FoodItem food)
        {
            if (food == null) return;

            // STRICT PLATE TRACKING REQUIREMENT: If plate is not detected, block placement completely!
            if (ARManager.Instance != null && !ARManager.Instance.IsTargetTracked)
            {
                ShowToast("Plate not detected! Point camera at the Game Mat to place food.");
                return;
            }

            // If already on plate, reject duplicate
            if (PlateManager.Instance != null && PlateManager.Instance.HasFood(food))
            {
                ShowToast($"{food.foodName} is already on the plate.");
                return;
            }

            var mission = MissionManager.Instance != null ? MissionManager.Instance.CurrentMission : MissionType.Mission1_BalancedMeal;

            // Mission 1: The Meal Planner -> Players can classify and place both regular foods and junk foods
            if (mission == MissionType.Mission1_BalancedMeal)
            {
                OpenClassificationModal(food);
                return;
            }

            // Mission 2: The Meal Detective -> Players can place junk foods with score penalty; regular foods complete missing group
            if (mission == MissionType.Mission2_MissingGroup)
            {
                if (food.isDistractor)
                {
                    PlateManager.Instance?.AddFood(food);
                    bool canPenalize = ScoreManager.Instance != null && ScoreManager.Instance.CanPenalizeFoodItem(food.foodId);
                    if (canPenalize)
                    {
                        ScoreManager.Instance.RecordFoodPenalty(food.foodId, 10);
                        ScoreManager.Instance.RecordFoodSelection(food, false);
                        ShowToast($"-10 Pts: {food.foodName} is a processed snack and never counts as the missing {MissionManager.Instance.Mission2MissingGroup} food group.");
                    }
                    else
                    {
                        ShowToast($"{food.foodName} is a processed snack and never counts as the missing {MissionManager.Instance.Mission2MissingGroup} food group.");
                    }
                    RefreshGameplayPlateDisplay();
                    RefreshInventoryDrawer();
                    return;
                }

                var represented = PlateManager.Instance != null ? PlateManager.Instance.GetRepresentedGroups() : new HashSet<FoodGroup>();
                if (represented.Contains(food.foodGroup))
                {
                    bool canPenalize = ScoreManager.Instance != null && ScoreManager.Instance.CanPenalizeFoodItem(food.foodId);
                    if (canPenalize)
                    {
                        ScoreManager.Instance.RecordFoodPenalty(food.foodId, 5);
                        ScoreManager.Instance.RecordFoodSelection(food, false);
                        ShowToast($"-5 Pts: Your plate already has a {food.foodGroup} food! Look for the missing {MissionManager.Instance.Mission2MissingGroup} group to balance the meal.");
                    }
                    else
                    {
                        ShowToast($"Your plate already has a {food.foodGroup} food! Look for the missing {MissionManager.Instance.Mission2MissingGroup} group to balance the meal.");
                    }
                    return;
                }

                PlateManager.Instance?.AddFood(food);
                if (ScoreManager.Instance != null && ScoreManager.Instance.CanScoreFoodItem(food.foodId))
                {
                    ScoreManager.Instance.AddScore(15);
                    ScoreManager.Instance.MarkFoodItemScored(food.foodId);
                }
                ScoreManager.Instance?.RecordFoodSelection(food, true);
                ShowToast($"Great detective work! {food.foodName} belongs to the missing {food.foodGroup} group. (+15 Pts)");
                RefreshGameplayPlateDisplay();
                RefreshInventoryDrawer();
                return;
            }

            // Mission 3: Filipino Recipe Challenge -> Budget check for both regular and junk foods!
            if (mission == MissionType.Mission3_BudgetChallenge)
            {
                int currentCost = PlateManager.Instance != null ? PlateManager.Instance.GetTotalCost() : 0;
                int limit = RecipeManager.GetEffectiveBudget();

                if (currentCost + food.inGameCost > limit)
                {
                    ShowToast($"Adding {food.foodName} ({food.inGameCost} Coins) exceeds your {limit} Coin budget! Spent: {currentCost}/{limit}");
                    return;
                }

                PlateManager.Instance?.AddFood(food);
                if (food.isDistractor)
                {
                    ScoreManager.Instance?.DeductScore(10);
                    ScoreManager.Instance?.RecordFoodSelection(food, false);
                    string dish = RecipeManager.Instance?.CurrentRecipe?.recipeName ?? "traditional recipes";
                    ShowToast($"-10 Pts: {food.foodName} (+{food.inGameCost} Coins) is a packaged snack and does not fit authentic {dish}!");
                }
                else
                {
                    ScoreManager.Instance?.RecordFoodSelection(food, true);
                    ShowToast($"Added {food.foodName} (+{food.inGameCost} Coins).");
                }
                UpdateBudgetDisplay();
                UpdateRecipeHudDisplay();
                RefreshGameplayPlateDisplay();
                RefreshInventoryDrawer();
                return;
            }

            PlateManager.Instance?.AddFood(food);
            RefreshGameplayPlateDisplay();
            RefreshInventoryDrawer();
        }

        private void HandleDistractorDropped(FoodItem food)
        {
            // Retained as fallback educational feedback if needed
            ShowToast($"{food.foodName} provides quick energy, but lacks core Pinggang Pinoy nutrients.");
            RefreshInventoryDrawer();
        }
        #endregion

        #region Classification Modal
        private void OpenClassificationModal(FoodItem food)
        {
            pendingClassificationFood = food;
            if (classificationModal != null)
            {
                classificationModal.SetActive(true);
                if (classFoodTitleText != null)
                {
                    classFoodTitleText.text = food.foodName;
                }
                if (classFoodIconImage != null)
                {
                    var sprite = GetFoodSprite(food);
                    if (sprite != null)
                    {
                        classFoodIconImage.sprite = sprite;
                        classFoodIconImage.gameObject.SetActive(true);
                    }
                    else
                    {
                        classFoodIconImage.gameObject.SetActive(false);
                    }
                }
                if (classQuestionText != null)
                {
                    classQuestionText.text = food.isDistractor ?
                        $"Which food group do you think {food.foodName} is often mistaken for?" :
                        $"Which DOST-FNRI Pinggang Pinoy food group does {food.foodName} belong to?";
                }
                if (classFeedbackText != null)
                {
                    classFeedbackText.text = food.isDistractor ?
                        "Note: Packaged snacks provide quick energy, but are not recommended as core meal staples." :
                        "Think about whether it gives Energy (Go), builds Muscle (Grow), or regulates Body (Glow).";
                    classFeedbackText.color = Color.white;
                }
            }
        }

        public void SubmitClassification(FoodGroup selectedGroup)
        {
            if (pendingClassificationFood == null) return;

            if (pendingClassificationFood.isDistractor)
            {
                // Classifying junk food reduces score (-10 Pts) but places it on the plate with educational feedback
                bool canPenalize = ScoreManager.Instance != null && ScoreManager.Instance.CanPenalizeFoodItem(pendingClassificationFood.foodId);
                if (canPenalize)
                {
                    ScoreManager.Instance.RecordFoodPenalty(pendingClassificationFood.foodId, 10);
                }
                ScoreManager.Instance?.RecordFoodSelection(pendingClassificationFood, false);
                PlateManager.Instance?.AddFood(pendingClassificationFood);
                string penaltyLabel = canPenalize ? "-10 Pts: " : "";
                ShowToast($"{penaltyLabel}{pendingClassificationFood.foodName} is a packaged snack high in sodium/sugar, not a recommended {selectedGroup} staple.");
                CloseClassificationModal();
                RefreshGameplayPlateDisplay();
                RefreshInventoryDrawer();
                return;
            }

            bool isCorrect = pendingClassificationFood.foodGroup == selectedGroup;
            if (isCorrect)
            {
                if (ScoreManager.Instance != null && ScoreManager.Instance.CanScoreFoodItem(pendingClassificationFood.foodId))
                {
                    ScoreManager.Instance.AddScore(10);
                    ScoreManager.Instance.MarkFoodItemScored(pendingClassificationFood.foodId);
                }
                ScoreManager.Instance?.RecordFoodSelection(pendingClassificationFood, true);

                PlateManager.Instance?.AddFood(pendingClassificationFood);
                ShowToast($"Correct! {pendingClassificationFood.foodName} is a {selectedGroup} food. (+10 Pts)");
                CloseClassificationModal();
                RefreshGameplayPlateDisplay();
                RefreshInventoryDrawer();
            }
            else
            {
                // Choosing wrong food group reduces score (-5 Pts)
                bool canPenalize = ScoreManager.Instance != null && ScoreManager.Instance.CanPenalizeFoodItem(pendingClassificationFood.foodId + "_" + selectedGroup);
                if (canPenalize)
                {
                    ScoreManager.Instance.RecordFoodPenalty(pendingClassificationFood.foodId + "_" + selectedGroup, 5);
                }
                ScoreManager.Instance?.RecordFoodSelection(pendingClassificationFood, false);
                if (classFeedbackText != null)
                {
                    string hint = GetEducationalGuidanceForFood(pendingClassificationFood, selectedGroup);
                    string penaltyLabel = canPenalize ? " (-5 Pts)" : "";
                    classFeedbackText.text = $"Not quite{penaltyLabel}. {hint}\nTry again!";
                    classFeedbackText.color = new Color(1f, 0.45f, 0.45f);
                }
            }
        }

        private string GetEducationalGuidanceForFood(FoodItem food, FoodGroup chosenGroup)
        {
            switch (food.foodGroup)
            {
                case FoodGroup.Go:
                    return $"{food.foodName} is rich in carbohydrates that supply steady energy for your active day (Go food).";
                case FoodGroup.Grow:
                    return $"{food.foodName} provides protein and essential nutrients that support normal growth and muscle development (Grow food).";
                case FoodGroup.Glow:
                    return $"{food.foodName} provides vitamins, minerals, and dietary fiber that help keep your body healthy (Glow food).";
                default:
                    return "Review the 3 Pinggang Pinoy food groups.";
            }
        }

        public void CloseClassificationModal()
        {
            pendingClassificationFood = null;
            if (classificationModal != null)
            {
                classificationModal.SetActive(false);
            }
        }
        #endregion

        #region Gameplay Plate Display
        public void RefreshGameplayPlateDisplay()
        {
            if (plateItemsContainer == null || PlateManager.Instance == null) return;

            foreach (Transform child in plateItemsContainer)
            {
                Destroy(child.gameObject);
            }

            var currentFoods = PlateManager.Instance.GetCurrentFoods();
            if (currentFoods.Count == 0)
            {
                var emptyObj = new GameObject("EmptyLabel");
                emptyObj.transform.SetParent(plateItemsContainer, false);
                var emptyTxt = emptyObj.AddComponent<TextMeshProUGUI>();
                if (uiTMPFont != null) emptyTxt.font = uiTMPFont;
                emptyTxt.fontSize = 12;
                bool isTracked = ARManager.Instance != null && ARManager.Instance.IsTargetTracked;
                emptyTxt.text = isTracked ? "(Plate is ready. Drag food cards from below)" : "Game Mat not detected!\nPoint camera at printed mat to place foods.";
                emptyTxt.color = isTracked ? new Color(0.7f, 0.7f, 0.75f) : new Color(1f, 0.55f, 0.45f);
                emptyTxt.alignment = TextAlignmentOptions.Center;
                emptyTxt.raycastTarget = false;
                return;
            }

            foreach (var food in currentFoods)
            {
                var rowObj = new GameObject("Row_" + food.foodName);
                rowObj.transform.SetParent(plateItemsContainer, false);

                var le = rowObj.AddComponent<LayoutElement>();
                le.minHeight = 34;
                le.preferredHeight = 36;
                le.minWidth = 220;

                var rowImg = rowObj.AddComponent<Image>();
                rowImg.color = new Color(0.16f, 0.20f, 0.28f, 0.85f);

                var txtObj = new GameObject("Text");
                txtObj.transform.SetParent(rowObj.transform, false);
                var txt = txtObj.AddComponent<TextMeshProUGUI>();
                if (uiTMPFont != null) txt.font = uiTMPFont;
                txt.fontSize = 11;
                txt.fontStyle = FontStyles.Bold;
                txt.color = Color.white;
                txt.alignment = TextAlignmentOptions.MidlineLeft;
                txt.raycastTarget = false;

                bool isLocked = PlateManager.Instance.IsFoodLocked(food);
                string groupTag = food.foodGroup.ToString().ToUpper();
                txt.text = $" {food.foodName} [{groupTag}] {(isLocked ? "[LOCKED]" : "")}";

                var tRect = txtObj.GetComponent<RectTransform>();
                tRect.anchorMin = new Vector2(0.04f, 0);
                tRect.anchorMax = new Vector2(0.80f, 1);
                tRect.sizeDelta = Vector2.zero;

                if (!isLocked)
                {
                    var removeBtnObj = new GameObject("RemoveBtn");
                    removeBtnObj.transform.SetParent(rowObj.transform, false);
                    var rRect = removeBtnObj.AddComponent<RectTransform>();
                    rRect.anchorMin = new Vector2(0.82f, 0.12f);
                    rRect.anchorMax = new Vector2(0.97f, 0.88f);
                    rRect.sizeDelta = Vector2.zero;

                    var rImg = removeBtnObj.AddComponent<Image>();
                    rImg.color = new Color(0.75f, 0.25f, 0.25f, 0.9f);

                    var rBtn = removeBtnObj.AddComponent<Button>();
                    rBtn.targetGraphic = rImg;
                    var foodToRemove = food;
                    rBtn.onClick.AddListener(() =>
                    {
                        PlateManager.Instance.RemoveFood(foodToRemove);
                        ShowToast($"Removed {foodToRemove.foodName} from plate.");
                        RefreshGameplayPlateDisplay();
                        RefreshInventoryDrawer();
                        UpdateBudgetDisplay();
                        UpdateRecipeHudDisplay();
                    });

                    var rTxtObj = new GameObject("Label");
                    rTxtObj.transform.SetParent(removeBtnObj.transform, false);
                    var rTxt = rTxtObj.AddComponent<TextMeshProUGUI>();
                    if (uiTMPFont != null) rTxt.font = uiTMPFont;
                    rTxt.fontSize = 11;
                    rTxt.fontStyle = FontStyles.Bold;
                    rTxt.color = Color.white;
                    rTxt.alignment = TextAlignmentOptions.Center;
                    rTxt.text = "X";
                    rTxt.raycastTarget = false;

                    var rtRect = rTxtObj.GetComponent<RectTransform>();
                    rtRect.anchorMin = Vector2.zero;
                    rtRect.anchorMax = Vector2.one;
                    rtRect.sizeDelta = Vector2.zero;
                }
            }
        }

        private void UpdateBudgetDisplay()
        {
            if (budgetText == null || PlateManager.Instance == null) return;

            int currentCost = PlateManager.Instance.GetTotalCost();
            int limit = RecipeManager.GetEffectiveBudget();

            budgetText.text = $"BUDGET: {currentCost} / {limit} COINS";
            budgetText.color = currentCost <= limit ? Color.yellow : new Color(1f, 0.35f, 0.35f);

            // Keep top mission instruction text synchronized with the exact active budget
            if (missionInstructionsText != null && MissionManager.Instance != null && MissionManager.Instance.CurrentMission == MissionType.Mission3_BudgetChallenge)
            {
                missionInstructionsText.text = MissionManager.Instance.GetMissionInstructions(MissionType.Mission3_BudgetChallenge);
            }
        }

        public void UpdateScoreDisplay(int newScore)
        {
            if (scoreText != null)
            {
                scoreText.text = $"SCORE: {newScore} PTS";
            }
        }

        public void ShowToast(string message)
        {
            if (toastBannerObj != null && toastText != null)
            {
                if (!string.IsNullOrEmpty(message))
                {
                    message = message.Replace("⚠️", "").Trim();
                }
                toastText.text = message;
                toastBannerObj.SetActive(true);
                CancelInvoke(nameof(HideToast));
                Invoke(nameof(HideToast), 3.2f);
            }
        }

        private void HideToast()
        {
            if (toastBannerObj != null)
            {
                toastBannerObj.SetActive(false);
            }
        }
        #endregion

        #region Results Displays
        public void ShowMissionResult(MissionResult result)
        {
            if (result == null) return;
            if (result.isSuccess)
            {
                ShowMissionSuccess(result.missionId, result.scoreEarned, result.starsEarned, result.feedbackMessage);
            }
            else
            {
                ShowMissionFailed(result.missionId, result.feedbackMessage);
            }
        }

        public void ShowMissionSuccess(int missionId, int earnedScore, int stars, string feedback)
        {
            if (resultHeaderStatusText != null)
            {
                resultHeaderStatusText.text = missionId >= 3 ? "RECIPE MASTERED!" : "MISSION COMPLETE!";
                resultHeaderStatusText.color = new Color(0.3f, 0.95f, 0.45f);
            }

            if (resultStarImages != null)
            {
                for (int i = 0; i < 3; i++)
                {
                    if (resultStarImages[i] != null)
                    {
                        resultStarImages[i].sprite = (i < stars) ? GetUISprite("icon_star") : GetUISprite("icon_star_empty");
                    }
                }
            }

            if (resultStarsText != null)
            {
                resultStarsText.text = $"{stars} OF 3 STARS EARNED";
            }

            if (resultScoreText != null)
            {
                resultScoreText.text = $"+{earnedScore} Points Earned!";
            }

            if (resultFeedbackText != null)
            {
                resultFeedbackText.text = feedback;
            }

            if (missionId >= 3)
            {
                // Mission 3 Success: COOK ANOTHER DISH and EXIT TO MAIN MENU
                if (retryBtnObj != null) retryBtnObj.SetActive(false);
                if (nextMissionBtn != null) nextMissionBtn.gameObject.SetActive(false);

                if (tryAnotherBtnObj != null)
                {
                    tryAnotherBtnObj.SetActive(true);
                    var tRect = tryAnotherBtnObj.GetComponent<RectTransform>();
                    tRect.anchorMin = new Vector2(0.33f, 0.14f);
                    tRect.anchorMax = new Vector2(0.33f, 0.14f);
                    tRect.sizeDelta = new Vector2(240, 54);

                    var tTxt = tryAnotherBtnObj.GetComponentInChildren<TextMeshProUGUI>();
                    if (tTxt != null) tTxt.text = "COOK ANOTHER DISH";
                }

                if (mainMenuResultsBtn != null)
                {
                    mainMenuResultsBtn.gameObject.SetActive(true);
                    var mRect = mainMenuResultsBtn.GetComponent<RectTransform>();
                    mRect.anchorMin = new Vector2(0.67f, 0.14f);
                    mRect.anchorMax = new Vector2(0.67f, 0.14f);
                    mRect.sizeDelta = new Vector2(230, 54);
                }
            }
            else
            {
                // Mission 1 & 2 Success: RETRY, EXIT TO MAIN MENU, NEXT MISSION
                if (retryBtnObj != null)
                {
                    retryBtnObj.SetActive(true);
                    var rRect = retryBtnObj.GetComponent<RectTransform>();
                    rRect.anchorMin = new Vector2(0.18f, 0.14f);
                    rRect.anchorMax = new Vector2(0.18f, 0.14f);
                    rRect.sizeDelta = new Vector2(160, 52);

                    var rTxt = retryBtnObj.GetComponentInChildren<TextMeshProUGUI>();
                    if (rTxt != null) rTxt.text = "RETRY";
                }

                if (tryAnotherBtnObj != null) tryAnotherBtnObj.SetActive(false);

                if (mainMenuResultsBtn != null)
                {
                    mainMenuResultsBtn.gameObject.SetActive(true);
                    var mRect = mainMenuResultsBtn.GetComponent<RectTransform>();
                    mRect.anchorMin = new Vector2(0.50f, 0.14f);
                    mRect.anchorMax = new Vector2(0.50f, 0.14f);
                    mRect.sizeDelta = new Vector2(210, 52);
                }

                if (nextMissionBtn != null)
                {
                    nextMissionBtn.gameObject.SetActive(true);
                    var nRect = nextMissionBtn.GetComponent<RectTransform>();
                    nRect.anchorMin = new Vector2(0.82f, 0.14f);
                    nRect.anchorMax = new Vector2(0.82f, 0.14f);
                    nRect.sizeDelta = new Vector2(180, 52);
                }
            }

            ShowPanel(missionResultsPanel);
        }

        public void ShowMissionFailed(string feedback)
        {
            var mission = MissionManager.Instance != null ? (int)MissionManager.Instance.CurrentMission : 1;
            ShowMissionFailed(mission, feedback);
        }

        public void ShowMissionFailed(int missionId, string feedback)
        {
            if (resultHeaderStatusText != null)
            {
                resultHeaderStatusText.text = "NOT BALANCED YET!";
                resultHeaderStatusText.color = new Color(1f, 0.45f, 0.3f);
            }

            if (resultStarImages != null)
            {
                for (int i = 0; i < 3; i++)
                {
                    if (resultStarImages[i] != null)
                    {
                        resultStarImages[i].sprite = GetUISprite("icon_star_empty");
                    }
                }
            }

            if (resultStarsText != null)
            {
                resultStarsText.text = "NEEDS IMPROVEMENT";
            }

            if (resultScoreText != null)
            {
                resultScoreText.text = "+0 Points";
            }

            if (resultFeedbackText != null)
            {
                resultFeedbackText.text = feedback;
            }

            if (missionId >= 3)
            {
                // Mission 3 Failed: RETRY DISH (1/2), TRY ANOTHER DISH, and EXIT TO MAIN MENU
                if (retryBtnObj != null)
                {
                    retryBtnObj.SetActive(true);
                    var rRect = retryBtnObj.GetComponent<RectTransform>();
                    rRect.anchorMin = new Vector2(0.18f, 0.14f);
                    rRect.anchorMax = new Vector2(0.18f, 0.14f);
                    rRect.sizeDelta = new Vector2(180, 52);

                    var rTxt = retryBtnObj.GetComponentInChildren<TextMeshProUGUI>();
                    if (rTxt != null && MissionManager.Instance != null)
                    {
                        rTxt.text = $"RETRY DISH ({MissionManager.Instance.Mission3FailCount}/2)";
                    }
                }

                if (tryAnotherBtnObj != null)
                {
                    tryAnotherBtnObj.SetActive(true);
                    var tRect = tryAnotherBtnObj.GetComponent<RectTransform>();
                    tRect.anchorMin = new Vector2(0.50f, 0.14f);
                    tRect.anchorMax = new Vector2(0.50f, 0.14f);
                    tRect.sizeDelta = new Vector2(220, 52);

                    var tTxt = tryAnotherBtnObj.GetComponentInChildren<TextMeshProUGUI>();
                    if (tTxt != null) tTxt.text = "TRY ANOTHER DISH";
                }

                if (mainMenuResultsBtn != null)
                {
                    mainMenuResultsBtn.gameObject.SetActive(true);
                    var mRect = mainMenuResultsBtn.GetComponent<RectTransform>();
                    mRect.anchorMin = new Vector2(0.82f, 0.14f);
                    mRect.anchorMax = new Vector2(0.82f, 0.14f);
                    mRect.sizeDelta = new Vector2(210, 52);
                }

                if (nextMissionBtn != null) nextMissionBtn.gameObject.SetActive(false);
            }
            else
            {
                // Mission 1 or 2 Failed: RETRY and EXIT TO MAIN MENU
                if (retryBtnObj != null)
                {
                    retryBtnObj.SetActive(true);
                    var rRect = retryBtnObj.GetComponent<RectTransform>();
                    rRect.anchorMin = new Vector2(0.33f, 0.14f);
                    rRect.anchorMax = new Vector2(0.33f, 0.14f);
                    rRect.sizeDelta = new Vector2(200, 52);

                    var rTxt = retryBtnObj.GetComponentInChildren<TextMeshProUGUI>();
                    if (rTxt != null) rTxt.text = "RETRY";
                }

                if (tryAnotherBtnObj != null) tryAnotherBtnObj.SetActive(false);

                if (mainMenuResultsBtn != null)
                {
                    mainMenuResultsBtn.gameObject.SetActive(true);
                    var mRect = mainMenuResultsBtn.GetComponent<RectTransform>();
                    mRect.anchorMin = new Vector2(0.67f, 0.14f);
                    mRect.anchorMax = new Vector2(0.67f, 0.14f);
                    mRect.sizeDelta = new Vector2(230, 52);
                }

                if (nextMissionBtn != null) nextMissionBtn.gameObject.SetActive(false);
            }

            ShowPanel(missionResultsPanel);
        }

        public void ShowFinalResults()
        {
            var sm = ScoreManager.Instance;
            int totalScore = sm != null ? sm.CurrentSessionScore : SaveManager.GetTotalScore();
            int m1Stars = sm != null ? sm.Mission1Stars : SaveManager.GetMissionStars(1);
            int m2Stars = sm != null ? sm.Mission2Stars : SaveManager.GetMissionStars(2);
            int m3Stars = sm != null ? sm.Mission3Stars : SaveManager.GetMissionStars(3);
            int totalStars = m1Stars + m2Stars + m3Stars;
            int completedCount = (m1Stars > 0 ? 1 : 0) + (m2Stars > 0 ? 1 : 0) + (m3Stars > 0 ? 1 : 0);

            ShowFinalGameResults(totalScore, totalStars, completedCount);
        }

        public void ShowFinalGameResults(int totalScore, int totalStars, int completedCount)
        {
            var sm = ScoreManager.Instance;

            if (finalScoreText != null)
            {
                finalScoreText.text = $"Run Score: {totalScore} Pts";
            }

            if (finalStarsText != null)
            {
                string rank = totalStars >= 8 ? "Pinggang Pinoy Champion" :
                              totalStars >= 5 ? "Nutrition Master" : "Food Explorer";
                finalStarsText.text = $"{totalStars} / 9 Stars Earned  ·  {rank}";
            }

            if (finalCompletedMissionsText != null)
            {
                finalCompletedMissionsText.text = $"Missions Mastered: {completedCount} / 3";
            }

            if (finalStatsText != null && sm != null)
            {
                var sb = new System.Text.StringBuilder();
                sb.AppendLine("<b>MISSION BREAKDOWN & COINS</b>");
                sb.AppendLine($"• Final Score: <b>{sm.CurrentSessionScore} Pts</b>");
                sb.AppendLine($"• Coins Earned: <b>{sm.TotalCoinsEarned} Coins</b> | Spent: <b>{sm.TotalCoinsSpent} Coins</b>");
                sb.AppendLine($"• Mission 1 (The Meal Planner): <b>{sm.Mission1Stars}/3 Stars</b> ({sm.Mission1Score} pts)");
                sb.AppendLine($"• Mission 2 (The Meal Detective): <b>{sm.Mission2Stars}/3 Stars</b> ({sm.Mission2Score} pts)");

                string m3Status = sm.Mission3Passed ? "<color=#55FF55>Recipe Completed (Passed)</color>" : "<color=#FFAA55>Incomplete (Failed)</color>";
                string rName = !string.IsNullOrEmpty(sm.Mission3RecipeName) ? sm.Mission3RecipeName : (RecipeManager.Instance?.CurrentRecipe?.recipeName ?? "Filipino Recipe");
                sb.AppendLine($"• Mission 3 ({rName}): {m3Status} ({sm.Mission3Score} pts)");
                sb.AppendLine();
                sb.AppendLine("<b>FOOD SELECTION ACCURACY</b>");
                sb.AppendLine($"• Correct Selections: <color=#55FF55><b>{sm.CorrectSelectionsCount}</b></color>");
                sb.AppendLine($"• Classification Mistakes: <color=#FF6666><b>{sm.IncorrectSelectionsCount}</b></color>");
                sb.AppendLine($"• Snack / Extra Choices: <color=#FFCC44><b>{sm.JunkFoodSelectionsCount}</b></color>");

                finalStatsText.text = sb.ToString();
            }

            if (finalSummaryText != null)
            {
                finalSummaryText.text = GenerateEducationalSummary();
            }

            ShowPanel(finalResultsPanel);
        }

        private string GenerateEducationalSummary()
        {
            var sm = ScoreManager.Instance;
            if (sm == null) return "Explore Go, Grow, and Glow foods to build healthy Pinggang Pinoy meals!";

            var sb = new System.Text.StringBuilder();

            // 1. Encouraging Overview
            if (sm.CurrentSessionScore >= 200 && sm.JunkFoodSelectionsCount == 0)
            {
                sb.AppendLine("<b>Nutrition Champion!</b> You displayed exceptional food knowledge, building balanced, wholesome meals without relying on processed snacks.");
            }
            else if (sm.CurrentSessionScore >= 140)
            {
                sb.AppendLine("<b>Great Job!</b> You showed strong understanding of how Go, Grow, and Glow foods nourish your body and support good health.");
            }
            else
            {
                sb.AppendLine("<b>Good Effort!</b> You explored variety on your plate and took positive steps toward understanding balanced meals.");
            }
            sb.AppendLine();

            // 2. Strengths / Groups Understood
            var understood = new List<string>();
            if (sm.CorrectFoodGroups.Contains(FoodGroup.Go)) understood.Add("Go energy foods (grains & root crops like Rice and Kamote)");
            if (sm.CorrectFoodGroups.Contains(FoodGroup.Grow)) understood.Add("Grow body-building foods (proteins like Fish, Chicken, and Eggs)");
            if (sm.CorrectFoodGroups.Contains(FoodGroup.Glow)) understood.Add("Glow body-regulating foods (vegetables & fruits like Carrots, Tomatoes, and Cabbage)");

            if (understood.Count == 3)
            {
                sb.AppendLine("<b>• What You Did Well:</b> You mastered all three core food groups—Go, Grow, and Glow!");
            }
            else if (understood.Count > 0)
            {
                sb.AppendLine($"<b>• What You Did Well:</b> You showed great recognition of {string.Join(" and ", understood)}.");
            }

            // 3. Snacks & Moderation
            if (sm.JunkFoodSelectionsCount > 0)
            {
                string names = sm.SelectedJunkFoodNames.Count > 0 ? string.Join(", ", sm.SelectedJunkFoodNames) : "packaged snacks";
                sb.AppendLine($"\n<b>• Snacks & Moderation:</b> You placed {names}. Treats with added sugars, sodium, or oils can be enjoyed in moderation on occasion, but daily vitality comes from nutrient-dense whole foods.");
            }
            else
            {
                sb.AppendLine("\n<b>• Smart Choices:</b> You consistently chose whole foods over packaged snacks, ensuring optimal vitamins and minerals!");
            }

            // 4. Mission 3 Recipe Result
            string rName = !string.IsNullOrEmpty(sm.Mission3RecipeName) ? sm.Mission3RecipeName : (RecipeManager.Instance?.CurrentRecipe?.recipeName ?? "");
            if (!string.IsNullOrEmpty(rName))
            {
                if (sm.Mission3Passed)
                {
                    sb.AppendLine($"\n<b>• Recipe Master:</b> You successfully recreated authentic <b>{rName}</b> within your available budget!");
                }
                else
                {
                    sb.AppendLine($"\n<b>• Recipe Practice:</b> Working on <b>{rName}</b> was a great experience. Authentic recipes thrive on traditional fresh ingredients and mindful budget choices!");
                }
            }

            // 5. Suggestions for Improvement
            sb.AppendLine("\n<b>• Tips for Your Next Run:</b>");
            if (sm.IncorrectSelectionsCount > 0)
            {
                sb.AppendLine("• When classifying foods, think of their body role: Go = Energy fuel, Grow = Muscle building, Glow = Health defense.");
            }
            if (sm.JunkFoodSelectionsCount > 0)
            {
                sb.AppendLine("• Try swapping out snacks for natural options like sweet Bananas or crunchy Carrots.");
            }
            sb.AppendLine("• Remember Pinggang Pinoy's balance: half your plate for vegetables & fruits, one quarter for whole grains, and one quarter for proteins!");

            return sb.ToString();
        }

        public void ToggleInstructions(bool show)
        {
            if (instructionsModal != null)
            {
                instructionsModal.SetActive(show);
            }
        }
        #endregion

        #region Main Menu
        public void RefreshMainMenu()
        {
            var missions = new[]
            {
                new { type = MissionType.Mission1_BalancedMeal, id = 1, name = "Mission 1: The Meal Planner", sub = "Classify foods & balance Go, Grow, Glow on the plate" },
                new { type = MissionType.Mission2_MissingGroup, id = 2, name = "Mission 2: The Meal Detective", sub = "Solve nutrient clues & complete the missing food group" },
                new { type = MissionType.Mission3_BudgetChallenge, id = 3, name = "Mission 3: Filipino Recipe Builder", sub = "Recreate 10 authentic Filipino recipes within budget" }
            };

            // Determine target for primary Play button
            MissionType nextTarget = MissionType.Mission1_BalancedMeal;
            string playBtnLabel = "PLAY GAME  (Mission 1)";
            bool foundNext = false;

            for (int i = 0; i < missions.Length; i++)
            {
                var m = missions[i];
                bool isUnlocked = SaveManager.IsMissionUnlocked(m.id);
                bool isCompleted = SaveManager.IsMissionCompleted(m.id);

                if (isUnlocked && !isCompleted && !foundNext)
                {
                    nextTarget = m.type;
                    playBtnLabel = m.id == 1 ? "PLAY GAME  (Mission 1)" : $"CONTINUE  (Mission {m.id})";
                    foundNext = true;
                }
            }

            if (!foundNext)
            {
                if (SaveManager.IsMissionCompleted(1) && SaveManager.IsMissionCompleted(2) && SaveManager.IsMissionCompleted(3))
                {
                    nextTarget = MissionType.Mission1_BalancedMeal;
                    playBtnLabel = "PLAY AGAIN  (Mission 1)";
                }
            }

            if (primaryPlayBtnText != null)
            {
                primaryPlayBtnText.text = playBtnLabel;
            }

            if (primaryPlayBtn != null)
            {
                primaryPlayBtn.onClick.RemoveAllListeners();
                var playMissionTarget = nextTarget;
                primaryPlayBtn.onClick.AddListener(() =>
                {
                    GameManager.Instance.StartGame(playMissionTarget);
                });
            }

            if (missionListContainer == null) return;

            foreach (Transform child in missionListContainer)
            {
                Destroy(child.gameObject);
            }

            foreach (var m in missions)
            {
                bool isUnlocked = SaveManager.IsMissionUnlocked(m.id);
                bool isCompleted = SaveManager.IsMissionCompleted(m.id);
                int stars = SaveManager.GetMissionStars(m.id);
                int bestScore = SaveManager.GetMissionBestScore(m.id);

                var cardObj = new GameObject($"MissionCard_{m.id}");
                cardObj.transform.SetParent(missionListContainer, false);

                var img = cardObj.AddComponent<Image>();
                img.color = isUnlocked ? new Color(0.14f, 0.18f, 0.26f, 0.95f) : new Color(0.10f, 0.11f, 0.14f, 0.8f);

                var outline = cardObj.AddComponent<Outline>();
                outline.effectColor = isUnlocked ? new Color(0.35f, 0.65f, 0.85f, 0.8f) : new Color(0.25f, 0.25f, 0.3f, 0.5f);
                outline.effectDistance = new Vector2(1.5f, -1.5f);

                var le = cardObj.AddComponent<LayoutElement>();
                le.minWidth = 820;
                le.minHeight = 85;
                le.preferredWidth = 840;
                le.preferredHeight = 88;

                var cardBtn = cardObj.AddComponent<Button>();
                cardBtn.targetGraphic = img;
                cardBtn.interactable = isUnlocked;
                var targetMission = m.type;
                cardBtn.onClick.AddListener(() =>
                {
                    GameManager.Instance.StartGame(targetMission);
                });

                // Left info section
                var infoObj = new GameObject("Info");
                infoObj.transform.SetParent(cardObj.transform, false);
                var infoRect = infoObj.AddComponent<RectTransform>();
                infoRect.anchorMin = new Vector2(0.02f, 0.05f);
                infoRect.anchorMax = new Vector2(0.76f, 0.95f);
                infoRect.sizeDelta = Vector2.zero;

                // Title
                var titleObj = new GameObject("Title");
                titleObj.transform.SetParent(infoObj.transform, false);
                var titleTxt = titleObj.AddComponent<TextMeshProUGUI>();
                if (uiTMPFont != null) titleTxt.font = uiTMPFont;
                titleTxt.fontSize = 16;
                titleTxt.fontStyle = FontStyles.Bold;
                titleTxt.alignment = TextAlignmentOptions.MidlineLeft;
                titleTxt.color = isUnlocked ? Color.white : new Color(0.55f, 0.55f, 0.6f);
                titleTxt.text = m.name;
                titleTxt.raycastTarget = false;
                var tRect = titleObj.GetComponent<RectTransform>();
                tRect.anchorMin = new Vector2(0, 0.62f);
                tRect.anchorMax = new Vector2(1, 1f);
                tRect.sizeDelta = Vector2.zero;

                // Subtitle
                var subObj = new GameObject("Sub");
                subObj.transform.SetParent(infoObj.transform, false);
                var subTxt = subObj.AddComponent<TextMeshProUGUI>();
                if (uiTMPFont != null) subTxt.font = uiTMPFont;
                subTxt.fontSize = 12;
                subTxt.fontStyle = FontStyles.Normal;
                subTxt.alignment = TextAlignmentOptions.MidlineLeft;
                subTxt.color = isUnlocked ? new Color(0.7f, 0.85f, 0.95f) : new Color(0.45f, 0.45f, 0.5f);
                subTxt.text = m.sub;
                subTxt.raycastTarget = false;
                var sRect = subObj.GetComponent<RectTransform>();
                sRect.anchorMin = new Vector2(0, 0.32f);
                sRect.anchorMax = new Vector2(1, 0.62f);
                sRect.sizeDelta = Vector2.zero;

                // Status
                var statusObj = new GameObject("Status");
                statusObj.transform.SetParent(infoObj.transform, false);
                var statusTxt = statusObj.AddComponent<TextMeshProUGUI>();
                if (uiTMPFont != null) statusTxt.font = uiTMPFont;
                statusTxt.fontSize = 12;
                statusTxt.fontStyle = FontStyles.Bold;
                statusTxt.alignment = TextAlignmentOptions.MidlineLeft;
                statusTxt.raycastTarget = false;
                var stRect = statusObj.GetComponent<RectTransform>();
                stRect.anchorMin = new Vector2(0, 0.02f);
                stRect.anchorMax = new Vector2(1, 0.32f);
                stRect.sizeDelta = Vector2.zero;

                if (isCompleted)
                {
                    statusTxt.color = new Color(0.35f, 0.95f, 0.5f);
                    statusTxt.text = $"COMPLETED · Best: {bestScore} pts ({stars}/3 Stars)";
                }
                else if (isUnlocked)
                {
                    statusTxt.color = new Color(1f, 0.85f, 0.3f);
                    statusTxt.text = "READY TO PLAY";
                }
                else
                {
                    statusTxt.color = new Color(0.6f, 0.6f, 0.65f);
                    statusTxt.text = $"LOCKED (Complete Mission {m.id - 1} to unlock)";
                }

                // Explicit Action Button on right side
                string actionLabel = isCompleted ? "REPLAY" : isUnlocked ? "PLAY" : "LOCKED";
                Color actionColor = isCompleted ? new Color(0.18f, 0.55f, 0.72f) : isUnlocked ? new Color(0.18f, 0.72f, 0.35f) : new Color(0.25f, 0.25f, 0.30f);
                Sprite actionIcon = isCompleted ? GetUISprite("icon_retry") : isUnlocked ? GetUISprite("icon_play") : GetUISprite("icon_lock");

                var actBtnObj = CreateButton("ActionBtn", cardObj.transform, actionLabel, actionColor, new Vector2(0.88f, 0.50f), new Vector2(150, 48), () =>
                {
                    if (isUnlocked) GameManager.Instance.StartGame(targetMission);
                }, actionIcon, 22f);
                var actBtn = actBtnObj.GetComponent<Button>();
                if (actBtn != null) actBtn.interactable = isUnlocked;
            }
        }
        #endregion

        #region UI Builder Helpers
        private void BuildUIHierarchyIfMissing()
        {
            if (mainCanvas == null)
            {
                mainCanvas = GetComponentInChildren<Canvas>();
            }

            if (mainCanvas == null)
            {
                var canvasObj = new GameObject("UICanvas");
                canvasObj.transform.SetParent(this.transform, false);
                mainCanvas = canvasObj.AddComponent<Canvas>();
                mainCanvas.renderMode = RenderMode.ScreenSpaceOverlay;

                var scaler = canvasObj.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080); // Widescreen 16:9 Landscape
                scaler.matchWidthOrHeight = 0.5f;

                canvasObj.AddComponent<GraphicRaycaster>();
            }
            else
            {
                var scaler = mainCanvas.GetComponent<CanvasScaler>();
                if (scaler != null)
                {
                    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    scaler.referenceResolution = new Vector2(1920, 1080);
                    scaler.matchWidthOrHeight = 0.5f;
                }
            }

            // Ensure Panels
            if (mainMenuPanel == null) mainMenuPanel = CreateMainMenuPanel(mainCanvas.transform);
            if (scanningPanel == null) scanningPanel = CreateScanningPanel(mainCanvas.transform);
            if (gameplayPanel == null) gameplayPanel = CreateGameplayPanel(mainCanvas.transform);
            if (missionResultsPanel == null) missionResultsPanel = CreateMissionResultsPanel(mainCanvas.transform);
            if (finalResultsPanel == null) finalResultsPanel = CreateFinalResultsPanel(mainCanvas.transform);
            if (classificationModal == null) classificationModal = CreateClassificationModal(mainCanvas.transform);
            if (instructionsModal == null) instructionsModal = CreateInstructionsModal(mainCanvas.transform);
            if (recipeSwappedModal == null) recipeSwappedModal = CreateRecipeSwappedModal(mainCanvas.transform);
            if (foodInfoPanel == null) foodInfoPanel = CreateFoodInfoPanel(mainCanvas.transform);
        }

        private GameObject CreateFullPanel(string name, Transform parent, Color bgColor)
        {
            var panel = new GameObject(name);
            panel.transform.SetParent(parent, false);

            var rect = panel.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;

            var img = panel.AddComponent<Image>();
            img.color = bgColor;
            return panel;
        }

        private GameObject CreateMainMenuPanel(Transform parent)
        {
            var panel = CreateFullPanel("MainMenuPanel", parent, new Color(0.08f, 0.1f, 0.14f, 0.95f));

            // Header Banner
            var header = CreateImage("HeaderBanner", panel.transform, new Color(0.12f, 0.16f, 0.24f, 0.95f), new Vector2(0.5f, 0.88f), new Vector2(1100, 130));
            var hOutline = header.AddComponent<Outline>();
            hOutline.effectColor = new Color(0.3f, 0.5f, 0.7f, 0.5f);
            hOutline.effectDistance = new Vector2(1, -1);

            CreateText("GameTitle", header.transform, "NUTRIPLATE AR", 38, FontStyles.Bold, new Color(1f, 0.85f, 0.25f), new Vector2(0.5f, 0.70f), new Vector2(1000, 44));
            CreateText("GameSubtitle", header.transform, "Filipino Meal-Building Augmented Reality Serious Game", 16, FontStyles.Normal, Color.white, new Vector2(0.5f, 0.36f), new Vector2(1000, 26));
            CreateText("GameAgency", header.transform, "DOST-FNRI Pinggang Pinoy Nutrition Guidelines for Adolescents (Ages 13–18)", 13, FontStyles.Normal, new Color(0.55f, 0.82f, 0.98f), new Vector2(0.5f, 0.12f), new Vector2(1000, 22));

            // Primary Start Game Button (Large, bright green, impossible to miss)
            var primaryBtnObj = CreateButton("PrimaryPlayBtn", panel.transform, "PLAY GAME (Mission 1)", new Color(0.16f, 0.72f, 0.35f), new Vector2(0.5f, 0.74f), new Vector2(560, 68), () =>
            {
                MissionType target = MissionType.Mission1_BalancedMeal;
                if (!SaveManager.IsMissionCompleted(1)) target = MissionType.Mission1_BalancedMeal;
                else if (SaveManager.IsMissionUnlocked(2) && !SaveManager.IsMissionCompleted(2)) target = MissionType.Mission2_MissingGroup;
                else if (SaveManager.IsMissionUnlocked(3) && !SaveManager.IsMissionCompleted(3)) target = MissionType.Mission3_BudgetChallenge;
                else target = MissionType.Mission1_BalancedMeal;

                GameManager.Instance.StartGame(target);
            }, GetUISprite("icon_play"), 30f);

            primaryPlayBtn = primaryBtnObj.GetComponent<Button>();
            primaryPlayBtnText = primaryBtnObj.GetComponentInChildren<TextMeshProUGUI>();
            if (primaryPlayBtnText != null)
            {
                primaryPlayBtnText.fontSize = 20;
            }

            var pOutline = primaryBtnObj.AddComponent<Outline>();
            pOutline.effectColor = new Color(0.95f, 0.85f, 0.3f, 0.9f);
            pOutline.effectDistance = new Vector2(2, -2);

            // Mission Selection List Section
            CreateText("MissionListTitle", panel.transform, "SELECT A MISSION TO PLAY:", 16, FontStyles.Bold, new Color(0.85f, 0.9f, 0.95f), new Vector2(0.5f, 0.64f), new Vector2(860, 28));

            var scrollContainer = new GameObject("MissionListScroll");
            scrollContainer.transform.SetParent(panel.transform, false);
            var scrollRect = scrollContainer.AddComponent<RectTransform>();
            scrollRect.anchorMin = new Vector2(0.5f, 0.5f);
            scrollRect.anchorMax = new Vector2(0.5f, 0.5f);
            scrollRect.pivot = new Vector2(0.5f, 0.5f);
            scrollRect.anchoredPosition = new Vector2(0, -30f);
            scrollRect.sizeDelta = new Vector2(880, 310);

            var vlg = scrollContainer.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 14;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childForceExpandWidth = false;
            vlg.childForceExpandHeight = false;
            missionListContainer = scrollContainer.transform;

            // Bottom Navigation Bar
            CreateButton("InstructionsBtn", panel.transform, "HOW TO PLAY", new Color(0.2f, 0.52f, 0.75f), new Vector2(0.28f, 0.10f), new Vector2(230, 54), () => ToggleInstructions(true), GetUISprite("icon_book"), 26f);

            CreateButton("ResetProgressBtn", panel.transform, "RESET PROGRESS", new Color(0.85f, 0.45f, 0.15f), new Vector2(0.50f, 0.10f), new Vector2(240, 54), () =>
            {
                SaveManager.ResetProgress();
                if (ScoreManager.Instance != null)
                {
                    ScoreManager.Instance.ResetSessionScore();
                }
                RefreshMainMenu();
                ShowToast("Progress reset! All missions set to fresh state.");
            }, GetUISprite("icon_retry"), 26f);

            CreateButton("QuitBtn", panel.transform, "EXIT", new Color(0.7f, 0.25f, 0.25f), new Vector2(0.72f, 0.10f), new Vector2(190, 54), () => Application.Quit(), GetUISprite("icon_exit"), 26f);

            return panel;
        }

        private GameObject CreateScanningPanel(Transform parent)
        {
            var panel = CreateFullPanel("ScanningPanel", parent, Color.clear);

            var topBanner = CreateImage("TopBanner", panel.transform, new Color(0.1f, 0.15f, 0.2f, 0.88f), new Vector2(0.5f, 0.90f), new Vector2(900, 90));
            scanningStatusText = CreateText("StatusText", topBanner.transform, ARManager.MSG_SCANNING, 18, FontStyles.Bold, Color.white, new Vector2(0.5f, 0.5f), new Vector2(860, 80));

            // Central Game Mat Requirement & Instructions Card
            var centerCard = CreateImage("ScanningGuideCard", panel.transform, new Color(0.08f, 0.12f, 0.18f, 0.94f), new Vector2(0.5f, 0.52f), new Vector2(760, 320));
            var cardOutline = centerCard.AddComponent<Outline>();
            cardOutline.effectColor = new Color(0.35f, 0.75f, 0.95f, 0.85f);
            cardOutline.effectDistance = new Vector2(2, -2);

            var guideTitle = CreateText("GuideTitle", centerCard.transform, "NUTRIPLATE AR GAME MAT REQUIRED", 20, FontStyles.Bold, new Color(1f, 0.85f, 0.35f), new Vector2(0.5f, 0.84f), new Vector2(720, 44));
            guideTitle.alignment = TextAlignmentOptions.Center;

            string guideMsg = "Please detect your printed Game Mat before the game and plate can start:\n\n" +
                              "1. Lay the printed <b>NutriPlate AR Game Mat</b> flat on a table in good light.\n" +
                              "2. Aim your camera steadily at the circular plate printed on the mat.\n" +
                              "3. The virtual plate and food options will unlock automatically once detected!";

            var guideBody = CreateText("GuideBody", centerCard.transform, guideMsg, 14.5f, FontStyles.Normal, Color.white, new Vector2(0.5f, 0.44f), new Vector2(700, 150));
            guideBody.alignment = TextAlignmentOptions.TopLeft;

            var tipTxt = CreateText("GuideTip", centerCard.transform, "Hold your device steady ~30 to 50 cm directly above the plate mat.", 14, FontStyles.Normal, new Color(0.5f, 0.9f, 0.75f), new Vector2(0.5f, 0.12f), new Vector2(700, 32));
            tipTxt.alignment = TextAlignmentOptions.Center;

            CreateButton("BackBtn", panel.transform, "BACK", new Color(0.3f, 0.3f, 0.35f, 0.85f), new Vector2(0.10f, 0.90f), new Vector2(140, 50), () => GameManager.Instance.ReturnToMainMenu(), GetUISprite("icon_back"), 24f);

#if UNITY_EDITOR
            CreateButton("SimulateMatBtn", panel.transform, "SIMULATE GAME MAT (or press 'T')", new Color(0.18f, 0.55f, 0.35f, 0.92f), new Vector2(0.5f, 0.16f), new Vector2(380, 56), () =>
            {
                if (ARManager.Instance != null)
                {
                    ARManager.Instance.EnableEditorSimulation(true);
                }
                if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Scanning)
                {
                    GameManager.Instance.StartMission(GameManager.Instance.SelectedMission);
                }
            });
#endif

            return panel;
        }

        private GameObject CreateGameplayPanel(Transform parent)
        {
            var panel = CreateFullPanel("GameplayPanel", parent, Color.clear);

            // Top HUD Banner across full width
            var hudTop = new GameObject("HUDTop");
            hudTop.transform.SetParent(panel.transform, false);
            var hudRect = hudTop.AddComponent<RectTransform>();
            hudRect.anchorMin = new Vector2(0f, 1f);
            hudRect.anchorMax = new Vector2(1f, 1f);
            hudRect.pivot = new Vector2(0.5f, 1f);
            hudRect.anchoredPosition = Vector2.zero;
            hudRect.sizeDelta = new Vector2(0, 116);

            var hudImg = hudTop.AddComponent<Image>();
            hudImg.color = new Color(0.1f, 0.12f, 0.16f, 0.94f);

            // Exit button on left of HUD with recognizable icon
            var menuBtnObj = CreateButton("MenuBtn", hudTop.transform, "EXIT", new Color(0.35f, 0.4f, 0.45f, 0.9f), new Vector2(0f, 0.5f), new Vector2(120, 50), () => GameManager.Instance.ReturnToMainMenu(), GetUISprite("icon_exit"), 24f);
            var mRect = menuBtnObj.GetComponent<RectTransform>();
            mRect.anchoredPosition = new Vector2(80, 0);

            // Mission Title and Instructions on left-center with generous spacing
            var titleObj = new GameObject("MissionTitle");
            titleObj.transform.SetParent(hudTop.transform, false);
            var mtRect = titleObj.AddComponent<RectTransform>();
            mtRect.anchorMin = new Vector2(0f, 0.5f);
            mtRect.anchorMax = new Vector2(0f, 0.5f);
            mtRect.pivot = new Vector2(0f, 0.5f);
            mtRect.anchoredPosition = new Vector2(160, 28);
            mtRect.sizeDelta = new Vector2(900, 34);
            missionTitleText = titleObj.AddComponent<TextMeshProUGUI>();
            if (uiTMPFont != null) missionTitleText.font = uiTMPFont;
            missionTitleText.fontSize = 20;
            missionTitleText.fontStyle = FontStyles.Bold;
            missionTitleText.color = Color.yellow;
            missionTitleText.alignment = TextAlignmentOptions.MidlineLeft;
            missionTitleText.text = "Mission 1: The Meal Planner";
            missionTitleText.raycastTarget = false;

            var instObj = new GameObject("MissionInstructions");
            instObj.transform.SetParent(hudTop.transform, false);
            var miRect = instObj.AddComponent<RectTransform>();
            miRect.anchorMin = new Vector2(0f, 0.5f);
            miRect.anchorMax = new Vector2(0f, 0.5f);
            miRect.pivot = new Vector2(0f, 0.5f);
            miRect.anchoredPosition = new Vector2(160, -20);
            miRect.sizeDelta = new Vector2(900, 66);
            missionInstructionsText = instObj.AddComponent<TextMeshProUGUI>();
            if (uiTMPFont != null) missionInstructionsText.font = uiTMPFont;
            missionInstructionsText.fontSize = 13.5f;
            missionInstructionsText.fontStyle = FontStyles.Normal;
            missionInstructionsText.color = new Color(0.92f, 0.95f, 1f);
            missionInstructionsText.alignment = TextAlignmentOptions.TopLeft;
            missionInstructionsText.text = "Select Go, Grow, and Glow foods to balance your plate.";
            missionInstructionsText.raycastTarget = false;
            missionInstructionsText.enableWordWrapping = true;
            missionInstructionsText.lineSpacing = 4f;

            // Hint Button (Mission 2)
            var hintBtnObj = CreateButton("HintBtn", hudTop.transform, "NEED A HINT? (1/3)", new Color(0.85f, 0.55f, 0.15f), new Vector2(0.62f, 0.5f), new Vector2(220, 48), () => HandleRevealHintClicked(), GetUISprite("icon_hint"), 24f);
            hintBtn = hintBtnObj.GetComponent<Button>();
            hintBtnText = hintBtnObj.GetComponentInChildren<TextMeshProUGUI>();
            hintBtn.gameObject.SetActive(false);

            // Budget Badge (Mission 3)
            budgetBadgeObj = new GameObject("BudgetBadge");
            budgetBadgeObj.transform.SetParent(hudTop.transform, false);
            var bbRect = budgetBadgeObj.AddComponent<RectTransform>();
            bbRect.anchorMin = new Vector2(0.62f, 0.5f);
            bbRect.anchorMax = new Vector2(0.62f, 0.5f);
            bbRect.pivot = new Vector2(0.5f, 0.5f);
            bbRect.sizeDelta = new Vector2(225, 46);
            var bbImg = budgetBadgeObj.AddComponent<Image>();
            bbImg.color = new Color(0.15f, 0.18f, 0.25f, 0.95f);
            var bbOutline = budgetBadgeObj.AddComponent<Outline>();
            bbOutline.effectColor = new Color(0.95f, 0.8f, 0.25f, 0.7f);
            bbOutline.effectDistance = new Vector2(1.5f, -1.5f);

            var cIconObj = new GameObject("CoinIcon");
            cIconObj.transform.SetParent(budgetBadgeObj.transform, false);
            var ciRect = cIconObj.AddComponent<RectTransform>();
            ciRect.anchorMin = new Vector2(0f, 0.5f);
            ciRect.anchorMax = new Vector2(0f, 0.5f);
            ciRect.pivot = new Vector2(0.5f, 0.5f);
            ciRect.anchoredPosition = new Vector2(22f, 0f);
            ciRect.sizeDelta = new Vector2(28f, 28f);
            var ciImg = cIconObj.AddComponent<Image>();
            ciImg.sprite = GetUISprite("icon_coin");
            ciImg.preserveAspect = true;
            ciImg.raycastTarget = false;

            var bTextObj = new GameObject("Text");
            bTextObj.transform.SetParent(budgetBadgeObj.transform, false);
            var btRect = bTextObj.AddComponent<RectTransform>();
            btRect.anchorMin = new Vector2(0f, 0f);
            btRect.anchorMax = new Vector2(1f, 1f);
            btRect.offsetMin = new Vector2(40f, 0f);
            btRect.offsetMax = new Vector2(-6f, 0f);

            budgetText = bTextObj.AddComponent<TextMeshProUGUI>();
            if (uiTMPFont != null) budgetText.font = uiTMPFont;
            budgetText.fontSize = 15;
            budgetText.fontStyle = FontStyles.Bold;
            budgetText.color = Color.yellow;
            budgetText.alignment = TextAlignmentOptions.MidlineLeft;
            budgetText.text = "BUDGET: 0 / 26 COINS";
            budgetText.raycastTarget = false;
            budgetBadgeObj.SetActive(false);

            // Score Badge on right with polished visual styling
            var scoreObj = new GameObject("ScoreBadge");
            scoreObj.transform.SetParent(hudTop.transform, false);
            var scRect = scoreObj.AddComponent<RectTransform>();
            scRect.anchorMin = new Vector2(0.79f, 0.5f);
            scRect.anchorMax = new Vector2(0.79f, 0.5f);
            scRect.pivot = new Vector2(0.5f, 0.5f);
            scRect.sizeDelta = new Vector2(195, 46);

            var scBg = scoreObj.AddComponent<Image>();
            scBg.color = new Color(0.18f, 0.16f, 0.08f, 0.95f);
            var scOutline = scoreObj.AddComponent<Outline>();
            scOutline.effectColor = new Color(0.95f, 0.8f, 0.25f, 0.85f);
            scOutline.effectDistance = new Vector2(1.5f, -1.5f);

            var sIconObj = new GameObject("StarIcon");
            sIconObj.transform.SetParent(scoreObj.transform, false);
            var siRect = sIconObj.AddComponent<RectTransform>();
            siRect.anchorMin = new Vector2(0f, 0.5f);
            siRect.anchorMax = new Vector2(0f, 0.5f);
            siRect.pivot = new Vector2(0.5f, 0.5f);
            siRect.anchoredPosition = new Vector2(22f, 0f);
            siRect.sizeDelta = new Vector2(28f, 28f);
            var siImg = sIconObj.AddComponent<Image>();
            siImg.sprite = GetUISprite("icon_star");
            siImg.preserveAspect = true;
            siImg.raycastTarget = false;

            var scoreTextObj = new GameObject("Text");
            scoreTextObj.transform.SetParent(scoreObj.transform, false);
            var stRect = scoreTextObj.AddComponent<RectTransform>();
            stRect.anchorMin = new Vector2(0f, 0f);
            stRect.anchorMax = new Vector2(1f, 1f);
            stRect.offsetMin = new Vector2(40f, 0f);
            stRect.offsetMax = new Vector2(-6f, 0f);

            scoreText = scoreTextObj.AddComponent<TextMeshProUGUI>();
            if (uiTMPFont != null) scoreText.font = uiTMPFont;
            scoreText.fontSize = 16;
            scoreText.fontStyle = FontStyles.Bold;
            scoreText.color = new Color(1f, 0.90f, 0.35f);
            scoreText.alignment = TextAlignmentOptions.MidlineLeft;
            scoreText.text = "SCORE: 0 PTS";
            scoreText.raycastTarget = false;

            // Submit Meal Button on far right
            CreateButton("SubmitBtn", hudTop.transform, "SUBMIT MEAL", new Color(0.2f, 0.72f, 0.35f), new Vector2(0.92f, 0.5f), new Vector2(170, 50), () => GameManager.Instance.SubmitMeal(), GetUISprite("icon_check"), 24f);

            // Recipe HUD container for Mission 3 with de-cramped height and spacing
            recipeHudContainer = new GameObject("RecipeHud");
            recipeHudContainer.transform.SetParent(panel.transform, false);
            var rRect = recipeHudContainer.AddComponent<RectTransform>();
            rRect.anchorMin = new Vector2(0.08f, 1f);
            rRect.anchorMax = new Vector2(0.92f, 1f);
            rRect.pivot = new Vector2(0.5f, 1f);
            rRect.anchoredPosition = new Vector2(0, -120f);
            rRect.sizeDelta = new Vector2(0, 72);

            var rImg = recipeHudContainer.AddComponent<Image>();
            rImg.color = new Color(0.12f, 0.18f, 0.26f, 0.94f);

            recipeTitleText = CreateText("RecipeTitle", recipeHudContainer.transform, "Recipe: Tortang Talong", 16, FontStyles.Bold, Color.yellow, new Vector2(0.20f, 0.5f), new Vector2(360, 36));
            recipeTitleText.alignment = TextAlignmentOptions.MidlineLeft;
            recipeDescText = CreateText("RecipeDesc", recipeHudContainer.transform, "", 14, FontStyles.Normal, Color.white, new Vector2(0.55f, 0.5f), new Vector2(460, 36));
            recipeDescText.alignment = TextAlignmentOptions.MidlineLeft;
            recipeChecklistText = CreateText("Checklist", recipeHudContainer.transform, "", 14, FontStyles.Normal, Color.white, new Vector2(0.55f, 0.5f), new Vector2(480, 56));
            recipeChecklistText.alignment = TextAlignmentOptions.MidlineLeft;
            recipeChecklistText.gameObject.SetActive(false);

            var checkToggleObj = CreateButton("ToggleChecklistBtn", recipeHudContainer.transform, "INGREDIENTS", new Color(0.25f, 0.5f, 0.7f), new Vector2(0.88f, 0.50f), new Vector2(195, 46), () => HandleToggleChecklistClicked(), GetUISprite("icon_checklist"), 22f);
            checklistToggleBtn = checkToggleObj.GetComponent<Button>();
            checklistToggleBtnText = checkToggleObj.GetComponentInChildren<TextMeshProUGUI>();

            recipeHudContainer.SetActive(false);

            // Tracking Warning Banner
            trackingWarningBanner = CreateImage("TrackingWarningBanner", panel.transform, new Color(0.85f, 0.22f, 0.2f, 0.94f), new Vector2(0.5f, 1f), new Vector2(920, 54));
            var twRect = trackingWarningBanner.GetComponent<RectTransform>();
            twRect.pivot = new Vector2(0.5f, 1f);
            twRect.anchoredPosition = new Vector2(0, -100f);

            var twIcon = new GameObject("WarnIcon");
            twIcon.transform.SetParent(trackingWarningBanner.transform, false);
            var twiRect = twIcon.AddComponent<RectTransform>();
            twiRect.anchorMin = new Vector2(0f, 0.5f);
            twiRect.anchorMax = new Vector2(0f, 0.5f);
            twiRect.pivot = new Vector2(0.5f, 0.5f);
            twiRect.anchoredPosition = new Vector2(30f, 0f);
            twiRect.sizeDelta = new Vector2(30f, 30f);
            var twiImg = twIcon.AddComponent<Image>();
            twiImg.sprite = GetUISprite("icon_warning");
            twiImg.preserveAspect = true;
            twiImg.raycastTarget = false;

            var twText = CreateText("WarningText", trackingWarningBanner.transform, "Plate not detected. Point your camera at the Game Mat.", 16, FontStyles.Bold, Color.white, new Vector2(0.52f, 0.5f), new Vector2(820, 38));
            twText.alignment = TextAlignmentOptions.MidlineLeft;
            trackingWarningBanner.SetActive(false);

            // Toast Notification Banner
            toastBannerObj = CreateImage("ToastBanner", panel.transform, new Color(0.1f, 0.14f, 0.22f, 0.96f), new Vector2(0.5f, 0.78f), new Vector2(760, 54));
            var toastOutline = toastBannerObj.AddComponent<Outline>();
            toastOutline.effectColor = new Color(0.95f, 0.8f, 0.3f);
            toastOutline.effectDistance = new Vector2(1.5f, -1.5f);
            toastText = CreateText("ToastText", toastBannerObj.transform, "Notification message", 15, FontStyles.Bold, Color.white, new Vector2(0.5f, 0.5f), new Vector2(720, 44));
            toastBannerObj.SetActive(false);

            // Placed Foods Tray (Left Side)
            var trayObj = CreateImage("PlacedFoodsTray", panel.transform, new Color(0.1f, 0.12f, 0.16f, 0.88f), new Vector2(0f, 0.5f), new Vector2(240, 330));
            var trRect = trayObj.GetComponent<RectTransform>();
            trRect.pivot = new Vector2(0f, 0.5f);
            trRect.anchoredPosition = new Vector2(18f, -20f);

            var trayOutline = trayObj.AddComponent<Outline>();
            trayOutline.effectColor = new Color(0.3f, 0.5f, 0.7f, 0.5f);
            trayOutline.effectDistance = new Vector2(1.5f, -1.5f);

            CreateText("TrayTitle", trayObj.transform, "FOODS ON PLATE", 14, FontStyles.Bold, new Color(0.95f, 0.85f, 0.3f), new Vector2(0.5f, 0.93f), new Vector2(220, 26));

            var trayScroll = new GameObject("TrayScroll");
            trayScroll.transform.SetParent(trayObj.transform, false);
            var tsRect = trayScroll.AddComponent<RectTransform>();
            tsRect.anchorMin = new Vector2(0.04f, 0.18f);
            tsRect.anchorMax = new Vector2(0.96f, 0.86f);
            tsRect.sizeDelta = Vector2.zero;

            var tsVlg = trayScroll.AddComponent<VerticalLayoutGroup>();
            tsVlg.spacing = 6;
            tsVlg.childAlignment = TextAnchor.UpperCenter;
            tsVlg.childForceExpandWidth = true;
            tsVlg.childForceExpandHeight = false;
            plateItemsContainer = trayScroll.transform;

            CreateButton("ClearPlateBtn", trayObj.transform, "CLEAR UNLOCKED", new Color(0.65f, 0.3f, 0.3f), new Vector2(0.5f, 0.08f), new Vector2(200, 34), () =>
            {
                bool clearLocked = MissionManager.Instance == null || MissionManager.Instance.CurrentMission != MissionType.Mission2_MissingGroup;
                PlateManager.Instance?.ClearPlate(clearLocked);
                RefreshGameplayPlateDisplay();
                RefreshInventoryDrawer();
                ShowToast("Cleared plate items.");
            });

            // Unified Pull-Up Bottom Inventory Drawer
            var drawerObj = new GameObject("InventoryDrawer");
            drawerObj.transform.SetParent(panel.transform, false);
            inventoryDrawerRect = drawerObj.AddComponent<RectTransform>();
            inventoryDrawerRect.anchorMin = new Vector2(0.5f, 0f);
            inventoryDrawerRect.anchorMax = new Vector2(0.5f, 0f);
            inventoryDrawerRect.pivot = new Vector2(0.5f, 0f);
            inventoryDrawerRect.sizeDelta = new Vector2(1100, DRAWER_EXPANDED_HEIGHT);

            var drawerBg = drawerObj.AddComponent<Image>();
            drawerBg.color = new Color(0.08f, 0.10f, 0.15f, 0.96f);

            var drawerOutline = drawerObj.AddComponent<Outline>();
            drawerOutline.effectColor = new Color(0.35f, 0.65f, 0.85f, 0.7f);
            drawerOutline.effectDistance = new Vector2(2, 2);

            // Pull-Up Handle / Header Button (Taller and easier to grab on mobile)
            var handleBtnObj = CreateButton("DrawerHandleBtn", drawerObj.transform, "FOOD INVENTORY (16) - TAP TO OPEN", new Color(0.14f, 0.18f, 0.26f, 0.95f), new Vector2(0.5f, 1f), new Vector2(1100, 52), () => ToggleDrawer(), GetUISprite("icon_plate"), 28f);
            var dhr = handleBtnObj.GetComponent<RectTransform>();
            dhr.pivot = new Vector2(0.5f, 1f);
            dhr.anchoredPosition = Vector2.zero;
            drawerHandleText = handleBtnObj.GetComponentInChildren<TextMeshProUGUI>();
            if (drawerHandleText != null) drawerHandleText.fontSize = 16f;
            drawerHandleIconImage = handleBtnObj.transform.Find("Icon")?.GetComponent<Image>();

            // Viewport for food shelf
            var scrollArea = new GameObject("ScrollViewport");
            scrollArea.transform.SetParent(drawerObj.transform, false);
            inventoryScrollViewport = scrollArea;
            var saRect = scrollArea.AddComponent<RectTransform>();
            saRect.anchorMin = Vector2.zero;
            saRect.anchorMax = Vector2.one;
            saRect.offsetMax = new Vector2(-10, -56); // Below taller handle
            saRect.offsetMin = new Vector2(10, 24);  // Above bottom horizontal slider!

            var scrollRectComponent = scrollArea.AddComponent<ScrollRect>();
            scrollRectComponent.horizontal = true;
            scrollRectComponent.vertical = false;
            scrollRectComponent.movementType = ScrollRect.MovementType.Elastic;
            scrollRectComponent.elasticity = 0.1f;
            scrollRectComponent.inertia = true;
            scrollRectComponent.decelerationRate = 0.135f;
            scrollRectComponent.scrollSensitivity = 40f; // Fast, responsive scrolling!

            var mask = scrollArea.AddComponent<RectMask2D>();

            // Food shelf container inside scroll
            var foodShelf = new GameObject("FoodShelf");
            foodShelf.transform.SetParent(scrollArea.transform, false);
            var shelfRect = foodShelf.AddComponent<RectTransform>();
            shelfRect.anchorMin = new Vector2(0, 0);
            shelfRect.anchorMax = new Vector2(0, 1);
            shelfRect.pivot = new Vector2(0, 0.5f);
            shelfRect.sizeDelta = new Vector2(1850, 0);

            var hlg = foodShelf.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 14;
            hlg.padding = new RectOffset(16, 16, 6, 6);
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;

            var csf = foodShelf.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRectComponent.content = shelfRect;
            foodButtonsContainer = foodShelf.transform;
            inventoryScrollRect = scrollRectComponent;

            // Horizontal Slider Scrollbar at bottom of drawer!
            inventoryScrollbar = CreateHorizontalScrollbar(drawerObj.transform, new Vector2(0.02f, 0f), new Vector2(0.98f, 0f), new Vector2(0, 16));
            scrollRectComponent.horizontalScrollbar = isDrawerExpanded ? inventoryScrollbar : null;
            scrollRectComponent.horizontalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            if (inventoryScrollbar != null)
            {
                inventoryScrollbar.gameObject.SetActive(isDrawerExpanded);
                inventoryScrollbar.transform.localScale = isDrawerExpanded ? Vector3.one : Vector3.zero;
            }

            return panel;
        }

        private Scrollbar CreateHorizontalScrollbar(Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 size)
        {
            var sbObj = new GameObject("DrawerHorizontalScrollbar");
            sbObj.transform.SetParent(parent, false);

            var sbRect = sbObj.AddComponent<RectTransform>();
            sbRect.anchorMin = anchorMin;
            sbRect.anchorMax = anchorMax;
            sbRect.pivot = new Vector2(0.5f, 0f);
            sbRect.anchoredPosition = new Vector2(0, 5f);
            sbRect.sizeDelta = size;

            var bgImg = sbObj.AddComponent<Image>();
            bgImg.color = new Color(0.12f, 0.16f, 0.22f, 0.95f);

            var slidingArea = new GameObject("SlidingArea");
            slidingArea.transform.SetParent(sbObj.transform, false);
            var saRect = slidingArea.AddComponent<RectTransform>();
            saRect.anchorMin = Vector2.zero;
            saRect.anchorMax = Vector2.one;
            saRect.sizeDelta = new Vector2(-12, -4);

            var handle = new GameObject("Handle");
            handle.transform.SetParent(slidingArea.transform, false);
            var hRect = handle.AddComponent<RectTransform>();
            hRect.anchorMin = Vector2.zero;
            hRect.anchorMax = Vector2.one;
            hRect.sizeDelta = Vector2.zero;

            var hImg = handle.AddComponent<Image>();
            hImg.color = new Color(0.2f, 0.75f, 0.95f, 0.95f); // bright cyan handle

            var outline = handle.AddComponent<Outline>();
            outline.effectColor = new Color(0.95f, 0.85f, 0.3f, 0.8f);
            outline.effectDistance = new Vector2(1, -1);

            var scrollbar = sbObj.AddComponent<Scrollbar>();
            scrollbar.targetGraphic = hImg;
            scrollbar.handleRect = hRect;
            scrollbar.direction = Scrollbar.Direction.LeftToRight;

            return scrollbar;
        }

        private GameObject CreateClassificationModal(Transform parent)
        {
            var modal = CreateFullPanel("ClassificationModal", parent, new Color(0, 0, 0, 0.85f));

            var card = CreateImage("ModalCard", modal.transform, new Color(0.12f, 0.16f, 0.24f, 0.98f), new Vector2(0.5f, 0.5f), new Vector2(740, 500));
            var cardOutline = card.AddComponent<Outline>();
            cardOutline.effectColor = new Color(0.95f, 0.8f, 0.3f);
            cardOutline.effectDistance = new Vector2(2, -2);

            CreateText("Header", card.transform, "PINGGANG PINOY CLASSIFICATION", 24, FontStyles.Bold, Color.yellow, new Vector2(0.5f, 0.90f), new Vector2(680, 40));

            // Food Icon + Food Title Container
            var titleContainer = new GameObject("FoodTitleContainer");
            titleContainer.transform.SetParent(card.transform, false);
            var tcRect = titleContainer.AddComponent<RectTransform>();
            tcRect.anchorMin = new Vector2(0.5f, 0.76f);
            tcRect.anchorMax = new Vector2(0.5f, 0.76f);
            tcRect.pivot = new Vector2(0.5f, 0.5f);
            tcRect.sizeDelta = new Vector2(500, 56);

            var iconObj = new GameObject("FoodIcon");
            iconObj.transform.SetParent(titleContainer.transform, false);
            var iconRect = iconObj.AddComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0f, 0.5f);
            iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.anchoredPosition = new Vector2(28f, 0f);
            iconRect.sizeDelta = new Vector2(50f, 50f);
            classFoodIconImage = iconObj.AddComponent<Image>();
            classFoodIconImage.preserveAspect = true;
            classFoodIconImage.raycastTarget = false;

            var titleTextObj = new GameObject("FoodTitleText");
            titleTextObj.transform.SetParent(titleContainer.transform, false);
            var ttRect = titleTextObj.AddComponent<RectTransform>();
            ttRect.anchorMin = new Vector2(0f, 0f);
            ttRect.anchorMax = new Vector2(1f, 1f);
            ttRect.offsetMin = new Vector2(64f, 0f);
            ttRect.offsetMax = Vector2.zero;

            classFoodTitleText = titleTextObj.AddComponent<TextMeshProUGUI>();
            if (uiTMPFont != null) classFoodTitleText.font = uiTMPFont;
            classFoodTitleText.fontSize = 26;
            classFoodTitleText.fontStyle = FontStyles.Bold;
            classFoodTitleText.color = Color.white;
            classFoodTitleText.alignment = TextAlignmentOptions.MidlineLeft;
            classFoodTitleText.raycastTarget = false;

            classQuestionText = CreateText("Question", card.transform, "Which Pinggang Pinoy food group does this food belong to?", 16, FontStyles.Normal, new Color(0.85f, 0.9f, 1f), new Vector2(0.5f, 0.63f), new Vector2(660, 38));

            CreateButton("BtnGo", card.transform, "GO\n(Energy-Giving)", new Color(0.85f, 0.65f, 0.15f), new Vector2(0.20f, 0.45f), new Vector2(180, 76), () => SubmitClassification(FoodGroup.Go));
            CreateButton("BtnGrow", card.transform, "GROW\n(Body-Building)", new Color(0.85f, 0.3f, 0.25f), new Vector2(0.50f, 0.45f), new Vector2(180, 76), () => SubmitClassification(FoodGroup.Grow));
            CreateButton("BtnGlow", card.transform, "GLOW\n(Body-Regulating)", new Color(0.28f, 0.75f, 0.38f), new Vector2(0.80f, 0.45f), new Vector2(180, 76), () => SubmitClassification(FoodGroup.Glow));

            classFeedbackText = CreateText("Feedback", card.transform, "Choose the correct group to place this food on your plate.", 15, FontStyles.Normal, Color.white, new Vector2(0.5f, 0.23f), new Vector2(640, 60));

            CreateButton("CancelBtn", card.transform, "CANCEL", new Color(0.5f, 0.5f, 0.55f), new Vector2(0.5f, 0.08f), new Vector2(170, 48), () => CloseClassificationModal());

            modal.SetActive(false);
            return modal;
        }

        private GameObject CreateMissionResultsPanel(Transform parent)
        {
            var panel = CreateFullPanel("MissionResultsPanel", parent, new Color(0.05f, 0.08f, 0.12f, 0.90f));

            var card = CreateImage("ModalCard", panel.transform, new Color(0.12f, 0.16f, 0.24f, 0.98f), new Vector2(0.5f, 0.5f), new Vector2(820, 540));
            var cardOutline = card.AddComponent<Outline>();
            cardOutline.effectColor = new Color(0.35f, 0.75f, 0.95f);
            cardOutline.effectDistance = new Vector2(2, -2);

            resultHeaderStatusText = CreateText("HeaderStatus", card.transform, "MISSION COMPLETE!", 28, FontStyles.Bold, Color.green, new Vector2(0.5f, 0.88f), new Vector2(720, 46));

            // Star Images Container
            var starsRowObj = new GameObject("StarsRow");
            starsRowObj.transform.SetParent(card.transform, false);
            var srRect = starsRowObj.AddComponent<RectTransform>();
            srRect.anchorMin = new Vector2(0.5f, 0.75f);
            srRect.anchorMax = new Vector2(0.5f, 0.75f);
            srRect.pivot = new Vector2(0.5f, 0.5f);
            srRect.sizeDelta = new Vector2(240, 56);

            var srHlg = starsRowObj.AddComponent<HorizontalLayoutGroup>();
            srHlg.spacing = 18f;
            srHlg.childAlignment = TextAnchor.MiddleCenter;
            srHlg.childForceExpandWidth = false;
            srHlg.childForceExpandHeight = false;

            resultStarImages = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var sObj = new GameObject($"Star_{i}");
                sObj.transform.SetParent(starsRowObj.transform, false);
                var sRect = sObj.AddComponent<RectTransform>();
                sRect.sizeDelta = new Vector2(52, 52);
                var sImg = sObj.AddComponent<Image>();
                sImg.sprite = GetUISprite("icon_star");
                sImg.preserveAspect = true;
                sImg.raycastTarget = false;
                resultStarImages[i] = sImg;
            }

            resultStarsText = CreateText("Stars", card.transform, "3 OF 3 STARS EARNED", 15, FontStyles.Bold, new Color(1f, 0.88f, 0.2f), new Vector2(0.5f, 0.67f), new Vector2(400, 30));
            resultScoreText = CreateText("ScoreEarned", card.transform, "+90 Points Earned", 22, FontStyles.Bold, Color.white, new Vector2(0.5f, 0.58f), new Vector2(500, 38));
            resultFeedbackText = CreateText("Feedback", card.transform, "Great job! Your meal includes Go, Grow, and Glow foods.", 16, FontStyles.Normal, new Color(0.9f, 0.95f, 1f), new Vector2(0.5f, 0.38f), new Vector2(720, 110));
            resultFeedbackText.alignment = TextAlignmentOptions.TopLeft;

            retryBtnObj = CreateButton("RetryBtn", card.transform, "RETRY", new Color(0.85f, 0.4f, 0.25f), new Vector2(0.18f, 0.14f), new Vector2(180, 52), () => GameManager.Instance.RetryCurrentMission(), GetUISprite("icon_retry"), 24f);
            retryResultsBtn = retryBtnObj.GetComponent<Button>();

            tryAnotherBtnObj = CreateButton("TryAnotherBtn", card.transform, "TRY ANOTHER DISH", new Color(0.85f, 0.65f, 0.20f), new Vector2(0.50f, 0.14f), new Vector2(240, 52), () => GameManager.Instance.ChangeMission3RecipeAndRetry(), GetUISprite("icon_swap"), 24f);
            tryAnotherResultsBtn = tryAnotherBtnObj.GetComponent<Button>();
            tryAnotherBtnObj.SetActive(false);

            var menuBtnObj = CreateButton("MainMenuBtn", card.transform, "MAIN MENU", new Color(0.22f, 0.50f, 0.75f), new Vector2(0.50f, 0.14f), new Vector2(210, 52), () => GameManager.Instance.ReturnToMainMenu(), GetUISprite("icon_home"), 24f);
            mainMenuResultsBtn = menuBtnObj.GetComponent<Button>();

            var nextObj = CreateButton("NextBtn", card.transform, "NEXT MISSION", new Color(0.25f, 0.75f, 0.35f), new Vector2(0.82f, 0.14f), new Vector2(195, 52), () => GameManager.Instance.NextMission(), GetUISprite("icon_play"), 24f);
            nextMissionBtn = nextObj.GetComponent<Button>();

            return panel;
        }

        private GameObject CreateRecipeSwappedModal(Transform parent)
        {
            var modal = CreateFullPanel("RecipeSwappedModal", parent, new Color(0, 0, 0, 0.88f));

            var card = CreateImage("ModalCard", modal.transform, new Color(0.12f, 0.16f, 0.24f, 0.98f), new Vector2(0.5f, 0.5f), new Vector2(720, 460));
            var cardOutline = card.AddComponent<Outline>();
            cardOutline.effectColor = new Color(0.95f, 0.82f, 0.25f);
            cardOutline.effectDistance = new Vector2(2, -2);

            // Icon + Title
            var headerObj = new GameObject("HeaderTitle");
            headerObj.transform.SetParent(card.transform, false);
            var hRect = headerObj.AddComponent<RectTransform>();
            hRect.anchorMin = new Vector2(0.5f, 0.86f);
            hRect.anchorMax = new Vector2(0.5f, 0.86f);
            hRect.pivot = new Vector2(0.5f, 0.5f);
            hRect.sizeDelta = new Vector2(400, 48);

            var swapIconObj = new GameObject("SwapIcon");
            swapIconObj.transform.SetParent(headerObj.transform, false);
            var sRect = swapIconObj.AddComponent<RectTransform>();
            sRect.anchorMin = new Vector2(0f, 0.5f);
            sRect.anchorMax = new Vector2(0f, 0.5f);
            sRect.pivot = new Vector2(0.5f, 0.5f);
            sRect.anchoredPosition = new Vector2(24f, 0f);
            sRect.sizeDelta = new Vector2(36f, 36f);
            var sImg = swapIconObj.AddComponent<Image>();
            sImg.sprite = GetUISprite("icon_swap");
            sImg.preserveAspect = true;
            sImg.raycastTarget = false;

            var titleText = CreateText("Title", headerObj.transform, "RECIPE SWAPPED!", 26, FontStyles.Bold, Color.yellow, new Vector2(0.58f, 0.5f), new Vector2(320, 44));
            titleText.alignment = TextAlignmentOptions.MidlineLeft;

            string desc = "That recipe was a bit tricky, so we picked a fresh Filipino dish for you to master!\n\nTake your time, check your ingredient budget, and have fun cooking:";
            var descText = CreateText("Desc", card.transform, desc, 16, FontStyles.Normal, new Color(0.9f, 0.95f, 1f), new Vector2(0.5f, 0.62f), new Vector2(640, 84));
            descText.lineSpacing = 10f;

            recipeSwappedDishNameText = CreateText("NewDishName", card.transform, "Chicken Adobo with Rice & Tomato", 22, FontStyles.Bold, new Color(0.35f, 0.95f, 0.55f), new Vector2(0.5f, 0.38f), new Vector2(640, 42));

            CreateButton("CookBtn", card.transform, "LET'S COOK!", new Color(0.2f, 0.72f, 0.35f), new Vector2(0.50f, 0.16f), new Vector2(230, 54), () =>
            {
                modal.SetActive(false);
            }, GetUISprite("icon_cook"), 28f);

            modal.SetActive(false);
            return modal;
        }

        public void ShowRecipeSwappedModal(string newDishName)
        {
            if (recipeSwappedModal == null && mainCanvas != null)
            {
                recipeSwappedModal = CreateRecipeSwappedModal(mainCanvas.transform);
            }

            if (recipeSwappedModal != null)
            {
                if (recipeSwappedDishNameText != null)
                {
                    recipeSwappedDishNameText.text = newDishName;
                }
                recipeSwappedModal.SetActive(true);
            }
        }

        private GameObject CreateFinalResultsPanel(Transform parent)
        {
            var panel = CreateFullPanel("FinalResultsPanel", parent, new Color(0.06f, 0.09f, 0.14f, 0.97f));

            var card = CreateImage("FinalCard", panel.transform, new Color(0.12f, 0.15f, 0.22f, 0.98f), new Vector2(0.5f, 0.5f), new Vector2(1000, 620));
            var cardOutline = card.AddComponent<Outline>();
            cardOutline.effectColor = new Color(0.95f, 0.85f, 0.3f);
            cardOutline.effectDistance = new Vector2(2, -2);

            // Trophy + Title Header
            var titleBox = new GameObject("TitleBox");
            titleBox.transform.SetParent(card.transform, false);
            var tbRect = titleBox.AddComponent<RectTransform>();
            tbRect.anchorMin = new Vector2(0.5f, 0.94f);
            tbRect.anchorMax = new Vector2(0.5f, 0.94f);
            tbRect.pivot = new Vector2(0.5f, 0.5f);
            tbRect.sizeDelta = new Vector2(700, 44);

            var trophyObj = new GameObject("TrophyIcon");
            trophyObj.transform.SetParent(titleBox.transform, false);
            var trRect = trophyObj.AddComponent<RectTransform>();
            trRect.anchorMin = new Vector2(0f, 0.5f);
            trRect.anchorMax = new Vector2(0f, 0.5f);
            trRect.pivot = new Vector2(0.5f, 0.5f);
            trRect.anchoredPosition = new Vector2(24f, 0f);
            trRect.sizeDelta = new Vector2(36f, 36f);
            var trImg = trophyObj.AddComponent<Image>();
            trImg.sprite = GetUISprite("icon_trophy");
            trImg.preserveAspect = true;
            trImg.raycastTarget = false;

            var fTitle = CreateText("FinalTitle", titleBox.transform, "MABUHAY! NUTRITION RUN SUMMARY", 24, FontStyles.Bold, Color.yellow, new Vector2(0.54f, 0.5f), new Vector2(620, 38));
            fTitle.alignment = TextAlignmentOptions.MidlineLeft;

            finalStarsText = CreateText("FinalStars", card.transform, "9 / 9 Stars Earned · Pinggang Pinoy Champion", 19, FontStyles.Bold, new Color(1f, 0.88f, 0.35f), new Vector2(0.5f, 0.87f), new Vector2(900, 32));

            // Left Box: Statistics (width 450, height 400)
            var statsBox = CreateImage("StatsBox", card.transform, new Color(0.08f, 0.10f, 0.16f, 0.95f), new Vector2(0.26f, 0.50f), new Vector2(450, 400));
            var statsOutline = statsBox.AddComponent<Outline>();
            statsOutline.effectColor = new Color(0.35f, 0.65f, 0.85f, 0.5f);
            statsOutline.effectDistance = new Vector2(1.5f, -1.5f);

            finalStatsText = CreateText("StatsContent", statsBox.transform, "Run statistics loading...", 13, FontStyles.Normal, Color.white, new Vector2(0.5f, 0.5f), new Vector2(420, 370));
            finalStatsText.alignment = TextAlignmentOptions.TopLeft;
            finalStatsText.lineSpacing = 12f;

            // Right Box: Educational Summary (width 490, height 400)
            var summaryBox = CreateImage("SummaryBox", card.transform, new Color(0.08f, 0.10f, 0.16f, 0.95f), new Vector2(0.74f, 0.50f), new Vector2(490, 400));
            var sumOutline = summaryBox.AddComponent<Outline>();
            sumOutline.effectColor = new Color(0.95f, 0.8f, 0.25f, 0.5f);
            sumOutline.effectDistance = new Vector2(1.5f, -1.5f);

            finalSummaryText = CreateText("SummaryContent", summaryBox.transform, "Educational summary loading...", 12.5f, FontStyles.Normal, new Color(0.95f, 0.97f, 1f), new Vector2(0.5f, 0.5f), new Vector2(460, 370));
            finalSummaryText.alignment = TextAlignmentOptions.TopLeft;
            finalSummaryText.lineSpacing = 12f;

            // Action Buttons
            CreateButton("PlayAgainBtn", card.transform, "PLAY AGAIN", new Color(0.22f, 0.68f, 0.32f), new Vector2(0.35f, 0.08f), new Vector2(240, 52), () => GameManager.Instance.StartGame(MissionType.Mission1_BalancedMeal), GetUISprite("icon_retry"), 26f);
            CreateButton("MenuBtn", card.transform, "MAIN MENU", new Color(0.35f, 0.4f, 0.5f), new Vector2(0.65f, 0.08f), new Vector2(240, 52), () => GameManager.Instance.ReturnToMainMenu(), GetUISprite("icon_home"), 26f);

            return panel;
        }

        private GameObject CreateInstructionCard(Transform parent, string title, string content, Color bgColor, Color outlineColor, float height)
        {
            var card = new GameObject("Card_" + title);
            card.transform.SetParent(parent, false);

            var le = card.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;
            le.flexibleHeight = 0;

            var img = card.AddComponent<Image>();
            img.color = bgColor;

            var outl = card.AddComponent<Outline>();
            outl.effectColor = outlineColor;
            outl.effectDistance = new Vector2(1.5f, -1.5f);

            var vlg = card.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(14, 14, 8, 8);
            vlg.spacing = 3;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var titleObj = new GameObject("Title");
            titleObj.transform.SetParent(card.transform, false);
            var tTxt = titleObj.AddComponent<TextMeshProUGUI>();
            if (uiTMPFont != null) tTxt.font = uiTMPFont;
            tTxt.fontSize = 12f;
            tTxt.fontStyle = FontStyles.Bold;
            tTxt.color = Color.white;
            tTxt.text = title;
            tTxt.alignment = TextAlignmentOptions.MidlineLeft;
            tTxt.raycastTarget = false;
            var tle = titleObj.AddComponent<LayoutElement>();
            tle.preferredHeight = 18;

            var contentObj = new GameObject("Content");
            contentObj.transform.SetParent(card.transform, false);
            var cTxt = contentObj.AddComponent<TextMeshProUGUI>();
            if (uiTMPFont != null) cTxt.font = uiTMPFont;
            cTxt.fontSize = 10f;
            cTxt.fontStyle = FontStyles.Normal;
            cTxt.color = new Color(0.92f, 0.95f, 1f);
            cTxt.text = content;
            cTxt.alignment = TextAlignmentOptions.TopLeft;
            cTxt.enableWordWrapping = true;
            cTxt.lineSpacing = 1f;
            cTxt.raycastTarget = false;

            return card;
        }

        private GameObject CreateInstructionsModal(Transform parent)
        {
            var modal = CreateFullPanel("InstructionsModal", parent, new Color(0, 0, 0, 0.90f));

            var card = CreateImage("ModalCard", modal.transform, new Color(0.09f, 0.12f, 0.18f, 0.98f), new Vector2(0.5f, 0.5f), new Vector2(980, 660));
            var cardOutline = card.AddComponent<Outline>();
            cardOutline.effectColor = new Color(0.35f, 0.65f, 0.95f);
            cardOutline.effectDistance = new Vector2(2, -2);

            // Header Bar with Book Icon and Game Title
            var headBox = new GameObject("HeaderBox");
            headBox.transform.SetParent(card.transform, false);
            var hbRect = headBox.AddComponent<RectTransform>();
            hbRect.anchorMin = new Vector2(0.5f, 0.94f);
            hbRect.anchorMax = new Vector2(0.5f, 0.94f);
            hbRect.pivot = new Vector2(0.5f, 0.5f);
            hbRect.sizeDelta = new Vector2(900, 50);

            var bIconObj = new GameObject("BookIcon");
            bIconObj.transform.SetParent(headBox.transform, false);
            var biRect = bIconObj.AddComponent<RectTransform>();
            biRect.anchorMin = new Vector2(0f, 0.5f);
            biRect.anchorMax = new Vector2(0f, 0.5f);
            biRect.pivot = new Vector2(0.5f, 0.5f);
            biRect.anchoredPosition = new Vector2(24f, 0f);
            biRect.sizeDelta = new Vector2(36f, 36f);
            var biImg = bIconObj.AddComponent<Image>();
            biImg.sprite = GetUISprite("icon_book");
            biImg.preserveAspect = true;
            biImg.raycastTarget = false;

            var titleText = CreateText("Title", headBox.transform, "HOW TO PLAY NUTRIPLATE AR", 23, FontStyles.Bold, new Color(1f, 0.85f, 0.25f), new Vector2(0.5f, 0.68f), new Vector2(820, 32));
            titleText.alignment = TextAlignmentOptions.MidlineLeft;
            var subtText = CreateText("Subtitle", headBox.transform, "DOST-FNRI PINGGANG PINOY NUTRITION GUIDELINES FOR ADOLESCENTS", 11.5f, FontStyles.Normal, new Color(0.55f, 0.82f, 0.98f), new Vector2(0.5f, 0.20f), new Vector2(820, 22));
            subtText.alignment = TextAlignmentOptions.MidlineLeft;

            // Top Divider
            CreateImage("TopDivider", card.transform, new Color(0.35f, 0.55f, 0.85f, 0.45f), new Vector2(0.5f, 0.88f), new Vector2(930, 2));

            // Left Column: Food Groups
            var leftCol = new GameObject("FoodGroupsCol");
            leftCol.transform.SetParent(card.transform, false);
            var lcRect = leftCol.AddComponent<RectTransform>();
            lcRect.anchorMin = new Vector2(0.025f, 0.12f);
            lcRect.anchorMax = new Vector2(0.485f, 0.865f);
            lcRect.sizeDelta = Vector2.zero;

            var lcVlg = leftCol.AddComponent<VerticalLayoutGroup>();
            lcVlg.spacing = 10;
            lcVlg.childControlWidth = true;
            lcVlg.childControlHeight = true;
            lcVlg.childForceExpandWidth = true;
            lcVlg.childForceExpandHeight = false;

            var lcHead = CreateText("ColHeader", leftCol.transform, "FOOD GROUP POWER-UPS", 13f, FontStyles.Bold, new Color(1f, 0.85f, 0.25f), new Vector2(0.5f, 0.5f), new Vector2(440, 20));
            lcHead.alignment = TextAlignmentOptions.MidlineLeft;
            var hLe1 = lcHead.gameObject.AddComponent<LayoutElement>();
            hLe1.minHeight = 20;
            hLe1.preferredHeight = 20;
            hLe1.flexibleHeight = 0;

            CreateInstructionCard(leftCol.transform, "<color=#FFE066>GO (Energy-Giving)</color>", "Rice, Corn, Sweet Potato\nCarbohydrates provide fuel and daily energy to play and learn.", new Color(0.85f, 0.65f, 0.15f, 0.20f), new Color(0.95f, 0.75f, 0.20f, 0.75f), 104);
            CreateInstructionCard(leftCol.transform, "<color=#FF7766>GROW (Body-Building)</color>", "Fish, Chicken, Eggs, Tofu\nProtein builds strong muscles, healthy bones, and repairs tissues.", new Color(0.85f, 0.30f, 0.25f, 0.20f), new Color(0.95f, 0.40f, 0.35f, 0.75f), 104);
            CreateInstructionCard(leftCol.transform, "<color=#66FF88>GLOW (Body-Regulating)</color>", "Veggies & Fruits (Cabbage, Tomato, Banana)\nVitamins and minerals that protect your body and keep you healthy.", new Color(0.25f, 0.72f, 0.35f, 0.20f), new Color(0.35f, 0.85f, 0.45f, 0.75f), 104);
            CreateInstructionCard(leftCol.transform, "<color=#FFAA44>TREATS (Enjoy in Moderation)</color>", "Chips, Soda, Sweets, Fries\nExtra sugars, fats, and salt. Enjoy as occasional small treats!", new Color(0.85f, 0.45f, 0.15f, 0.18f), new Color(0.95f, 0.55f, 0.25f, 0.75f), 104);

            // Right Column: How to Play Steps
            var rightCol = new GameObject("StepsCol");
            rightCol.transform.SetParent(card.transform, false);
            var rcRect = rightCol.AddComponent<RectTransform>();
            rcRect.anchorMin = new Vector2(0.515f, 0.12f);
            rcRect.anchorMax = new Vector2(0.975f, 0.865f);
            rcRect.sizeDelta = Vector2.zero;

            var rcVlg = rightCol.AddComponent<VerticalLayoutGroup>();
            rcVlg.spacing = 14;
            rcVlg.childControlWidth = true;
            rcVlg.childControlHeight = true;
            rcVlg.childForceExpandWidth = true;
            rcVlg.childForceExpandHeight = false;

            var rcHead = CreateText("ColHeader", rightCol.transform, "HOW TO PLAY IN 3 STEPS", 13f, FontStyles.Bold, new Color(0.4f, 0.85f, 1f), new Vector2(0.5f, 0.5f), new Vector2(440, 20));
            rcHead.alignment = TextAlignmentOptions.MidlineLeft;
            var hLe2 = rcHead.gameObject.AddComponent<LayoutElement>();
            hLe2.minHeight = 20;
            hLe2.preferredHeight = 20;
            hLe2.flexibleHeight = 0;

            CreateInstructionCard(rightCol.transform, "<color=#66DDFF>STEP 1: SCAN THE GAME MAT</color>", "Aim your device camera directly at the printed NutriPlate Game Mat (~30-50 cm away) to activate the plate.", new Color(0.12f, 0.18f, 0.28f, 0.85f), new Color(0.35f, 0.65f, 0.85f, 0.65f), 136);
            CreateInstructionCard(rightCol.transform, "<color=#66DDFF>STEP 2: DRAG FOODS TO PLATE</color>", "Pull up the bottom food inventory tray. Tap any card for nutrition facts, or drag upward onto the plate!", new Color(0.12f, 0.18f, 0.28f, 0.85f), new Color(0.35f, 0.65f, 0.85f, 0.65f), 136);
            CreateInstructionCard(rightCol.transform, "<color=#66DDFF>STEP 3: CONQUER 3 MISSIONS</color>", "- Mission 1: Balance Go, Grow, and Glow foods\n- Mission 2: Solve clues for the missing group\n- Mission 3: Cook Filipino recipes within budget!", new Color(0.12f, 0.18f, 0.28f, 0.85f), new Color(0.35f, 0.65f, 0.85f, 0.65f), 136);

            // Bottom Action Button
            CreateButton("CloseBtn", card.transform, "GOT IT! LET'S PLAY!", new Color(0.18f, 0.75f, 0.38f), new Vector2(0.5f, 0.055f), new Vector2(280, 48), () => ToggleInstructions(false), GetUISprite("icon_check"), 24f);

            modal.SetActive(false);
            return modal;
        }

        private GameObject CreateImage(string name, Transform parent, Color color, Vector2 anchor, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;

            var img = go.AddComponent<Image>();
            img.color = color;
            return go;
        }

        private TextMeshProUGUI CreateText(string name, Transform parent, string content, float fontSize, FontStyles style, Color color, Vector2 anchor, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;

            var txt = go.AddComponent<TextMeshProUGUI>();
            if (uiTMPFont != null) txt.font = uiTMPFont;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = TextAlignmentOptions.Center;
            txt.raycastTarget = false;
            txt.enableWordWrapping = true;
            txt.lineSpacing = 16f;
            txt.paragraphSpacing = 10f;
            return txt;
        }

        private GameObject CreateButton(string name, Transform parent, string label, Color color, Vector2 anchor, Vector2 size, Action onClick, Sprite iconSprite = null, float iconSize = 24f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;

            var img = go.AddComponent<Image>();
            img.color = color;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());

            if (iconSprite != null)
            {
                var iconObj = new GameObject("Icon");
                iconObj.transform.SetParent(go.transform, false);
                var iconRect = iconObj.AddComponent<RectTransform>();
                var iconImg = iconObj.AddComponent<Image>();
                iconImg.sprite = iconSprite;
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;

                if (string.IsNullOrEmpty(label))
                {
                    iconRect.anchorMin = new Vector2(0.5f, 0.5f);
                    iconRect.anchorMax = new Vector2(0.5f, 0.5f);
                    iconRect.pivot = new Vector2(0.5f, 0.5f);
                    iconRect.anchoredPosition = Vector2.zero;
                    iconRect.sizeDelta = new Vector2(iconSize, iconSize);
                }
                else
                {
                    iconRect.anchorMin = new Vector2(0f, 0.5f);
                    iconRect.anchorMax = new Vector2(0f, 0.5f);
                    iconRect.pivot = new Vector2(0.5f, 0.5f);
                    iconRect.anchoredPosition = new Vector2(iconSize / 2f + 12f, 0f);
                    iconRect.sizeDelta = new Vector2(iconSize, iconSize);
                }
            }

            if (!string.IsNullOrEmpty(label))
            {
                var txtObj = new GameObject("Text");
                txtObj.transform.SetParent(go.transform, false);
                var txt = txtObj.AddComponent<TextMeshProUGUI>();
                if (uiTMPFont != null) txt.font = uiTMPFont;
                txt.text = label;
                txt.fontSize = 15;
                txt.fontStyle = FontStyles.Bold;
                txt.color = Color.white;
                txt.alignment = TextAlignmentOptions.Center;
                txt.raycastTarget = false;

                var tRect = txtObj.GetComponent<RectTransform>();
                if (iconSprite != null)
                {
                    tRect.anchorMin = new Vector2(0f, 0f);
                    tRect.anchorMax = new Vector2(1f, 1f);
                    tRect.offsetMin = new Vector2(iconSize + 14f, 0f);
                    tRect.offsetMax = new Vector2(-12f, 0f);
                }
                else
                {
                    tRect.anchorMin = Vector2.zero;
                    tRect.anchorMax = Vector2.one;
                    tRect.sizeDelta = Vector2.zero;
                }
            }

            return go;
        }
        #endregion

        #region Right-Side Food Information Panel Logic
        public void ShowFoodInfo(FoodItem food)
        {
            if (food == null) return;
            if (foodInfoPanel == null && mainCanvas != null)
            {
                foodInfoPanel = CreateFoodInfoPanel(mainCanvas.transform);
            }
            if (foodInfoPanel == null) return;

            foodInfoPanel.SetActive(true);

            // Food Name
            if (foodInfoNameText != null)
            {
                foodInfoNameText.text = food.foodName;
            }

            // Food Icon
            if (foodInfoIconImage != null)
            {
                var sprite = GetFoodSprite(food);
                if (sprite != null)
                {
                    foodInfoIconImage.sprite = sprite;
                    foodInfoIconImage.gameObject.SetActive(true);
                }
                else
                {
                    foodInfoIconImage.gameObject.SetActive(false);
                }
            }

            // Food Group Badge — Strictly Respect Mission Rules!
            UpdateFoodInfoGroupBadge(food);

            // Descriptions & Nutrients
            if (foodInfoDescText != null)
            {
                foodInfoDescText.text = food.GetDescription();
            }

            if (foodInfoNutrientsText != null)
            {
                foodInfoNutrientsText.text = food.GetKeyNutrients();
            }

            if (foodInfoBenefitsText != null)
            {
                foodInfoBenefitsText.text = food.GetEducationalBenefits();
            }
        }

        public void HideFoodInfo()
        {
            if (foodInfoPanel != null)
            {
                foodInfoPanel.SetActive(false);
            }
        }

        private void UpdateFoodInfoGroupBadge(FoodItem food)
        {
            if (foodInfoGroupBadgeText == null || foodInfoGroupBadgeBg == null) return;

            if (food.isDistractor)
            {
                foodInfoGroupBadgeText.text = "SNACK / BEVERAGE (Not in Pinggang Pinoy)";
                foodInfoGroupBadgeBg.color = new Color(0.85f, 0.40f, 0.25f, 0.95f);
                return;
            }

            var mission = MissionManager.Instance != null ? MissionManager.Instance.CurrentMission : MissionType.Mission1_BalancedMeal;

            if (mission == MissionType.Mission1_BalancedMeal)
            {
                // Mission 1 Rule: Do not reveal Go/Grow/Glow classification before the player answers!
                bool isClassified = (MissionManager.Instance != null && MissionManager.Instance.IsFoodClassified(food.foodId)) ||
                                    (PlateManager.Instance != null && PlateManager.Instance.HasFood(food));

                if (isClassified)
                {
                    SetGroupBadgeTextAndColor(food.foodGroup);
                }
                else
                {
                    foodInfoGroupBadgeText.text = "FOOD GROUP: ??? (Classify on plate)";
                    foodInfoGroupBadgeBg.color = new Color(0.24f, 0.30f, 0.42f, 0.95f);
                }
                return;
            }

            if (mission == MissionType.Mission2_MissingGroup)
            {
                // Mission 2 Rule: Do not reveal information that directly gives away the missing food group!
                bool isOnPlate = PlateManager.Instance != null && PlateManager.Instance.HasFood(food);

                if (isOnPlate)
                {
                    SetGroupBadgeTextAndColor(food.foodGroup);
                }
                else
                {
                    // Keep unplaced inventory items hidden so the mystery is not spoiled
                    foodInfoGroupBadgeText.text = "FOOD GROUP: ??? (Detective Mystery)";
                    foodInfoGroupBadgeBg.color = new Color(0.24f, 0.30f, 0.42f, 0.95f);
                }
                return;
            }

            if (mission == MissionType.Mission3_BudgetChallenge)
            {
                // Mission 3 Rule: The panel may display the food group because player is applying recipes!
                SetGroupBadgeTextAndColor(food.foodGroup);
                return;
            }

            SetGroupBadgeTextAndColor(food.foodGroup);
        }

        private void SetGroupBadgeTextAndColor(FoodGroup group)
        {
            switch (group)
            {
                case FoodGroup.Go:
                    foodInfoGroupBadgeText.text = "GO (Energy-Giving)";
                    foodInfoGroupBadgeBg.color = new Color(0.85f, 0.65f, 0.15f, 0.95f);
                    break;
                case FoodGroup.Grow:
                    foodInfoGroupBadgeText.text = "GROW (Body-Building)";
                    foodInfoGroupBadgeBg.color = new Color(0.85f, 0.30f, 0.25f, 0.95f);
                    break;
                case FoodGroup.Glow:
                    foodInfoGroupBadgeText.text = "GLOW (Body-Regulating)";
                    foodInfoGroupBadgeBg.color = new Color(0.25f, 0.72f, 0.35f, 0.95f);
                    break;
            }
        }

        private GameObject CreateFoodInfoPanel(Transform parent)
        {
            var panel = new GameObject("FoodInfoPanel");
            panel.transform.SetParent(parent, false);

            var panelRect = panel.AddComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(1f, 0.16f);
            panelRect.anchorMax = new Vector2(1f, 0.82f);
            panelRect.pivot = new Vector2(1f, 0.5f);
            panelRect.sizeDelta = new Vector2(400, 0);
            panelRect.anchoredPosition = new Vector2(-15, 0);

            var bgImg = panel.AddComponent<Image>();
            bgImg.color = new Color(0.09f, 0.12f, 0.18f, 0.96f);

            var outline = panel.AddComponent<Outline>();
            outline.effectColor = new Color(0.35f, 0.55f, 0.85f, 0.75f);
            outline.effectDistance = new Vector2(2, -2);

            // Header Bar (Category label + Close Button)
            var headerObj = new GameObject("HeaderBar");
            headerObj.transform.SetParent(panel.transform, false);
            var headerRect = headerObj.AddComponent<RectTransform>();
            headerRect.anchorMin = new Vector2(0, 1);
            headerRect.anchorMax = new Vector2(1, 1);
            headerRect.pivot = new Vector2(0.5f, 1);
            headerRect.sizeDelta = new Vector2(0, 48);
            headerRect.anchoredPosition = new Vector2(0, 0);

            var headerText = CreateText("CategoryLabel", headerObj.transform, "NUTRITION FACTS & DETAILS", 14, FontStyles.Bold, new Color(0.95f, 0.82f, 0.25f), new Vector2(0.44f, 0.5f), new Vector2(300, 32));
            headerText.alignment = TextAlignmentOptions.Left;

            var closeBtnObj = CreateButton("CloseBtn", headerObj.transform, "X", new Color(0.85f, 0.25f, 0.25f), new Vector2(0.92f, 0.5f), new Vector2(38, 38), () => HideFoodInfo(), GetUISprite("icon_close"), 20);
            foodInfoCloseBtn = closeBtnObj.GetComponent<Button>();

            // Top Identity Area (Icon + Name + Group Badge)
            var identityObj = new GameObject("IdentitySection");
            identityObj.transform.SetParent(panel.transform, false);
            var identRect = identityObj.AddComponent<RectTransform>();
            identRect.anchorMin = new Vector2(0, 1);
            identRect.anchorMax = new Vector2(1, 1);
            identRect.pivot = new Vector2(0.5f, 1);
            identRect.sizeDelta = new Vector2(0, 96);
            identRect.anchoredPosition = new Vector2(0, -50);

            // Icon Image
            var iconObj = new GameObject("FoodIcon");
            iconObj.transform.SetParent(identityObj.transform, false);
            var iconRect = iconObj.AddComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0, 0.5f);
            iconRect.anchorMax = new Vector2(0, 0.5f);
            iconRect.pivot = new Vector2(0, 0.5f);
            iconRect.sizeDelta = new Vector2(76, 76);
            iconRect.anchoredPosition = new Vector2(20, 0);

            foodInfoIconImage = iconObj.AddComponent<Image>();
            foodInfoIconImage.preserveAspect = true;

            // Name
            foodInfoNameText = CreateText("FoodName", identityObj.transform, "Food Name", 22, FontStyles.Bold, Color.white, new Vector2(0.58f, 0.72f), new Vector2(240, 34));
            foodInfoNameText.alignment = TextAlignmentOptions.Left;

            // Group Badge Background & Text
            var badgeObj = new GameObject("GroupBadge");
            badgeObj.transform.SetParent(identityObj.transform, false);
            var badgeRect = badgeObj.AddComponent<RectTransform>();
            badgeRect.anchorMin = new Vector2(0.58f, 0.26f);
            badgeRect.anchorMax = new Vector2(0.58f, 0.26f);
            badgeRect.pivot = new Vector2(0.5f, 0.5f);
            badgeRect.sizeDelta = new Vector2(240, 28);

            foodInfoGroupBadgeBg = badgeObj.AddComponent<Image>();
            foodInfoGroupBadgeBg.color = new Color(0.2f, 0.3f, 0.4f, 0.9f);

            var badgeTxtObj = new GameObject("BadgeText");
            badgeTxtObj.transform.SetParent(badgeObj.transform, false);
            var bTxtRect = badgeTxtObj.AddComponent<RectTransform>();
            bTxtRect.anchorMin = Vector2.zero;
            bTxtRect.anchorMax = Vector2.one;
            bTxtRect.sizeDelta = Vector2.zero;

            foodInfoGroupBadgeText = badgeTxtObj.AddComponent<TextMeshProUGUI>();
            if (uiTMPFont != null) foodInfoGroupBadgeText.font = uiTMPFont;
            foodInfoGroupBadgeText.fontSize = 12;
            foodInfoGroupBadgeText.fontStyle = FontStyles.Bold;
            foodInfoGroupBadgeText.alignment = TextAlignmentOptions.Center;
            foodInfoGroupBadgeText.color = Color.white;

            // Divider Line
            var div = CreateImage("Divider", panel.transform, new Color(0.3f, 0.45f, 0.65f, 0.4f), new Vector2(0.5f, 1), new Vector2(370, 2));
            div.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -150);

            // Information Content Container (Scrollable)
            var scrollObj = new GameObject("InfoScroll");
            scrollObj.transform.SetParent(panel.transform, false);
            var scrollRect = scrollObj.AddComponent<RectTransform>();
            scrollRect.anchorMin = new Vector2(0, 0);
            scrollRect.anchorMax = new Vector2(1, 1);
            scrollRect.offsetMin = new Vector2(16, 52);
            scrollRect.offsetMax = new Vector2(-16, -156);

            var scroll = scrollObj.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            var viewportObj = new GameObject("Viewport");
            viewportObj.transform.SetParent(scrollObj.transform, false);
            var vpRect = viewportObj.AddComponent<RectTransform>();
            vpRect.anchorMin = Vector2.zero;
            vpRect.anchorMax = Vector2.one;
            vpRect.sizeDelta = Vector2.zero;
            viewportObj.AddComponent<RectMask2D>();
            scroll.viewport = vpRect;

            var contentObj = new GameObject("Content");
            contentObj.transform.SetParent(viewportObj.transform, false);
            var cRect = contentObj.AddComponent<RectTransform>();
            cRect.anchorMin = new Vector2(0, 1);
            cRect.anchorMax = new Vector2(1, 1);
            cRect.pivot = new Vector2(0.5f, 1);
            cRect.sizeDelta = new Vector2(0, 520);

            var vlg = contentObj.AddComponent<VerticalLayoutGroup>();
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = 12;
            vlg.padding = new RectOffset(6, 6, 6, 14);

            var csf = contentObj.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = cRect;

            // Section 1: Description
            CreateInfoSectionHeader(contentObj.transform, "ABOUT THIS FOOD");
            foodInfoDescText = CreateInfoSectionText(contentObj.transform, "Description text goes here.", new Color(0.9f, 0.92f, 0.96f), 14);

            // Section 2: Key Nutrients
            CreateInfoSectionHeader(contentObj.transform, "KEY NUTRIENTS (DOST-FNRI)");
            foodInfoNutrientsText = CreateInfoSectionText(contentObj.transform, "• Nutrient 1\n• Nutrient 2", new Color(0.65f, 0.92f, 0.98f), 14);

            // Section 3: Educational Benefits
            CreateInfoSectionHeader(contentObj.transform, "PINGGANG PINOY INSIGHT");
            foodInfoBenefitsText = CreateInfoSectionText(contentObj.transform, "Educational benefit description goes here.", new Color(0.92f, 0.94f, 0.97f), 14);

            // Footer Placement Tip
            var tipObj = new GameObject("FooterTip");
            tipObj.transform.SetParent(panel.transform, false);
            var tipRect = tipObj.AddComponent<RectTransform>();
            tipRect.anchorMin = new Vector2(0, 0);
            tipRect.anchorMax = new Vector2(1, 0);
            tipRect.pivot = new Vector2(0.5f, 0);
            tipRect.sizeDelta = new Vector2(0, 44);
            tipRect.anchoredPosition = new Vector2(0, 4);

            var tipHlg = tipObj.AddComponent<HorizontalLayoutGroup>();
            tipHlg.childAlignment = TextAnchor.MiddleCenter;
            tipHlg.spacing = 8;
            tipHlg.childControlWidth = false;
            tipHlg.childControlHeight = false;
            tipHlg.childForceExpandWidth = false;
            tipHlg.childForceExpandHeight = false;

            var tipIconObj = new GameObject("TipIcon");
            tipIconObj.transform.SetParent(tipObj.transform, false);
            var tipIconRect = tipIconObj.AddComponent<RectTransform>();
            tipIconRect.sizeDelta = new Vector2(22, 22);
            var tipIconImg = tipIconObj.AddComponent<Image>();
            tipIconImg.sprite = GetUISprite("icon_hint");
            tipIconImg.preserveAspect = true;

            var tipTextObj = new GameObject("TipText");
            tipTextObj.transform.SetParent(tipObj.transform, false);
            var tipTextRect = tipTextObj.AddComponent<RectTransform>();
            tipTextRect.sizeDelta = new Vector2(330, 36);
            var tipText = tipTextObj.AddComponent<TextMeshProUGUI>();
            if (uiTMPFont != null) tipText.font = uiTMPFont;
            tipText.fontSize = 12.5f;
            tipText.fontStyle = FontStyles.Bold;
            tipText.alignment = TextAlignmentOptions.MidlineLeft;
            tipText.color = new Color(1f, 0.85f, 0.35f);
            tipText.text = "Press & Drag food upward onto plate to place it";

            panel.SetActive(false);
            return panel;
        }

        private TextMeshProUGUI CreateInfoSectionHeader(Transform parent, string title)
        {
            var obj = new GameObject("SecHeader_" + title);
            obj.transform.SetParent(parent, false);
            var le = obj.AddComponent<LayoutElement>();
            le.minHeight = 24;
            le.preferredHeight = 24;

            var txt = obj.AddComponent<TextMeshProUGUI>();
            if (uiTMPFont != null) txt.font = uiTMPFont;
            txt.fontSize = 13.5f;
            txt.fontStyle = FontStyles.Bold;
            txt.color = new Color(0.95f, 0.78f, 0.25f);
            txt.alignment = TextAlignmentOptions.MidlineLeft;
            txt.text = title;
            return txt;
        }

        private TextMeshProUGUI CreateInfoSectionText(Transform parent, string initialText, Color color, float size)
        {
            var obj = new GameObject("SecText");
            obj.transform.SetParent(parent, false);

            var txt = obj.AddComponent<TextMeshProUGUI>();
            if (uiTMPFont != null) txt.font = uiTMPFont;
            txt.fontSize = size;
            txt.fontStyle = FontStyles.Normal;
            txt.color = color;
            txt.alignment = TextAlignmentOptions.TopLeft;
            txt.text = initialText;
            txt.enableWordWrapping = true;
            txt.lineSpacing = 16f;
            txt.paragraphSpacing = 8f;

            var csf = obj.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return txt;
        }
        #endregion
    }
}
