using System;
using UnityEngine;

// TODO:
// Set Visual Preview
[CreateAssetMenu(fileName = "SelfTargetingStrategy", menuName = "Abilities/Targeting/Self")]
public class SelfTargetingStrategy : AbilityTargetingStrategy {

	public override IAbilityTargetingSession CreateSession(
		Unit caster,
		ActionExecutor actionExecutor,
		CombatManager combatManager,
		TargetingPreviewPresenter previewPresenter, 
		AbilityDefinition abilityDefinition) {

		return new Session(
			caster,
			actionExecutor,
			combatManager,
			previewPresenter, 
			abilityDefinition
		);

	}

	private class Session : IAbilityTargetingSession {
		
		public event Action<AbilityTarget> OnComplete;
		public event Action OnCancel;

		private readonly Unit m_caster;
		private readonly ActionExecutor m_actionExecutor;
		private readonly CombatManager m_combatManager;
		private readonly TargetingPreviewPresenter m_previewPresenter;
		private readonly AbilityDefinition m_abilityDefinition;
		private bool m_isFinished;

		public Session(
			Unit caster, 
			ActionExecutor actionExecutor,
			CombatManager combatManager,
			TargetingPreviewPresenter previewPresenter, 
			AbilityDefinition abilityDefinition) {
			
			m_caster = caster;
			m_actionExecutor = actionExecutor;
			m_combatManager = combatManager;
			m_previewPresenter = previewPresenter;
			m_abilityDefinition = abilityDefinition;

		}

		public void OnEnter() {
			if (!IsCasterValid())
				Back();
		}

		public void Tick(WorldTarget target) {
			if (!m_isFinished && !IsCasterValid())
				Back();
		}

		public void Next(WorldTarget target) {
			
			if (m_isFinished)
				return;

			if (!IsCasterValid()) {
				Back();
				return;
			}

			AbilityTarget abilityTarget = new() {
				Caster = m_caster,
				Targets = Array.Empty<WorldTarget>()
			};

			m_isFinished = true;
			OnComplete?.Invoke(abilityTarget);

		}

		public void Back() {

			if (m_isFinished)
				return;

			m_isFinished = true;
			OnCancel?.Invoke();
		
		}

		public void OnExit() {
			m_isFinished = true;
		}

		private bool IsCasterValid() {
			
			AbilityTarget selfTarget = new() {
				Caster = m_caster,
				Targets = Array.Empty<WorldTarget>()
			};

			if (!AbilityTargetValidator.IsSelectionValid(m_abilityDefinition, m_caster, selfTarget))
				return false;

			if (m_actionExecutor == null || !m_actionExecutor.isActiveAndEnabled)
				return false;

			if (m_actionExecutor.IsExecuting)
				return false;

			if (m_combatManager == null)
				return false;

			return m_combatManager.CanAct(m_caster);
		
		}

	}

}
