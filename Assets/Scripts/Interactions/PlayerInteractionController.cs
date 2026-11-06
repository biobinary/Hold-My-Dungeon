using System;
using UnityEngine;
using Sisus.Init;

[Service(LoadScene = "PreloadScene")]
public class PlayerInteractionController : MonoBehaviour<
	GridSystem, 
	UnitSelectionController,
	CombatManager,
	ActionExecutor, 
	TargetingPreviewPresenter> {

	public event Action<AbilityDefinition> OnActiveAbilityChanged;

	public AbilityDefinition ActiveAbility { get; private set; }

	[Header("References")]
	[SerializeField] private PlayerInteractionInputHandler m_inputHandler;

	private GridSystem m_gridSystem;
	private UnitSelectionController m_selectionController;
	private CombatManager m_combatManager;
	private ActionExecutor m_actionExecutor;
	private TargetingPreviewPresenter m_previewPresenter;

	private IInteractionMode m_defaultMode;
	private IInteractionMode m_activeMode;

	protected override void Init(
		GridSystem gridSystem, 
		UnitSelectionController selectionController, 
		CombatManager turnSession,
		ActionExecutor actionExecutor,
		TargetingPreviewPresenter previewPresenter) {
		
		m_gridSystem = gridSystem;
		m_selectionController = selectionController;
		m_combatManager = turnSession;
		m_actionExecutor = actionExecutor;
		m_previewPresenter = previewPresenter;
	
	}

	protected override void OnAwake() {
		
		m_defaultMode = new DefaultMode(
			m_gridSystem, 
			m_selectionController,
			m_combatManager,
			m_actionExecutor, 
			m_previewPresenter
		);
		
		ValidateInputHandler();

	}

	private bool ValidateInputHandler() {

		if (m_inputHandler != null)
			return true;

		Debug.LogError("PlayerInteractionController requires a PlayerInteractionInputHandler reference.", this);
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

		if (abilityInstance == null || !abilityInstance.IsReady ||
			abilityInstance.Definition == null || abilityInstance.Definition.TargetingStrategy == null)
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
			abilityInstance
		);

		SetMode(abilityMode, abilityInstance);

	}

	public void ReturnToDefault() {
		if (isActiveAndEnabled)
			ResetInteraction();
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

	private void OnMouseRightClicked() {
		if (isActiveAndEnabled)
			m_activeMode?.OnRightClicked();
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
	
	}

	private void SetMode(IInteractionMode nextMode, AbilityInstance activeAbility = null) {
		
		IInteractionMode previousMode = m_activeMode;
		m_activeMode = null;
		ActiveAbility = null;

		try {
			previousMode?.OnExit();
		
		} finally {
			m_previewPresenter?.ClearPreview();
			m_inputHandler?.ClearHoveredTarget();
		
		}
		
		m_activeMode = nextMode;
		ActiveAbility = activeAbility != null ? activeAbility.Definition : null;
		
		m_activeMode?.OnEnter();
		OnActiveAbilityChanged?.Invoke(ActiveAbility);

	}

}
