using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using NutriPlateAR.AR;
using NutriPlateAR.Food;

namespace NutriPlateAR.UI
{
    public class FoodCardDragger : MonoBehaviour, 
        IBeginDragHandler, 
        IDragHandler, 
        IEndDragHandler, 
        IInitializePotentialDragHandler, 
        IPointerClickHandler,
        IPointerDownHandler
    {
        public FoodItem foodItem;
        public Canvas rootCanvas;

        private GameObject dragGhost;
        private RectTransform ghostRect;
        private ScrollRect parentScrollRect;
        private bool isCardDragging = false;
        private bool isScrolling = false;
        private Vector2 pointerDownPos;

        private void Awake()
        {
            parentScrollRect = GetComponentInParent<ScrollRect>();
            if (rootCanvas == null) rootCanvas = GetComponentInParent<Canvas>();
        }

        private void OnDisable()
        {
            CleanupGhost();
        }

        private void CleanupGhost()
        {
            if (dragGhost != null)
            {
                Destroy(dragGhost);
                dragGhost = null;
            }
            ghostRect = null;
            isCardDragging = false;
            isScrolling = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            pointerDownPos = eventData.position;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            // If dragging or significant movement occurred, ignore click
            if (isCardDragging || isScrolling) return;
            if (Vector2.Distance(eventData.position, eventData.pressPosition) > 15f) return;
            if (foodItem == null) return;

            // Tapping a food card opens the right-side Food Information Panel
            UIManager.Instance?.ShowFoodInfo(foodItem);
        }

        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            if (parentScrollRect != null)
            {
                parentScrollRect.OnInitializePotentialDrag(eventData);
            }
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (foodItem == null) return;

            // STRICT AR TRACKING REQUIREMENT:
            // The camera must detect the Game Mat before any food may be placed on the plate!
            if (ARManager.Instance != null && !ARManager.Instance.IsTargetTracked)
            {
                UIManager.Instance?.ShowToast("Please point your camera at the Game Mat to detect the plate first!");
                // Allow horizontal browsing in drawer while searching for mat
                isScrolling = true;
                if (parentScrollRect != null) parentScrollRect.OnBeginDrag(eventData);
                return;
            }

            // Reject dragging if food is already on plate
            if (PlateManager.Instance != null && PlateManager.Instance.HasFood(foodItem))
            {
                UIManager.Instance?.ShowToast($"{foodItem.foodName} is already on the plate.");
                isScrolling = true;
                if (parentScrollRect != null) parentScrollRect.OnBeginDrag(eventData);
                return;
            }

            // Determine drag intention: Upward pull toward plate vs horizontal scrolling
            Vector2 delta = eventData.position - eventData.pressPosition;
            float absX = Mathf.Abs(delta.x);
            float dy = delta.y; // Positive means pulling upward toward the plate

            if (dy > 8f && dy > absX * 0.4f)
            {
                StartCardDrag(eventData);
            }
            else
            {
                isScrolling = true;
                if (parentScrollRect != null)
                {
                    parentScrollRect.OnBeginDrag(eventData);
                }
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (isScrolling)
            {
                // If user was scrolling horizontally but now pulls upward toward the plate
                Vector2 delta = eventData.position - eventData.pressPosition;
                if (delta.y > 20f && delta.y > Mathf.Abs(delta.x) * 0.5f && !isCardDragging)
                {
                    // Strict tracking check before initiating card drag
                    if (ARManager.Instance != null && !ARManager.Instance.IsTargetTracked)
                    {
                        UIManager.Instance?.ShowToast("Please point your camera at the Game Mat to detect the plate first!");
                        if (parentScrollRect != null) parentScrollRect.OnDrag(eventData);
                        return;
                    }

                    if (parentScrollRect != null) parentScrollRect.OnEndDrag(eventData);
                    isScrolling = false;
                    StartCardDrag(eventData);
                    return;
                }

                if (parentScrollRect != null)
                {
                    parentScrollRect.OnDrag(eventData);
                }
                return;
            }

            if (isCardDragging)
            {
                UpdateGhostPosition(eventData);
            }
        }

        private void StartCardDrag(PointerEventData eventData)
        {
            isCardDragging = true;
            isScrolling = false;

            if (rootCanvas == null) rootCanvas = GetComponentInParent<Canvas>();
            if (rootCanvas == null) return;

            // Automatically hide food info panel so the AR plate view is unobstructed
            UIManager.Instance?.HideFoodInfo();

            // CRITICAL: NEVER call CollapseDrawer() here!
            // Deactivating or collapsing the drawer/viewport mid-drag causes Unity's EventSystem
            // to drop pointer capture, which permanently freezes the ghost and breaks dragging!

            if (dragGhost != null)
            {
                Destroy(dragGhost);
            }

            // Create floating ghost preview as top-most child of rootCanvas
            dragGhost = new GameObject("DragGhost_" + foodItem.foodName);
            dragGhost.transform.SetParent(rootCanvas.transform, false);
            dragGhost.transform.SetAsLastSibling();

            ghostRect = dragGhost.AddComponent<RectTransform>();
            ghostRect.sizeDelta = new Vector2(130, 110);

            var img = dragGhost.AddComponent<Image>();
            img.color = new Color(0.14f, 0.18f, 0.26f, 0.94f);
            img.raycastTarget = false;

            var outline = dragGhost.AddComponent<Outline>();
            outline.effectColor = new Color(0.95f, 0.8f, 0.25f, 0.9f);
            outline.effectDistance = new Vector2(2, -2);

            // Food Icon in Drag Ghost
            var iconObj = new GameObject("GhostIcon");
            iconObj.transform.SetParent(dragGhost.transform, false);
            var iconRect = iconObj.AddComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0.5f, 0.68f);
            iconRect.anchorMax = new Vector2(0.5f, 0.68f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.sizeDelta = new Vector2(50, 50);

            var iconImg = iconObj.AddComponent<Image>();
            iconImg.sprite = UIManager.GetFoodSprite(foodItem);
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            var txtObj = new GameObject("GhostText");
            txtObj.transform.SetParent(dragGhost.transform, false);
            var txt = txtObj.AddComponent<TextMeshProUGUI>();
            var font = Resources.Load<TMP_FontAsset>("Fonts & Materials/Electronic Highway Sign SDF") ?? Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            if (font != null) txt.font = font;
            txt.text = foodItem.foodName;
            txt.fontSize = 13;
            txt.fontStyle = FontStyles.Bold;
            txt.alignment = TextAlignmentOptions.Center;
            txt.color = Color.white;
            txt.raycastTarget = false;

            var txtRect = txtObj.GetComponent<RectTransform>();
            txtRect.anchorMin = new Vector2(0.04f, 0.06f);
            txtRect.anchorMax = new Vector2(0.96f, 0.38f);
            txtRect.sizeDelta = Vector2.zero;

            UpdateGhostPosition(eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (isScrolling)
            {
                isScrolling = false;
                if (parentScrollRect != null)
                {
                    parentScrollRect.OnEndDrag(eventData);
                }
                return;
            }

            if (!isCardDragging) return;
            isCardDragging = false;

            if (dragGhost != null)
            {
                Destroy(dragGhost);
                dragGhost = null;
            }
            ghostRect = null;

            // Dropped above the bottom drawer area (over the AR plate view)
            if (eventData.position.y > Screen.height * 0.20f)
            {
                // Strict check: Is the AR Game Mat detected?
                if (ARManager.Instance != null && !ARManager.Instance.IsTargetTracked)
                {
                    UIManager.Instance?.ShowToast("Plate not detected! Point your camera at the Game Mat.");
                    return;
                }

                if (foodItem != null)
                {
                    UIManager.Instance?.HandleFoodCardDropped(foodItem);
                }
            }
            else
            {
                UIManager.Instance?.ShowToast("Returned to inventory.");
            }
        }

        private void UpdateGhostPosition(PointerEventData eventData)
        {
            if (ghostRect != null && rootCanvas != null)
            {
                Camera cam = (rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay) ? null : rootCanvas.worldCamera;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    rootCanvas.transform as RectTransform,
                    eventData.position,
                    cam,
                    out Vector2 localPoint
                );
                ghostRect.localPosition = localPoint;
            }
        }
    }
}
