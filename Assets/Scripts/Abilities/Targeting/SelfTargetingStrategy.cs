using System;
using System.Collections.Generic;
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
			previewPresenter, 
			abilityDefinition
		);

	}

	private class Session : IAbilityTargetingSession {
		
		public event Action<AbilityTarget> OnComplete;
		public event Action OnCancel;

		private readonly Unit m_caster;
		private readonly TargetingPreviewPresenter m_previewPresenter;
		private readonly AbilityDefinition m_abilityDefinition;

		public Session(
			Unit caster, 
			TargetingPreviewPresenter previewPresenter, 
			AbilityDefinition abilityDefinition) {
			
			m_caster = caster;
			m_previewPresenter = previewPresenter;
			m_abilityDefinition = abilityDefinition;

		}

		public void OnEnter() {  }

		public void Tick(WorldTarget target) {  }

		public void Next(WorldTarget target) {
			
			List<WorldTarget> targets = new List<WorldTarget>();
			targets.Add(target);

			AbilityTarget abilityTarget = new() {
				Caster = m_caster,
				Targets = targets
			};

			OnComplete?.Invoke(abilityTarget);

		}

		public void Back() {
			OnCancel?.Invoke();
		}

		public void OnExit() {  }

	}

}
