using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Vuforia;
using NutriPlateAR.AR;
using NutriPlateAR.Core;
using NutriPlateAR.Food;
using NutriPlateAR.Missions;
using NutriPlateAR.Scoring;
using NutriPlateAR.UI;
using NutriPlateAR.Recipes;

namespace NutriPlateAR.Editor
{
    public static class NutriPlateSetup
    {
        private const string MENU_ROOT = "NutriPlate AR/";

        [InitializeOnLoadMethod]
        public static void AutoRunStage4Setup()
        {
            string tomatoPrefab = "Assets/Prefabs/Foods/Glow/glow_tomato_Prefab.prefab";
            string eggplantPrefab = "Assets/Prefabs/Foods/Glow/glow_eggplant_Prefab.prefab";
            string chipsPrefab = "Assets/Prefabs/Foods/Junk/distractor_chips_Prefab.prefab";
            if (!File.Exists(tomatoPrefab) || !File.Exists(eggplantPrefab) || !File.Exists(chipsPrefab))
            {
                Debug.Log("[NutriPlateSetup] Generating Food Prefabs (including Junk Foods) and ScriptableObjects...");
                GenerateFoodAssets();
                SetupARScene();
            }

            var testFood = AssetDatabase.LoadAssetAtPath<FoodItem>("Assets/Resources/Foods/go_rice.asset");
            if (testFood == null || testFood.icon == null)
            {
                SetupFoodIcons();
            }
        }

        [MenuItem(MENU_ROOT + "1. Reimport All GLB Models", priority = 1)]
        public static void ReimportGLBModels()
        {
            string[] modelFolders = new string[]
            {
                "Assets/Models/Go",
                "Assets/Models/Grow",
                "Assets/Models/Glow",
                "Assets/Models/Junk foods"
            };

            int count = 0;
            foreach (var folder in modelFolders)
            {
                if (!Directory.Exists(folder)) continue;
                string[] files = Directory.GetFiles(folder, "*.glb");
                foreach (var file in files)
                {
                    string assetPath = file.Replace("\\", "/");
                    AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                    count++;
                }
            }

            AssetDatabase.Refresh();
            Debug.Log($"[NutriPlateSetup] Reimported {count} GLB food models.");
        }

