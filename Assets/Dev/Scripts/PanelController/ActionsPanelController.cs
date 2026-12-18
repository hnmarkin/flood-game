using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;
using FloodGame.UI.Navigation;
using NavigationUIManager = FloodGame.UI.Navigation.UIManager;

public class ActionsPanelController : MonoBehaviour
{
    private const string PlaceBarrierButtonName = "action_Button1";
    private const string ShelterCandidateButtonName = "action_Button2";
    private const string EvacuationButtonName = "action_Button5";
    private const string CommunicationButtonName = "action_Button6";
    private const string PreparationCardsButtonName = "action_Button7";
    private const string ActiveButtonClassName = "action-button-active";

    [Header("References")]
    [SerializeField] private UIDocument actionsUIDocument;
    [SerializeField] private BarrierController barrierController;
    [SerializeField] private ShelterController shelterController;
    [SerializeField] private EvacuationController evacuationController;
    [SerializeField] private CommunicationController communicationTowerController;
    [SerializeField] private NavigationUIManager uiManager;

    [Header("Debug")]
    [SerializeField] private bool debugLogs = true;

    private Button _placeBarrierButton;
    private Button _shelterCandidateButton;
    private Button _evacuationButton;
    private Button _communicationButton;
    private Button _preparationCardsButton;
    private Coroutine _bindRoutine;
    private bool _placeBarrierBound;
    private bool _shelterCandidateBound;
    private bool _evacuationBound;
    private bool _communicationBound;
    private bool _preparationCardsBound;
    private bool _isSubscribedToBarrierMode;
    private bool _isSubscribedToEvacuationPreview;
    private bool _isSubscribedToCommunicationMode;
    private NavigationUIManager _subscribedUIManager;
    private VisualElement _panelRoot;
    private bool _isEnabled;

    private void Awake()
    {
        ResolveReferences();
    }

    private void OnEnable()
    {
        _isEnabled = true;
        ResolveReferences();
        TryBindButtons();

        if (!AreButtonsBound() && _bindRoutine == null)
            _bindRoutine = StartCoroutine(BindButtonsWhenReady());

        SubscribeToExternalState();
        RefreshButtonStates();
    }

    private void OnDisable()
    {
        _isEnabled = false;
        if (_bindRoutine != null)
        {
            StopCoroutine(_bindRoutine);
            _bindRoutine = null;
        }

        UnsubscribeFromExternalState();
        UnbindButtons();
    }

    // UIManager injects only this panel's cloned subtree, not the shared root.
    public void SetPanelRoot(VisualElement panelRoot, NavigationUIManager manager)
    {
        if (!ReferenceEquals(_panelRoot, panelRoot))
            UnbindButtons();

        _panelRoot = panelRoot;
        uiManager = manager;
        if (!_isEnabled)
            return;

        SubscribeToExternalState();
        TryBindButtons();
        RefreshButtonStates();
    }

    public void ReleasePanelRoot(VisualElement panelRoot)
    {
        if (!ReferenceEquals(_panelRoot, panelRoot))
            return;

        UnbindButtons();
        UnsubscribeFromNavigationState();
        _panelRoot = null;
        uiManager = null;
    }

    public void EnterPlaceBarriersMode()
    {
        if (barrierController == null)
        {
            Debug.LogWarning("[ActionsPanelController] BarrierController is not assigned.");
            return;
        }

        barrierController.EnablePlaceBarrierMode();

        if (debugLogs)
            Debug.Log("[ActionsPanelController] Requested Place Barriers mode from BarrierController.");
    }

    public void TogglePlaceBarriersMode()
    {
        if (barrierController == null)
        {
            barrierController = FindFirstObjectByType<BarrierController>();
            SubscribeToExternalState();
        }

        if (barrierController == null)
        {
            Debug.LogWarning("[ActionsPanelController] BarrierController is not assigned.");
            return;
        }

        barrierController.ToggleBuildModeFromUI();
        RefreshButtonStates();

        if (debugLogs)
            Debug.Log("[ActionsPanelController] action_Button1 toggled Place Barriers mode.");
    }

