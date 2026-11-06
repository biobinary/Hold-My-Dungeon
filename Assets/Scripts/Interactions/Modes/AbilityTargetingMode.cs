using UnityEngine;

public class AbilityTargetingMode : IInteractionMode {

	private readonly Unit m_caster;
	private readonly PlayerInteractionController m_controller;
	private readonly ActionExecutor m_actionExecutor;
	private readonly CombatManager m_combatManager;
	private readonly TargetingPreviewPresenter m_previewPresenter;
	private readonly AbilityInstance m_abilityInstance;

	private IAbilityTargetingSession m_targetingSession;

	public AbilityTargetingMode(
		Unit caster, 
		PlayerInteractionController controller,
		ActionExecutor actionExecutor,
		CombatManager combatManager,
		TargetingPreviewPresenter previewPresenter, 
		AbilityInstance abilityDefinition) {
		
		m_caster = caster;
		m_controller = controller;
		m_actionExecutor = actionExecutor;
		m_combatManager = combatManager;
		m_previewPresenter = previewPresenter;
		m_abilityInstance = abilityDefinition;

	}

	public void OnEnter() {

		AbilityDefinition definition = m_abilityInstance.Definition;
		if (definition == null)
			return;

		UnitAbilityAnimator abilityAnimator = m_caster.UnitAbilityAnimator;
		if(abilityAnimator != null)
			abilityAnimator.PlayPrepare(definition.AnimationData);

		AbilityTargetingStrategy targetingStrategy = definition.TargetingStrategy;
		
		if (targetingStrategy != null) {
			
			m_targetingSession = targetingStrategy.CreateSession(
				m_caster,
				m_actionExecutor,
				m_combatManager,
				m_previewPresenter,
				definition
			);

			m_targetingSession.OnComplete += OnTargetingSessionCompleted;
			m_targetingSession.OnCancel += OnTargetingSessionCanceled;

			m_targetingSession.OnEnter();

		}

	}

	public void OnLeftClicked(WorldTarget target) {
		m_targetingSession?.Next(target);
	}

	public void Tick(WorldTarget target) {
		m_targetingSession?.Tick(target);
	}

	public void OnRightClicked() {
		m_targetingSession?.Back();
	}

	public void OnExit() {

		if (m_targetingSession != null) {
		
			m_targetingSession.OnComplete -= OnTargetingSessionCompleted;
			m_targetingSession.OnCancel -= OnTargetingSessionCanceled;

			m_targetingSession.OnExit();
		
		}

		AbilityDefinition definition = m_abilityInstance.Definition;

		if (definition == null)
			return;

		UnitAbilityAnimator abilityAnimator = m_caster.UnitAbilityAnimator;
		if (abilityAnimator != null)
			abilityAnimator.CancelPrepare();

	}

	public void OnTargetingSessionCompleted(AbilityTarget abilityTarget) {

		AbilityDefinition definition = m_abilityInstance.Definition;
		IUnitAction action = definition.CreateAction(
			m_caster, 
			abilityTarget
		);

		bool accepted = m_actionExecutor.TryExecute(action);
		if (!accepted)
			Debug.Log("Cannot execute action.");

		m_controller.ReturnToDefault();

	}

	public void OnTargetingSessionCanceled() {
		m_controller.ReturnToDefault();
	}

}
