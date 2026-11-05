using Sisus.Init;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

public class GameplayUIController : MonoBehaviour<
	UnitSelectionController, 
	PlayerInteractionController, 
	ActionExecutor,
	CombatManager> {

	[SerializeField] private PanelRenderer m_panelRenderer;
	private UnitSelectionController m_selectionController;
	private PlayerInteractionController m_interactionController;
	private ActionExecutor m_actionExecutor;
	private CombatManager m_combatManager;

	private VisualElement m_root;

	private AbilityHotbarPresenter m_abilityHotbarPresenter;
	private TurnSystemPresenter m_turnSystemPresenter;

	protected override void Init(
		UnitSelectionController selectionController,
		PlayerInteractionController interactionController, 
		ActionExecutor actionExecutor,
		CombatManager combatManager) {

		m_selectionController = selectionController;
		m_interactionController = interactionController;
		m_actionExecutor = actionExecutor;
		m_combatManager = combatManager;

	}

	private void OnEnable() {

		if (m_panelRenderer != null)
			m_panelRenderer.RegisterUIReloadCallback(OnUIReaload);

	}

	private void OnDisable() {

		if (m_panelRenderer != null)
			m_panelRenderer.UnregisterUIReloadCallback(OnUIReaload);

		DisposePresenters();

	}

	private void InitializeAbilityHotbar(VisualElement root) {

		if (root == null || m_selectionController == null || m_interactionController == null ||
			m_actionExecutor == null || m_combatManager == null)
			return;

		VisualElement abilityBarRoot = root.Q<VisualElement>(
			"AbilityBar"
		);

		VisualElement nextButtonRoot = root.Q<VisualElement>(
			"NextButton"
		);
		
		VisualElement previousButtonRoot = root.Q<VisualElement>(
			"PreviousButton"
		);

		VisualElement endTurnButtonRoot = root.Q<VisualElement>(
			"EndTurnButton"
		);

		Button nextButton = nextButtonRoot as Button ?? nextButtonRoot?.Q<Button>();
		Button prevButton = previousButtonRoot as Button ?? previousButtonRoot?.Q<Button>();
		Button endTurnButton = endTurnButtonRoot as Button ?? endTurnButtonRoot?.Q<Button>();

		if (abilityBarRoot == null || 
			nextButton == null || 
			prevButton == null ||
			endTurnButton == null) {
			
			Debug.LogError("Ability hotbar requires AbilityBar, NextButton, PreviousButton and EndTurnButton.", this);
			return;

		}

		AbilityHotbarView abilityHotbarView = new AbilityHotbarView(
			abilityBarRoot,
			nextButton, 
			prevButton,
			endTurnButton
		);

		m_abilityHotbarPresenter = new AbilityHotbarPresenter(
			m_selectionController, 
			m_interactionController,
			m_actionExecutor,
			m_combatManager,
			abilityHotbarView
		);
		
		m_abilityHotbarPresenter.OnAbilitySelected += OnAbilitySelected;
		m_abilityHotbarPresenter.SetSelectedAbility(m_interactionController.ActiveAbility);

	}

	private void InitializeTurnSystem(VisualElement root) {

		if (root == null || m_combatManager == null)
			return;

		VisualElement turnStatusPanel = root.Q<VisualElement>(
			"TurnStatusPanel"
		);

		if (turnStatusPanel == null) {
			Debug.LogError("Ability hotbar requires AbilityBar, NextButton, PreviousButton and EndTurnButton.", this);
			return;
		}

		TurnSystemView turnSystemView = new TurnSystemView(
			turnStatusPanel
		);

		m_turnSystemPresenter = new TurnSystemPresenter(
			m_combatManager,
			turnSystemView
		);

	}

	private void DisposePresenters() {
		
		if (m_abilityHotbarPresenter != null)
			m_abilityHotbarPresenter.OnAbilitySelected -= OnAbilitySelected;

		m_abilityHotbarPresenter?.Dispose();
		m_abilityHotbarPresenter = null;

		m_turnSystemPresenter?.Dispose();
		m_turnSystemPresenter = null;

	}

	private void OnAbilitySelected(AbilityInstance abilityInstance) {
		
		if (m_interactionController != null && m_interactionController.isActiveAndEnabled)
			m_interactionController.SetActiveAbility(abilityInstance);

	}

	private void OnUIReaload(
		PanelRenderer renderer,
		VisualElement root,
		int version) {

		DisposePresenters();
		m_root = root;

		if (root == null)
			return;

		root.pickingMode = PickingMode.Ignore;
		if (isActiveAndEnabled) {
			InitializeAbilityHotbar(root);
			InitializeTurnSystem(root);
		}

	}

}