    public void ToggleShelterCandidateMode()
    {
        if (shelterController == null)
        {
            Debug.LogWarning("[ActionsPanelController] ShelterController is not assigned.");
            return;
        }

        shelterController.ToggleShelterCandidates();

        if (debugLogs)
            Debug.Log("[ActionsPanelController] Toggled Shelter Candidate mode.");
    }

    public void ToggleEvacuationPreview()
    {
        if (evacuationController == null)
            evacuationController = FindFirstObjectByType<EvacuationController>();

        SubscribeToExternalState();

        if (evacuationController == null)
        {
            Debug.LogWarning("[ActionsPanelController] EvacuationController is not assigned.");
            return;
        }

        evacuationController.ToggleEvacuationPreview();
        RefreshButtonStates();

        if (debugLogs)
            Debug.Log("[ActionsPanelController] Toggled Evacuation Preview mode.");
    }

    public void ToggleEvacuationPreviewMode()
    {
        ToggleEvacuationPreview();
    }

    public void ToggleCommunicationMode()
    {
        if (communicationTowerController == null)
        {
            communicationTowerController = FindFirstObjectByType<CommunicationController>();

            if (communicationTowerController == null)
                communicationTowerController = CreateRuntimeCommunicationTowerController();

            SubscribeToExternalState();
        }

        if (communicationTowerController == null)
        {
            Debug.LogWarning("[ActionsPanelController] CommunicationTowerController is not assigned.");
            return;
        }

        communicationTowerController.ToggleCommunicationMode();
        RefreshButtonStates();

        if (debugLogs)
            Debug.Log("[ActionsPanelController] action_Button6 toggled Communication mode.");
    }

    public bool TogglePreparationCardsUI()
    {
        if (uiManager == null)
        {
            Debug.LogWarning("[ActionsPanelController] UIManager is not assigned. Configure the shared UI root and templates before opening Preparation Cards.");
            return false;
        }

        if (!uiManager.IsInitialized)
        {
            Debug.LogWarning("[ActionsPanelController] UIManager is not ready. Check the shared root and template assignments.");
            return false;
        }

        bool toggled = uiManager.TogglePanel(UIPanelId.PreparationCards);
        RefreshButtonStates();

        if (toggled && debugLogs)
            Debug.Log("[ActionsPanelController] action_Button7 toggled PreparationCards UI.");

        return toggled;
    }

    private void ResolveReferences()
    {
        if (actionsUIDocument == null)
            actionsUIDocument = GetComponent<UIDocument>();

        if (barrierController == null)
            barrierController = FindFirstObjectByType<BarrierController>();

        if (shelterController == null)
            shelterController = FindFirstObjectByType<ShelterController>();

        if (evacuationController == null)
            evacuationController = FindFirstObjectByType<EvacuationController>();

        if (communicationTowerController == null)
            communicationTowerController = FindFirstObjectByType<CommunicationController>();

        if (communicationTowerController == null)
            communicationTowerController = CreateRuntimeCommunicationTowerController();
    }

    private CommunicationController CreateRuntimeCommunicationTowerController()
    {
        GameObject controllerObject = new GameObject("CommunicationTowerController");
        CommunicationController controller = controllerObject.AddComponent<CommunicationController>();

        if (debugLogs)
            Debug.Log("[ActionsPanelController] Created runtime CommunicationTowerController because none was present in the scene.");

        return controller;
    }

    private IEnumerator BindButtonsWhenReady()
    {
        const int maxFramesToWait = 30;
        int waitedFrames = 0;

        while (!AreButtonsBound() && waitedFrames < maxFramesToWait)
        {
            TryBindButtons();

            if (AreButtonsBound())
                break;

            waitedFrames++;
            yield return null;
        }

        if (!_placeBarrierBound)
            Debug.LogWarning("[ActionsPanelController] Could not bind action_Button1 from the assigned UIDocument.");

        if (!_shelterCandidateBound)
            Debug.LogWarning("[ActionsPanelController] Could not bind action_Button2 from the assigned UIDocument.");

        if (!_evacuationBound)
            Debug.LogWarning("[ActionsPanelController] Could not bind action_Button5 from the assigned UIDocument.");

        if (!_communicationBound)
            Debug.LogWarning("[ActionsPanelController] Could not bind action_Button6 from the assigned UIDocument.");

        if (!_preparationCardsBound)
            Debug.LogWarning("[ActionsPanelController] Could not bind action_Button7 from the assigned UIDocument.");

        _bindRoutine = null;
    }

