using System;
using UnityEngine;
using Sisus.Init;

[Service(LoadScene = "PreloadScene")]
public class PlayerInteractionController : MonoBehaviour<
	GridSystem, 
	UnitSelectionController,
	CombatManager,
	ActionExecutor, 
	TargetingPreviewPresenter,
	AbilityVFXController,
	AbilitySFXController> {

	public event Action<AbilityDefinition> OnActiveAbilityChanged;
	public event Action<int> OnExpectedActionPointChanged;
	public event Action<Unit> OnInspectRequested;

	public int ExpectedActionPointCost { get; private set; } = 0;

	public AbilityDefinition ActiveAbility { get; private set; }

	[Header("References")]
	[SerializeField] private PlayerInteractionInputHandler m_inputHandler;

	private GridSystem m_gridSystem;
	private UnitSelectionController m_selectionController;
	private CombatManager m_combatManager;
	private ActionExecutor m_actionExecutor;
	private TargetingPreviewPresenter m_previewPresenter;
	private AbilityVFXController m_abilityVFXController;
	private AbilitySFXController m_abilitySFXController;

	private IInteractionMode m_defaultMode;
	private IInteractionMode m_activeMode;

	protected override void Init(
		GridSystem gridSystem, 
		UnitSelectionController selectionController, 
		CombatManager turnSession,
		ActionExecutor actionExecutor,
		TargetingPreviewPresenter previewPresenter,
		AbilityVFXController abilityVFXController,
		AbilitySFXController abilitySFXController) {
		
		m_gridSystem = gridSystem;
		m_selectionController = selectionController;
		m_combatManager = turnSession;
		m_actionExecutor = actionExecutor;
		m_previewPresenter = previewPresenter;
		m_abilityVFXController = abilityVFXController;
		m_abilitySFXController = abilitySFXController;
	
	}

	protected override void OnAwake() {
		
		m_defaultMode = new DefaultMode(
			m_gridSystem, 
			m_selectionController,
			m_combatManager,
			m_actionExecutor, 
			m_previewPresenter,
			RequestInspect
		);
		
		ValidateInputHandler();

	}

	private bool ValidateInputHandler() {

		if (m_inputHandler != null)
			return true;

		Debug.LogError(
			"PlayerInteractionController requires a PlayerInteractionInputHandler reference.", 
			this
		);
		
		enabled = false;
		return false;

	}

	private void OnEnable() {

		if (!ValidateInputHandler())
			return;

		if (m_selectionController != null)
			m_selectionController.OnSelectionChanged += OnUnitSelectionChanged;

		if (m_combatManager != null) {
			m_combatManager.UnitTurnEnded += OnUnitTurnEnded;
			m_combatManager.TurnChanged += ResetInteraction;
			m_combatManager.CombatStarted += ResetInteraction;
			m_combatManager.CombatEnded += ResetInteraction;
		}

		if (m_actionExecutor != null)
			m_actionExecutor.OnBusyChanged += OnBusyChanged;

		if (m_inputHandler != null) {
			m_inputHandler.OnLeftClick += OnMouseLeftClicked;
			m_inputHandler.OnRightClick += OnMouseRightClicked;
		}

		ResetInteraction();

	}

	private void OnDisable() {

		if (m_selectionController != null)
			m_selectionController.OnSelectionChanged -= OnUnitSelectionChanged;

		if (m_combatManager != null) {
			m_combatManager.UnitTurnEnded -= OnUnitTurnEnded;
			m_combatManager.TurnChanged -= ResetInteraction;
			m_combatManager.CombatStarted -= ResetInteraction;
			m_combatManager.CombatEnded -= ResetInteraction;
		}

		if (m_actionExecutor != null)
			m_actionExecutor.OnBusyChanged -= OnBusyChanged;

		if (m_inputHandler != null) {
			m_inputHandler.OnLeftClick -= OnMouseLeftClicked;
			m_inputHandler.OnRightClick -= OnMouseRightClicked;
		}

		SetMode(null);

	}

	public void SetActiveAbility(AbilityInstance abilityInstance) {
		
		if (!isActiveAndEnabled || m_defaultMode == null ||
			m_inputHandler == null || !m_inputHandler.IsInputAvailable ||
			!m_actionExecutor.isActiveAndEnabled || m_actionExecutor.IsExecuting)
			return;

		if (abilityInstance == null || 
			!abilityInstance.IsReady ||
			abilityInstance.Definition == null || 
			abilityInstance.Definition.TargetingStrategy == null)
			return;

		Unit caster = m_selectionController.SelectedUnit;
		if (caster == null || caster.UnitFaction != UnitFaction.Player || !m_combatManager.CanAct(caster))
			return;

		AbilityTargetingMode abilityMode = new(
			caster, 
			this, 
			m_actionExecutor,
			m_combatManager,
			m_previewPresenter, 
			m_abilityVFXController,
			abilityInstance,
			m_abilitySFXController
		);

		SetMode(abilityMode, abilityInstance);

	}

	public void ReturnToDefault() {
		if (isActiveAndEnabled)
			ResetInteraction();
	}

	private void SetExpectedActionPointCost(int cost) {

		cost = Mathf.Max(0, cost);

		if (ExpectedActionPointCost == cost)
			return;

		ExpectedActionPointCost = cost;
		OnExpectedActionPointChanged?.Invoke(cost);
	
	}

	private void RefreshExpectedActionPointCost() {

		if (!isActiveAndEnabled) {
			SetExpectedActionPointCost(0);
			return;
		}

		if (m_inputHandler == null || !m_inputHandler.IsInputAvailable) {
			SetExpectedActionPointCost(0);
			return;
		}

		if (m_combatManager == null || !m_combatManager.IsInCombat) {
			SetExpectedActionPointCost(0);
			return;
		}

		if (m_actionExecutor == null ||
			!m_actionExecutor.isActiveAndEnabled ||
			m_actionExecutor.IsExecuting) {
			SetExpectedActionPointCost(0);
			return;
		}

		int cost = m_activeMode?.ExpectedActionPointCost ?? 0;
		SetExpectedActionPointCost(cost);

	}

	private void OnUnitSelectionChanged(Unit previous, Unit current) {
		ResetInteraction();
	}

	private void OnUnitTurnEnded(Unit unit) {
		if (unit == m_selectionController.SelectedUnit)
			ResetInteraction();
	}

	private void OnBusyChanged() {
		if (m_actionExecutor.IsExecuting || !m_actionExecutor.isActiveAndEnabled)
			ResetInteraction();
	}

	private void ResetInteraction() {
		
		bool canReceiveInput = isActiveAndEnabled &&
			m_inputHandler != null && 
			m_inputHandler.IsInputAvailable &&
			m_actionExecutor != null && 
			m_actionExecutor.isActiveAndEnabled;

		SetMode(canReceiveInput ? m_defaultMode : null);

	}

	private void OnMouseLeftClicked(WorldTarget target) {
		if (isActiveAndEnabled)
			m_activeMode?.OnLeftClicked(target);
	}

	private void OnMouseRightClicked(WorldTarget target) {
		if (isActiveAndEnabled)
			m_activeMode?.OnRightClicked(target);
	}

	private void RequestInspect(Unit unit) {
		OnInspectRequested?.Invoke(unit);
	}

	private void Update() {
		
		if (!ValidateInputHandler())
			return;

		if (!m_inputHandler.IsInputAvailable || !m_actionExecutor.isActiveAndEnabled) {
			if (m_activeMode != null)
				ResetInteraction();
			return;
		}

		if (m_activeMode == null)
			ResetInteraction();

		WorldTarget currentHoveredTarget = m_inputHandler.HoveredTarget;
		
		m_activeMode?.Tick(currentHoveredTarget);
		RefreshExpectedActionPointCost();
	
	}

	private void SetMode( 
		IInteractionMode nextMode, AbilityInstance activeAbility = null) {

		IInteractionMode previousMode = m_activeMode;

		m_activeMode = null;
		ActiveAbility = null;
		SetExpectedActionPointCost(0);

		try {
			previousMode?.OnExit();

		} finally {
			if (m_previewPresenter != null)
				m_previewPresenter.ClearPreview();

			m_inputHandler?.SetWorldRaycastMaskOverride(null);
		}

		m_activeMode = nextMode;
		ActiveAbility = activeAbility?.Definition;

		if (ActiveAbility?.TargetRules?.Selection == AbilityTargetSelection.SingleGridCell)
			m_inputHandler?.SetWorldRaycastMaskOverride(LayerMask.GetMask("Floor"));

		m_activeMode?.OnEnter();

		RefreshExpectedActionPointCost();
		OnActiveAbilityChanged?.Invoke(ActiveAbility);
	
	}

}