        [MenuItem(MENU_ROOT + "2. Generate Food Prefabs and ScriptableObjects", priority = 2)]
        public static void GenerateFoodAssets()
        {
            EnsureDirectory("Assets/Prefabs/Foods/Go");
            EnsureDirectory("Assets/Prefabs/Foods/Grow");
            EnsureDirectory("Assets/Prefabs/Foods/Glow");
            EnsureDirectory("Assets/Prefabs/Foods/Junk");
            EnsureDirectory("Assets/Resources/Foods");

            // Define the 12 regular foods + 4 junk foods with calibrated target dimensions (in meters) for AR plate
            var definitions = new[]
            {
                // GO (Energy-Giving Foods)
                new { id = "go_rice", name = "White Rice", group = FoodGroup.Go, subfolder = "Go", isJunk = false, desc = "A common Filipino staple that provides carbohydrates for energy.", cost = 4, path = "Assets/Models/Go/rice_bowl.glb", targetDim = 0.052f, rot = new Vector3(-90, 0, 0) },
                new { id = "go_corn", name = "Corn", group = FoodGroup.Go, subfolder = "Go", isJunk = false, desc = "A carbohydrate-containing food that provides energy and dietary fiber.", cost = 5, path = "Assets/Models/Go/corn.glb", targetDim = 0.050f, rot = new Vector3(-90, 0, 0) },
                new { id = "go_potato", name = "Potato (Kamote)", group = FoodGroup.Go, subfolder = "Go", isJunk = false, desc = "A root crop that provides carbohydrates, energy, and fiber.", cost = 6, path = "Assets/Models/Go/sweet_potato.glb", targetDim = 0.045f, rot = Vector3.zero },

                // GROW (Body-Building Foods)
                new { id = "grow_fish", name = "Fish", group = FoodGroup.Grow, subfolder = "Grow", isJunk = false, desc = "Provides protein and other important nutrients that support growth and tissue maintenance.", cost = 6, path = "Assets/Models/Grow/fish.glb", targetDim = 0.052f, rot = new Vector3(0, 0, 90) },
                new { id = "grow_chicken", name = "Chicken", group = FoodGroup.Grow, subfolder = "Grow", isJunk = false, desc = "Provides protein that supports healthy growth, muscles, and tissue repair.", cost = 7, path = "Assets/Models/Grow/raw_chicken.glb", targetDim = 0.048f, rot = Vector3.zero },
                new { id = "grow_egg", name = "Boiled Egg", group = FoodGroup.Grow, subfolder = "Grow", isJunk = false, desc = "Provides protein and several important vitamins and minerals.", cost = 5, path = "Assets/Models/Grow/boiled_egg.glb", targetDim = 0.038f, rot = Vector3.zero },
                new { id = "grow_tofu", name = "Tofu (Tokwa)", group = FoodGroup.Grow, subfolder = "Grow", isJunk = false, desc = "A soy-based food that provides plant-based protein.", cost = 5, path = "Assets/Models/Grow/tofu.glb", targetDim = 0.042f, rot = new Vector3(-90, 0, 0) },

                // GLOW (Body-Regulating Foods)
                new { id = "glow_cabbage", name = "Cabbage", group = FoodGroup.Glow, subfolder = "Glow", isJunk = false, desc = "A leafy vegetable that provides vitamins, minerals, and dietary fiber.", cost = 4, path = "Assets/Models/Glow/cabbage.glb", targetDim = 0.048f, rot = Vector3.zero },
                new { id = "glow_carrot", name = "Carrot", group = FoodGroup.Glow, subfolder = "Glow", isJunk = false, desc = "Contains beta-carotene, which the body converts into vitamin A.", cost = 4, path = "Assets/Models/Glow/carrot.glb", targetDim = 0.048f, rot = new Vector3(-90, 0, 0) },
                new { id = "glow_banana", name = "Banana", group = FoodGroup.Glow, subfolder = "Glow", isJunk = false, desc = "A fruit that provides vitamins, minerals like potassium, and fiber.", cost = 3, path = "Assets/Models/Glow/banana_3d_scan.glb", targetDim = 0.052f, rot = Vector3.zero },
                new { id = "glow_tomato", name = "Tomato (Kamatis)", group = FoodGroup.Glow, subfolder = "Glow", isJunk = false, desc = "Provides vitamin C, potassium, and minerals that help keep your body healthy.", cost = 4, path = "Assets/Models/Glow/tomato.glb", targetDim = 0.040f, rot = Vector3.zero },
                new { id = "glow_eggplant", name = "Eggplant (Talong)", group = FoodGroup.Glow, subfolder = "Glow", isJunk = false, desc = "Provides dietary fiber, vitamins, and minerals that help keep your body healthy.", cost = 5, path = "Assets/Models/Glow/eggplant_game_ready__2k_pbr.glb", targetDim = 0.055f, rot = Vector3.zero },

                // JUNK FOODS (Ultra-Processed Snacks & Drinks)
                new { id = "distractor_chips", name = "Potato Chips", group = FoodGroup.Go, subfolder = "Junk", isJunk = true, desc = "A deep-fried potato snack high in sodium and fat; best enjoyed in moderation.", cost = 8, path = "Assets/Models/Junk foods/crispy_potato_chips_bowl_for_snack_cravings.glb", targetDim = 0.048f, rot = new Vector3(180, 0, 0) },
                new { id = "distractor_soda", name = "Soft Drink", group = FoodGroup.Go, subfolder = "Junk", isJunk = true, desc = "A carbonated sugary drink providing quick sugar without essential nutrients; drink water for hydration.", cost = 8, path = "Assets/Models/Junk foods/cococola_soda_can.glb", targetDim = 0.045f, rot = Vector3.zero },
                new { id = "distractor_chocolate", name = "Chocolate Bar", group = FoodGroup.Go, subfolder = "Junk", isJunk = true, desc = "A sweet confectionery treat high in sugar and fats; suitable for occasional small treats.", cost = 9, path = "Assets/Models/Junk foods/simple_chocolate_bar.glb", targetDim = 0.045f, rot = new Vector3(-90, 90, 0) },
                new { id = "distractor_fries", name = "French Fries", group = FoodGroup.Go, subfolder = "Junk", isJunk = true, desc = "Deep-fried potato strips with added salt and oil; not a substitute for whole Go or Glow foods.", cost = 9, path = "Assets/Models/Junk foods/french_fries.glb", targetDim = 0.048f, rot = new Vector3(-90, 0, 0) }
            };

            foreach (var def in definitions)
            {
                // 1. Create Prefab in corresponding Go/Grow/Glow folder
                string prefabFolder = $"Assets/Prefabs/Foods/{def.subfolder}";
                string prefabPath = $"{prefabFolder}/{def.id}_Prefab.prefab";
                GameObject prefabObj = null;

                // Load source model asset
                GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(def.path);
                if (modelAsset != null)
                {
                    var rootObj = new GameObject(def.name);
                    var modelInstance = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset, rootObj.transform);
                    modelInstance.name = "Model";
                    modelInstance.transform.localPosition = Vector3.zero;
                    modelInstance.transform.localRotation = Quaternion.Euler(def.rot);
                    modelInstance.transform.localScale = Vector3.one;

                    // Ensure collider on the root object
                    var box = rootObj.AddComponent<BoxCollider>();
                    var renderers = modelInstance.GetComponentsInChildren<Renderer>();
                    if (renderers.Length > 0)
                    {
                        // Pass 1: Measure raw bounds
                        Bounds rawB = renderers[0].bounds;
                        for (int i = 1; i < renderers.Length; i++) rawB.Encapsulate(renderers[i].bounds);

                        float maxDim = Mathf.Max(rawB.size.x, rawB.size.y, rawB.size.z);
                        float scale = (maxDim > 0.0001f) ? (def.targetDim / maxDim) : 1f;

                        // Apply auto-calibrated scale
                        modelInstance.transform.localScale = Vector3.one * scale;

                        // Pass 2: Re-measure after scale to center horizontally and rest bottom on y=0
                        Bounds scaledB = renderers[0].bounds;
                        for (int i = 1; i < renderers.Length; i++) scaledB.Encapsulate(renderers[i].bounds);

                        Vector3 centerInRoot = rootObj.transform.InverseTransformPoint(scaledB.center);
                        Vector3 minInRoot = rootObj.transform.InverseTransformPoint(scaledB.min);

                        modelInstance.transform.localPosition = new Vector3(-centerInRoot.x, -minInRoot.y + 0.001f, -centerInRoot.z);

                        // Pass 3: Final bounds for BoxCollider
                        Bounds finalB = renderers[0].bounds;
                        for (int i = 1; i < renderers.Length; i++) finalB.Encapsulate(renderers[i].bounds);

                        box.center = rootObj.transform.InverseTransformPoint(finalB.center);
                        box.size = rootObj.transform.InverseTransformVector(finalB.size);
                    }
                    else
                    {
                        box.size = new Vector3(0.05f, 0.03f, 0.05f);
                        box.center = new Vector3(0, 0.015f, 0);
                    }

                    prefabObj = PrefabUtility.SaveAsPrefabAsset(rootObj, prefabPath);
                    GameObject.DestroyImmediate(rootObj);
                    Debug.Log($"[NutriPlateSetup] Created calibrated prefab: {prefabPath} (target size: {def.targetDim:F3}m)");
                }
                else
                {
                    Debug.LogWarning($"[NutriPlateSetup] Could not load model at: {def.path}");
                }

                // 2. Connect Prefab to ScriptableObject in Resources/Foods
                string soPath = $"Assets/Resources/Foods/{def.id}.asset";
                FoodItem foodItem = AssetDatabase.LoadAssetAtPath<FoodItem>(soPath);
                if (foodItem == null)
                {
                    foodItem = ScriptableObject.CreateInstance<FoodItem>();
                    AssetDatabase.CreateAsset(foodItem, soPath);
                }

                foodItem.foodId = def.id;
                foodItem.foodName = def.name;
                foodItem.foodGroup = def.group;
                foodItem.isDistractor = def.isJunk;
                foodItem.educationalDescription = def.desc;
                foodItem.shortDescription = def.desc;
                foodItem.inGameCost = def.cost;
                foodItem.modelPrefab = prefabObj;
                foodItem.localScale = Vector3.one;
                foodItem.localRotationOffset = Vector3.zero;
                foodItem.heightOffset = 0f;

                EditorUtility.SetDirty(foodItem);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[NutriPlateSetup] All food prefabs (including junk foods) and ScriptableObjects calibrated and linked successfully.");
            SetupFoodIcons();
        }

