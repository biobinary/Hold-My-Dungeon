using System;
using UnityEngine;

[CreateAssetMenu(fileName = "SingleMeleeStrategy", menuName = "Abilities/Targeting/Single Melee")]
public sealed class EnemyMeleeStrategy : AbilityTargetingStrategy {

	public override IAbilityTargetingSession CreateSession(
		Unit caster, 
		ActionExecutor actionExecutor, 
		CombatManager combatManager,
		TargetingPreviewPresenter previewPresenter, 
		AbilityDefinition abilityDefinition) {
		
		return new Session(
			abilityDefinition,
			caster, 
			actionExecutor, 
			combatManager
		);
	
	}

	private sealed class Session : IAbilityTargetingSession {
		
		public event Action<AbilityTarget> OnComplete;
		public event Action OnCancel;

		private readonly Unit m_caster;
		private readonly ActionExecutor m_executor;
		private readonly CombatManager m_combatManager;
		private readonly AbilityDefinition m_abilityDefinition;
		
		private bool m_finished;

		public Session(
			AbilityDefinition abilityDefinition,
			Unit caster,
			ActionExecutor executor, 
			CombatManager combatManager) {
			
			m_abilityDefinition = abilityDefinition;
			m_caster = caster;
			m_executor = executor;
			m_combatManager = combatManager;

		}

		public void OnEnter() {
			
			if (!IsCasterValid())
				Back();

		}

		public void Tick(WorldTarget target) {
			
			if (!m_finished && !IsCasterValid())
				Back();

			if(m_caster.UnitMotor != null)
				m_caster.UnitMotor?.FaceTowards(target.Position);

		}

		public void Next(WorldTarget target) {
			
			if (m_finished)
				return;
			
			if (!IsCasterValid()) {
				Back();
				return;
			}

			if (!AbilityTargetValidator.IsCandidateValid(m_abilityDefinition, m_caster, target))
				return;

			m_finished = true;
			
			OnComplete?.Invoke(
				new AbilityTarget { 
					Caster = m_caster, 
					Targets = new[] { target } 
				}
			);
		
		}

		public void Back() {
			
			if (m_finished)
				return;
			
			m_finished = true;
			OnCancel?.Invoke();

		}

		public void OnExit() {
			m_finished = true;
		}

		private bool IsCasterValid() {

			if(m_caster == null)
				return false;

			if(!m_caster.isActiveAndEnabled || !m_caster.IsAlive || m_caster.IsKnockdown)
				return false;

			if (!m_caster.IsOnGrid)
				return false;
			
			if (m_executor == null || !m_executor.isActiveAndEnabled)
				return false;
			
			if (m_executor.IsExecuting || m_combatManager == null)
				return false;
			
			return m_combatManager.CanAct(m_caster);

		}

	}

}