    private void TryBindButtons()
    {
        VisualElement root = _panelRoot ?? actionsUIDocument?.rootVisualElement?.Q<VisualElement>("actions_root");

        if (root == null)
            return;

        if (!_placeBarrierBound)
        {
            _placeBarrierButton = root.Q<Button>(PlaceBarrierButtonName);

            if (_placeBarrierButton != null)
            {
                _placeBarrierButton.clicked += OnPlaceBarrierClicked;
                _placeBarrierBound = true;
            }
        }

        if (!_shelterCandidateBound)
        {
            _shelterCandidateButton = root.Q<Button>(ShelterCandidateButtonName);

            if (_shelterCandidateButton != null)
            {
                _shelterCandidateButton.clicked += OnShelterCandidateClicked;
                _shelterCandidateBound = true;
            }
        }

        if (!_evacuationBound)
        {
            _evacuationButton = root.Q<Button>(EvacuationButtonName);

            if (_evacuationButton != null)
            {
                _evacuationButton.clicked += OnEvacuationClicked;
                _evacuationBound = true;
            }
        }

        if (!_preparationCardsBound)
        {
            _preparationCardsButton = root.Q<Button>(PreparationCardsButtonName);

            if (_preparationCardsButton != null)
            {
                _preparationCardsButton.clicked += OnPreparationCardsClicked;
                _preparationCardsBound = true;
            }
        }

        if (!_communicationBound)
        {
            _communicationButton = root.Q<Button>(CommunicationButtonName);

            if (_communicationButton != null)
            {
                _communicationButton.clicked += OnCommunicationClicked;
                _communicationBound = true;
                communicationTowerController?.NotifyActionButtonConnected();
            }
        }

        RefreshPreparationCardsButtonState();
    }

    private void UnbindButtons()
    {
        if (_placeBarrierBound && _placeBarrierButton != null)
        {
            _placeBarrierButton.clicked -= OnPlaceBarrierClicked;
            _placeBarrierButton = null;
            _placeBarrierBound = false;
        }

        if (_shelterCandidateBound && _shelterCandidateButton != null)
        {
            _shelterCandidateButton.clicked -= OnShelterCandidateClicked;
            _shelterCandidateButton = null;
            _shelterCandidateBound = false;
        }

        if (_evacuationBound && _evacuationButton != null)
        {
            _evacuationButton.clicked -= OnEvacuationClicked;
            _evacuationButton = null;
            _evacuationBound = false;
        }

        if (_preparationCardsBound && _preparationCardsButton != null)
        {
            _preparationCardsButton.clicked -= OnPreparationCardsClicked;
            _preparationCardsButton = null;
            _preparationCardsBound = false;
        }

        if (_communicationBound && _communicationButton != null)
        {
            _communicationButton.clicked -= OnCommunicationClicked;
            _communicationButton = null;
            _communicationBound = false;
        }
    }

    private void OnPlaceBarrierClicked()
    {
        TogglePlaceBarriersMode();
    }

    private void OnShelterCandidateClicked()
    {
        ToggleShelterCandidateMode();
    }

    private void OnEvacuationClicked()
    {
        ToggleEvacuationPreview();
    }

    private void OnPreparationCardsClicked()
    {
        TogglePreparationCardsUI();
    }

    private void OnCommunicationClicked()
    {
        ToggleCommunicationMode();
    }