        [MenuItem(MENU_ROOT + "3. Setup Food Icons & Sprites", priority = 3)]
        public static void SetupFoodIcons()
        {
            var iconMap = new System.Collections.Generic.Dictionary<string, string>
            {
                { "go_rice", "rice-bowl" },
                { "go_corn", "corn" },
                { "go_potato", "sweet-potato" },
                { "grow_fish", "fish" },
                { "grow_chicken", "roast-chicken" },
                { "grow_egg", "boiled-egg" },
                { "grow_tofu", "tofu" },
                { "glow_cabbage", "cabbage" },
                { "glow_carrot", "carrot" },
                { "glow_banana", "banana" },
                { "glow_tomato", "tomato" },
                { "glow_eggplant", "eggplant" },
                { "distractor_chips", "potato-chips" },
                { "distractor_soda", "soft-drink" },
                { "distractor_chocolate", "chocolate-bar" },
                { "distractor_fries", "french-fries" }
            };

            // Configure texture importers in Assets/Resources/FoodIcons and Assets/Materials
            string[] searchFolders = new string[] { "Assets/Resources/FoodIcons", "Assets/Materials" };
            foreach (var folder in searchFolders)
            {
                if (!Directory.Exists(folder)) continue;
                string[] pngFiles = Directory.GetFiles(folder, "*.png");
                foreach (var file in pngFiles)
                {
                    string assetPath = file.Replace("\\", "/");
                    var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                    if (importer != null)
                    {
                        bool needsReimport = false;
                        if (importer.textureType != TextureImporterType.Sprite)
                        {
                            importer.textureType = TextureImporterType.Sprite;
                            needsReimport = true;
                        }
                        if (importer.spriteImportMode != SpriteImportMode.Single)
                        {
                            importer.spriteImportMode = SpriteImportMode.Single;
                            needsReimport = true;
                        }
                        if (!importer.alphaIsTransparency)
                        {
                            importer.alphaIsTransparency = true;
                            needsReimport = true;
                        }
                        if (importer.mipmapEnabled)
                        {
                            importer.mipmapEnabled = false;
                            needsReimport = true;
                        }
                        if (needsReimport)
                        {
                            importer.SaveAndReimport();
                            Debug.Log($"[NutriPlateSetup] Configured Sprite importer for: {assetPath}");
                        }
                    }
                }
            }

            AssetDatabase.Refresh();

            // Link Sprite to each FoodItem in Assets/Resources/Foods/
            foreach (var kvp in iconMap)
            {
                string foodId = kvp.Key;
                string iconName = kvp.Value;
                string soPath = $"Assets/Resources/Foods/{foodId}.asset";
                var foodItem = AssetDatabase.LoadAssetAtPath<FoodItem>(soPath);
                if (foodItem != null)
                {
                    string spritePath = $"Assets/Resources/FoodIcons/{iconName}.png";
                    var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
                    if (sprite == null)
                    {
                        spritePath = $"Assets/Materials/{iconName}.png";
                        sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
                    }

                    if (sprite != null)
                    {
                        foodItem.icon = sprite;
                        EditorUtility.SetDirty(foodItem);
                        Debug.Log($"[NutriPlateSetup] Linked sprite '{sprite.name}' to FoodItem '{foodItem.foodName}'.");
                    }
                    else
                    {
                        Debug.LogWarning($"[NutriPlateSetup] Could not find Sprite for '{foodId}' at '{spritePath}'.");
                    }
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[NutriPlateSetup] Food icon sprites setup complete.");
        }

        [MenuItem(MENU_ROOT + "4. Setup AR Scene Complete", priority = 4)]
        public static void SetupARScene()
        {
            var activeScene = EditorSceneManager.GetActiveScene();

            // 1. Clean redundant Main Camera if ARCamera exists
            var cameras = UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include);
            foreach (var cam in cameras)
            {
                if (cam.gameObject.name == "Main Camera" && cam.GetComponent<VuforiaBehaviour>() == null)
                {
                    Debug.Log("[NutriPlateSetup] Removing duplicate non-AR Main Camera.");
                    Undo.DestroyObjectImmediate(cam.gameObject);
                }
            }

            // 2. Ensure ARCamera
            var vuforiaBehaviour = UnityEngine.Object.FindAnyObjectByType<VuforiaBehaviour>();
            GameObject arCameraObj;
            if (vuforiaBehaviour == null)
            {
                arCameraObj = new GameObject("ARCamera");
                arCameraObj.tag = "MainCamera";
                var cam = arCameraObj.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
                cam.nearClipPlane = 0.05f;
                cam.farClipPlane = 2000f;
                arCameraObj.AddComponent<AudioListener>();
                vuforiaBehaviour = arCameraObj.AddComponent<VuforiaBehaviour>();
                arCameraObj.AddComponent<DefaultInitializationErrorHandler>();
                Undo.RegisterCreatedObjectUndo(arCameraObj, "Create ARCamera");
            }
            else
            {
                arCameraObj = vuforiaBehaviour.gameObject;
            }

            // 3. Ensure Directional Light
            var lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include);
            if (lights.Length == 0)
            {
                var lightObj = new GameObject("Directional Light");
                var l = lightObj.AddComponent<Light>();
                l.type = LightType.Directional;
                l.color = new Color(1f, 0.96f, 0.88f);
                l.intensity = 1.2f;
                lightObj.transform.rotation = Quaternion.Euler(50, -30, 0);
            }

            // 4. Create or configure ImageTarget for NutriPlate AR Game Mat
            var existingTarget = UnityEngine.Object.FindAnyObjectByType<ImageTargetBehaviour>();
            GameObject imageTargetObj;
            ImageTargetBehaviour imageTarget;

            if (existingTarget == null)
            {
                imageTargetObj = new GameObject("NutriPlateAR_ImageTarget");
                imageTarget = imageTargetObj.AddComponent<ImageTargetBehaviour>();
                imageTargetObj.AddComponent<DefaultObserverEventHandler>();
                Undo.RegisterCreatedObjectUndo(imageTargetObj, "Create ImageTarget");
            }
            else
            {
                imageTargetObj = existingTarget.gameObject;
                imageTarget = existingTarget;
            }

            // Configure ImageTarget from database using SerializedObject (compatible with Vuforia 11)
            var serializedTarget = new SerializedObject(imageTarget);
            var dataSetProp = serializedTarget.FindProperty("mDataSetPath");
            if (dataSetProp != null) dataSetProp.stringValue = "Vuforia/NutriPlateARDatabase.xml";
            var trackableProp = serializedTarget.FindProperty("mTrackableName");
            if (trackableProp != null) trackableProp.stringValue = "NutriPlateAR_GameMat";
            var targetTypeProp = serializedTarget.FindProperty("mImageTargetType");
            if (targetTypeProp != null) targetTypeProp.intValue = 0; // FROM_DATABASE
            serializedTarget.ApplyModifiedProperties();

            // 5. Create Plate Anchor and Slots on ImageTarget
            Transform plateAnchor = imageTargetObj.transform.Find("PlateAnchor");
            if (plateAnchor == null)
            {
                var plateObj = new GameObject("PlateAnchor");
                plateAnchor = plateObj.transform;
                plateAnchor.SetParent(imageTargetObj.transform, false);
                // On the A4 Game Mat (0.297m x 0.210m), the printed plate is centered
                plateAnchor.localPosition = new Vector3(0, 0.002f, 0);
            }

            var plateManager = plateAnchor.GetComponent<PlateManager>();
            if (plateManager == null)
            {
                plateManager = plateAnchor.gameObject.AddComponent<PlateManager>();
            }

            // Remove any legacy TestFoodIndicator to ensure the printed Game Mat plate is never obstructed
            Transform testObj = plateAnchor.Find("TestFoodIndicator");
            if (testObj != null)
            {
                Undo.DestroyObjectImmediate(testObj.gameObject);
            }

            // 6. Ensure Managers in Scene
            EnsureManager<ARManager>("ARManager");
            EnsureManager<FoodManager>("FoodManager");
            EnsureManager<MissionManager>("MissionManager");
            EnsureManager<ScoreManager>("ScoreManager");
            EnsureManager<RecipeManager>("RecipeManager");
            EnsureManager<UIManager>("UIManager");
            EnsureManager<GameManager>("GameManager");

            // 7. Ensure EventSystem in Scene
            var existingES = UnityEngine.Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>();
            if (existingES == null)
            {
                var esObj = new GameObject("EventSystem");
                existingES = esObj.AddComponent<UnityEngine.EventSystems.EventSystem>();
                esObj.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
                Undo.RegisterCreatedObjectUndo(esObj, "Create EventSystem");
            }

            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);
            Debug.Log("[NutriPlateSetup] AR Scene Setup Completed and Saved successfully!");
        }

        [InitializeOnLoadMethod]
        public static void EnsureSceneEventSystem()
        {
            var activeScene = EditorSceneManager.GetActiveScene();
            if (!activeScene.isLoaded) return;

            var existingES = UnityEngine.Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>();
            if (existingES == null)
            {
                var esObj = new GameObject("EventSystem");
                existingES = esObj.AddComponent<UnityEngine.EventSystems.EventSystem>();
                esObj.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
                Undo.RegisterCreatedObjectUndo(esObj, "Create EventSystem");
                EditorSceneManager.MarkSceneDirty(activeScene);
                EditorSceneManager.SaveScene(activeScene);
                Debug.Log("[NutriPlateSetup] Created and saved EventSystem to active scene!");
            }
        }

        private static T EnsureManager<T>(string name) where T : MonoBehaviour
        {
            var mgr = UnityEngine.Object.FindAnyObjectByType<T>();
            if (mgr == null)
            {
                var go = new GameObject(name);
                mgr = go.AddComponent<T>();
                Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            }
            return mgr;
        }

        private static void EnsureDirectory(string path)
        {
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
                AssetDatabase.Refresh();
            }
        }
    }
}
