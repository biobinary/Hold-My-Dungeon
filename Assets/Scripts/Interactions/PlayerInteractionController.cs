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

		if (m_inputHandler != null) {
			m_inputHandler.OnLeftClick += OnMouseLeftClicked;
			m_inputHandler.OnRightClick += OnMouseRightClicked;
		}

		SetMode(m_defaultMode);

	}

	private void OnDisable() {

		if (m_selectionController != null)
			m_selectionController.OnSelectionChanged -= OnUnitSelectionChanged;

		if (m_inputHandler != null) {
			m_inputHandler.OnLeftClick -= OnMouseLeftClicked;
			m_inputHandler.OnRightClick -= OnMouseRightClicked;
		}

		SetMode(null);

	}

	public void SetActiveAbility(AbilityInstance abilityInstance) {
		
		if (!isActiveAndEnabled || m_defaultMode == null)
			return;

		if (abilityInstance == null || abilityInstance.Definition == null)
			return;

		Unit caster = m_selectionController.SelectedUnit;
		if (caster == null)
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
			SetMode(m_defaultMode);
	}

	private void OnUnitSelectionChanged(Unit previous, Unit current) {
		if (ActiveAbility != null)
			ReturnToDefault();
	}

	private void OnMouseLeftClicked(WorldTarget target) {
		m_activeMode?.OnLeftClicked(target);
	}

	private void OnMouseRightClicked() {
		m_activeMode?.OnRightClicked();
	}

	private void Update() {
		if (!ValidateInputHandler())
			return;

		WorldTarget currentHoveredTarget = m_inputHandler.HoveredTarget;
		m_activeMode?.Tick(currentHoveredTarget);
	}

	private void SetMode(IInteractionMode nextMode, AbilityInstance activeAbility = null) {
		
		if (ReferenceEquals(nextMode, m_activeMode))
			return;

		m_activeMode?.OnExit();
		
		m_activeMode = nextMode;
		ActiveAbility = activeAbility != null ? activeAbility.Definition : null;
		
		m_activeMode?.OnEnter();
		OnActiveAbilityChanged?.Invoke(ActiveAbility);

	}

}
