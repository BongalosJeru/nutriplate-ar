using System;
using UnityEngine;
using Vuforia;

namespace NutriPlateAR.AR
{
    public class ARManager : MonoBehaviour
    {
        private static ARManager _instance;
        public static ARManager Instance
        {
            get => _instance != null ? _instance : null;
            set => _instance = value;
        }

        [Header("Target Configuration")]
        [SerializeField] private ObserverBehaviour targetObserver;
        [SerializeField] private string targetName = "NutriPlateAR_GameMat";

        [Header("Tracking Status")]
        [SerializeField] private bool isTargetTracked = false;
        public bool IsTargetTracked => isTargetTracked;

        [Header("Editor Simulation")]
        [Tooltip("If enabled in Editor without a webcam, simulates target detected for testing")]
        [SerializeField] private bool simulateTrackingInEditor = false;

        public event Action OnTargetFound;
        public event Action OnTargetLost;
        public event Action<string> OnTrackingStatusMessageChanged;

        public const string MSG_SCANNING = "Point your camera at the Game Mat to begin!";
        public const string MSG_TRACKED = "Game Mat detected! Start building your meal.";
        public const string MSG_LOST = "Plate not detected. Point your camera at the Game Mat.";

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            // Start each session with Game Mat scanning required
            isTargetTracked = false;
#if UNITY_EDITOR
            simulateTrackingInEditor = false;
#endif
        }

        private void Start()
        {
            if (targetObserver == null)
            {
                // Auto-detect observer behaviour on this GameObject or children/scene
                targetObserver = GetComponentInChildren<ObserverBehaviour>();
                if (targetObserver == null)
                {
                    var observers = FindObjectsByType<ObserverBehaviour>(FindObjectsInactive.Include);
                    foreach (var obs in observers)
                    {
                        if (obs.TargetName == targetName || string.IsNullOrEmpty(targetName))
                        {
                            targetObserver = obs;
                            break;
                        }
                    }
                }
            }

            if (targetObserver != null)
            {
                targetObserver.OnTargetStatusChanged += OnTargetStatusChanged;
                UpdateTrackingStatus(targetObserver.TargetStatus);
            }
            else
            {
                Debug.LogWarning("[ARManager] No ObserverBehaviour found for target: " + targetName);
                NotifyStatus(MSG_SCANNING);
            }
        }

        public void ResetTracking()
        {
            if (_instance == null) _instance = this;
            isTargetTracked = false;
#if UNITY_EDITOR
            simulateTrackingInEditor = false;
#endif
            NotifyStatus(MSG_SCANNING);
            OnTargetLost?.Invoke();
        }

#if UNITY_EDITOR
        private void Update()
        {
            // Allow press 'T' to toggle tracking lost / found in Editor testing
            try
            {
                if (UnityEngine.Input.GetKeyDown(KeyCode.T))
                {
                    bool newState = !isTargetTracked;
                    simulateTrackingInEditor = newState;
                    SetTrackedState(newState);
                    Debug.Log($"[ARManager] Editor toggled AR tracking: {newState} (simulateTrackingInEditor={simulateTrackingInEditor})");
                }
            }
            catch {}
        }

        public void EnableEditorSimulation(bool enable)
        {
            if (_instance == null) _instance = this;
            simulateTrackingInEditor = enable;
            SetTrackedState(enable);
            Debug.Log($"[ARManager] Editor simulation manually set to: {enable}");
        }
#endif

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }

            if (targetObserver != null)
            {
                targetObserver.OnTargetStatusChanged -= OnTargetStatusChanged;
            }
        }

        private void OnTargetStatusChanged(ObserverBehaviour observer, TargetStatus targetStatus)
        {
            UpdateTrackingStatus(targetStatus);
        }

        private void UpdateTrackingStatus(TargetStatus status)
        {
            bool tracked = status.Status == Status.TRACKED || status.Status == Status.EXTENDED_TRACKED;
#if UNITY_EDITOR
            if (simulateTrackingInEditor)
            {
                // In Editor simulation mode, if real Vuforia target is found, update to true.
                // If Vuforia reports not tracked, keep simulation active unless disabled.
                if (tracked)
                {
                    SetTrackedState(true);
                }
                return;
            }
#endif
            SetTrackedState(tracked);
        }

        public void SetTrackedState(bool tracked)
        {
            if (isTargetTracked == tracked) return;

            isTargetTracked = tracked;
            if (isTargetTracked)
            {
                Debug.Log("[ARManager] Target FOUND: " + targetName);
                NotifyStatus(MSG_TRACKED);
                OnTargetFound?.Invoke();
            }
            else
            {
                Debug.Log("[ARManager] Target LOST: " + targetName);
                NotifyStatus(MSG_LOST);
                OnTargetLost?.Invoke();
            }
        }

        private void NotifyStatus(string message)
        {
            OnTrackingStatusMessageChanged?.Invoke(message);
        }

        public void SetObserver(ObserverBehaviour observer)
        {
            if (targetObserver != null)
            {
                targetObserver.OnTargetStatusChanged -= OnTargetStatusChanged;
            }

            targetObserver = observer;
            if (targetObserver != null)
            {
                targetObserver.OnTargetStatusChanged += OnTargetStatusChanged;
                UpdateTrackingStatus(targetObserver.TargetStatus);
            }
        }
    }
}

