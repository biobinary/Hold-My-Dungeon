using System;
using UnityEngine;

public class AbilityTargetingMode : IInteractionMode {

	private readonly Unit m_caster;
	private readonly PlayerInteractionController m_controller;
	private readonly ActionExecutor m_actionExecutor;
	private readonly CombatManager m_combatManager;
	private readonly TargetingPreviewPresenter m_previewPresenter;
	private readonly AbilityVFXController m_abilityVFXController;
	private readonly AbilityInstance m_abilityInstance;
	private readonly AbilitySFXController m_abilitySFXController;

	private readonly UnitVFXAnchors m_vfxAnchors;
	private VFXHandle m_prepareVFXHandle;

	private IAbilityTargetingSession m_targetingSession;
	private bool m_isActive;

	public int ExpectedActionPointCost =>
		m_isActive ? (m_abilityInstance?.Definition?.APCost ?? 0) : 0;

	public AbilityTargetingMode(
		Unit caster, 
		PlayerInteractionController controller,
		ActionExecutor actionExecutor,
		CombatManager combatManager,
		TargetingPreviewPresenter previewPresenter, 
		AbilityVFXController abilityVFXController,
		AbilityInstance abilityInstance,
		AbilitySFXController abilitySFXController) {
		
		m_caster = caster;
		m_controller = controller;
		m_actionExecutor = actionExecutor;
		m_combatManager = combatManager;
		m_previewPresenter = previewPresenter;
		m_abilityVFXController = abilityVFXController;
		m_abilityInstance = abilityInstance;
		m_abilitySFXController = abilitySFXController;

		m_vfxAnchors = caster != null
			? caster.GetComponent<UnitVFXAnchors>() : null;

	}

	public void OnEnter() {

		m_isActive = true;
		if (!EnsureValidContext())
			return;

		AbilityDefinition definition = m_abilityInstance.Definition;
		AbilityTargetingStrategy targetingStrategy = definition.TargetingStrategy;
		
		m_targetingSession = targetingStrategy.CreateSession(
			m_caster,
			m_actionExecutor,
			m_combatManager,
			m_previewPresenter,
			definition
		);

		if (m_targetingSession == null) {
			m_controller.ReturnToDefault();
			return;
		}

		m_targetingSession.OnComplete += OnTargetingSessionCompleted;
		m_targetingSession.OnCancel += OnTargetingSessionCanceled;

		UnitAbilityAnimator abilityAnimator = m_caster.UnitAbilityAnimator;
		if (abilityAnimator != null)
			abilityAnimator.PlayPrepare(definition.AnimationData);

		if (m_vfxAnchors != null) {
			
			m_prepareVFXHandle?.Stop();
			m_prepareVFXHandle = m_abilityVFXController.PlayPrepare(
				definition.VFXProfile,
				m_vfxAnchors.CreateContext()
			);

		}

		m_abilitySFXController?.Play(definition.SFXProfile, AbilitySFXPhase.Prepare, m_caster.transform);
		m_targetingSession.OnEnter();

	}

	public void OnLeftClicked(WorldTarget target) {
		
		if (EnsureValidContext())
			m_targetingSession?.Next(target);

	}

	public void Tick(WorldTarget target) {
		
		if (EnsureValidContext())
			m_targetingSession?.Tick(target);
	
	}

	public void OnRightClicked(WorldTarget target) {
	
		if (EnsureValidContext())
			m_targetingSession?.Back();
	
	}

	public void OnExit() {

		if (!m_isActive && m_targetingSession == null)
			return;

		m_isActive = false;
		IAbilityTargetingSession session = m_targetingSession;
		m_targetingSession = null;

		try {
		
			if (session != null) {
				session.OnComplete -= OnTargetingSessionCompleted;
				session.OnCancel -= OnTargetingSessionCanceled;
				session.OnExit();
			}
		
		} finally {

			m_prepareVFXHandle?.Stop();
			m_prepareVFXHandle = null;

			if (m_caster != null) {
				
				UnitAbilityAnimator abilityAnimator = m_caster.UnitAbilityAnimator;
				
				if (abilityAnimator != null)
					abilityAnimator.CancelPrepare();

			}
		
		}

	}

	public void OnTargetingSessionCompleted(AbilityTarget abilityTarget) {

		if (!EnsureValidContext() || m_targetingSession == null)
			return;

		try {
		
			bool accepted = m_actionExecutor.TryExecuteAbility(
				m_caster, 
				m_abilityInstance, 
				abilityTarget
			);

			if (!accepted)
				Debug.Log("Cannot execute action.");

		} finally {
			m_controller.ReturnToDefault();
		
		}

	}

	public void OnTargetingSessionCanceled() {
		if (m_isActive)
			m_controller.ReturnToDefault();
	}

	private bool EnsureValidContext() {
		
		if (!m_isActive)
			return false;

		if (CanTarget())
			return true;

		m_controller.ReturnToDefault();
		return false;
	
	}

	private bool CanTarget() {
		
		if (m_caster == null ||
			!m_caster.isActiveAndEnabled ||
			!m_caster.IsAlive ||
			m_caster.IsKnockdown ||
			m_caster.UnitFaction != UnitFaction.Player ||
			!m_caster.IsOnGrid)
			return false;

		if (m_abilityInstance == null ||
			!m_abilityInstance.IsReady ||
			m_abilityInstance.Definition?.TargetingStrategy == null)
			return false;

		UnitAbilitySet abilitySet = m_caster.UnitAbilitySet;
		if (abilitySet == null || !abilitySet.Contains(m_abilityInstance))
			return false;

		if (m_actionExecutor == null ||
			!m_actionExecutor.isActiveAndEnabled ||
			m_actionExecutor.IsExecuting)
			return false;

		if (m_combatManager == null || !m_combatManager.CanAct(m_caster))
			return false;

		GridSystem gridSystem = m_caster.GridSystem;
		return gridSystem != null &&
			gridSystem.TryGetGridObject(m_caster.GridPosition, out GridObject cell) &&
			cell.ContainsUnit(m_caster);

	}

}