    private void SubscribeToExternalState()
    {
        if (!_isSubscribedToBarrierMode && barrierController != null)
        {
            barrierController.ZoneBoundaryModeChanged += OnZoneBoundaryModeChanged;
            _isSubscribedToBarrierMode = true;
        }

        if (!_isSubscribedToCommunicationMode && communicationTowerController != null)
        {
            communicationTowerController.CommunicationModeChanged += OnCommunicationModeChanged;
            _isSubscribedToCommunicationMode = true;
        }

        if (!_isSubscribedToEvacuationPreview && evacuationController != null)
        {
            evacuationController.OnEvacuationRoutesBuilt += OnEvacuationPreviewStateChanged;
            evacuationController.OnEvacuationRoutesHidden += OnEvacuationPreviewStateChanged;
            _isSubscribedToEvacuationPreview = true;
        }

        SubscribeToNavigationState();
    }

    private void SubscribeToNavigationState()
    {
        if (!_isEnabled)
            return;

        if (_subscribedUIManager != uiManager)
            UnsubscribeFromNavigationState();

        if (uiManager != null)
        {
            if (_subscribedUIManager == null)
            {
                uiManager.PanelVisibilityChanged += OnPanelVisibilityChanged;
                _subscribedUIManager = uiManager;
            }
        }
    }

    private void UnsubscribeFromExternalState()
    {
        if (_isSubscribedToBarrierMode && barrierController != null)
        {
            barrierController.ZoneBoundaryModeChanged -= OnZoneBoundaryModeChanged;
            _isSubscribedToBarrierMode = false;
        }

        if (_isSubscribedToCommunicationMode && communicationTowerController != null)
        {
            communicationTowerController.CommunicationModeChanged -= OnCommunicationModeChanged;
            _isSubscribedToCommunicationMode = false;
        }

        if (_isSubscribedToEvacuationPreview && evacuationController != null)
        {
            evacuationController.OnEvacuationRoutesBuilt -= OnEvacuationPreviewStateChanged;
            evacuationController.OnEvacuationRoutesHidden -= OnEvacuationPreviewStateChanged;
            _isSubscribedToEvacuationPreview = false;
        }

        UnsubscribeFromNavigationState();
    }

    private void UnsubscribeFromNavigationState()
    {
        if (_subscribedUIManager != null)
            _subscribedUIManager.PanelVisibilityChanged -= OnPanelVisibilityChanged;
        _subscribedUIManager = null;
    }

    private void OnZoneBoundaryModeChanged(bool isActive)
    {
        SetButtonActive(_placeBarrierButton, isActive);
    }

    private void OnPanelVisibilityChanged(UIPanelId panelId, bool _)
    {
        if (panelId == UIPanelId.PreparationCards)
            RefreshPreparationCardsButtonState();
    }

    private void OnCommunicationModeChanged(bool isActive)
    {
        SetButtonActive(_communicationButton, isActive);
    }

    private void OnEvacuationPreviewStateChanged()
    {
        SetButtonActive(
            _evacuationButton,
            evacuationController != null && evacuationController.IsPreviewModeActive
        );
    }

    private void RefreshButtonStates()
    {
        SetButtonActive(
            _placeBarrierButton,
            barrierController != null && barrierController.IsZoneBoundaryModeActive
        );

        RefreshPreparationCardsButtonState();

        SetButtonActive(
            _evacuationButton,
            evacuationController != null && evacuationController.IsPreviewModeActive
        );

        SetButtonActive(
            _communicationButton,
            communicationTowerController != null && communicationTowerController.IsCommunicationModeActive
        );
    }

    private void SetButtonActive(Button button, bool isActive)
    {
        if (button == null)
            return;

        if (isActive)
            button.AddToClassList(ActiveButtonClassName);
        else
            button.RemoveFromClassList(ActiveButtonClassName);
    }

    private void RefreshPreparationCardsButtonState()
    {
        SetButtonActive(
            _preparationCardsButton,
            uiManager != null && uiManager.GetPanelVisibility(UIPanelId.PreparationCards)
        );
    }

    private bool AreButtonsBound()
    {
        return _placeBarrierBound &&
               _shelterCandidateBound &&
               _evacuationBound &&
               _communicationBound &&
               _preparationCardsBound;
    }
}
