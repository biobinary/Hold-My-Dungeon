using Sisus.Init;
using System.Collections;
using UnityEngine;

[Service(LoadScene = "PreloadScene")]
public class ActionExecutor : MonoBehaviour<
	CombatManager, AbilityVFXController> {

	public System.Action OnBusyChanged;

	private CombatManager m_combatManager;
	private AbilityVFXController m_abilityVFXController;
	private Coroutine m_executionCoroutine;
	private Unit m_actor;

	private long m_actionTicket;
	private bool m_isExecuting;
	private bool m_isChangingState;

	public bool IsExecuting => m_isExecuting;

	protected override void Init(
		CombatManager combatManager, 
		AbilityVFXController abilityVFXController) {
		
		m_combatManager = combatManager;
		m_abilityVFXController = abilityVFXController;

	}

	public bool TryExecute(IUnitAction action) {
		return TryExecute(action, null);
	}

	public bool TryExecuteAbility(
		Unit caster, 
		AbilityInstance ability, 
		AbilityTarget target) {

		if (caster == null || caster.UnitAbilitySet == null)
			return false;

		if (!caster.UnitAbilitySet.Contains(ability) || !ability.IsReady || ability.Definition == null)
			return false;

		if (target.Caster != caster)
			return false;

		AbilityTargetRules rules = ability.Definition.TargetRules;
		if (rules != null && rules.IsConfigured &&
			!AbilityTargetValidator.IsSelectionValid(ability.Definition, caster, target))
			return false;

		IUnitAction action = ability.Definition.CreateAction(
			caster, 
			target,
			m_combatManager,
			m_abilityVFXController
		);
		
		if (action == null || action.Actor != caster)
			return false;

		return TryExecute(action, ability);

	}

	private bool TryExecute(IUnitAction action, AbilityInstance ability) {
		
		if(!isActiveAndEnabled || m_combatManager == null) 
			return false;

		if (m_isExecuting || m_isChangingState || action == null)
			return false;
		
		Unit actor = action.Actor;

		if(actor == null || !actor.isActiveAndEnabled) 
			return false;

		if (!actor.IsAlive || actor.IsKnockdown)
			return false;

		if (!m_combatManager.TryReserveAction(actor, out m_actionTicket, out bool usesAP))
			return false;

		m_actor = actor;
		m_isExecuting = true;
		m_isChangingState = true;
		
		bool started = false;
		bool cooldownStarted = false;
		
		try {
		
			OnBusyChanged?.Invoke();

			if (ability != null && (!actor.UnitAbilitySet.Contains(ability) || !ability.IsReady))
				return false;
			
			if (!action.TryPrepare())
				return false;

			if (usesAP && (actor.ActionPoints == null || !actor.ActionPoints.TrySpend(action.APCost)))
				return false;

			if (usesAP && ability != null && ability.Definition.Cooldown > 0) {
				cooldownStarted = true;
				ability.StartCooldown(ability.Definition.Cooldown);
			}

			Coroutine coroutine = StartCoroutine(ExecuteRoutine(action, m_actionTicket));
			if (m_isExecuting)
				m_executionCoroutine = coroutine;
			
			if (!isActiveAndEnabled) {
			
				if (coroutine != null)
					StopCoroutine(coroutine);
				
				return false;
			
			}

			started = true;
			return true;
		
		} finally {
			
			try {
				
				if (!started) {
				
					if (cooldownStarted)
						ability.ResetCooldown();
				
					CompleteExecution(m_actionTicket);
				
				}
			
			} finally {
				m_isChangingState = false;
			
			}

		}
	}

	private IEnumerator ExecuteRoutine(IUnitAction action, long actionTicket) {
		
		try {
			yield return action.Execute();
		
		} finally {
			CompleteExecution(actionTicket);
		
		}

	}

	private void OnDisable() {
		
		if (m_isChangingState)
			return;

		try {
			if (m_executionCoroutine != null)
				StopCoroutine(m_executionCoroutine);
		
		} finally {
			CompleteExecution(m_actionTicket);
		
		}
	
	}

	private void CompleteExecution(long actionTicket) {
		
		if (!m_isExecuting || ReferenceEquals(m_actor, null))
			return;

		bool wasChangingState = m_isChangingState;
		m_isChangingState = true;
		
		Unit actor = m_actor;
		m_actor = null;
		m_executionCoroutine = null;
		
		try {
			
			m_combatManager.ReleaseAction(actionTicket);

			bool stillInCombatAndValid = (
				actor != null &&
				m_combatManager.IsInCombat &&
				m_combatManager.CanAct(actor)
			);

			bool hasDrainedAP = (
				actor != null && 
				actor.ActionPoints != null && 
				actor.ActionPoints.Current <= 0
			);

			if (stillInCombatAndValid && hasDrainedAP)
				m_combatManager.EndTurnUnit(actor);
		
		} finally {
		
			m_isExecuting = false;
			
			try {
				OnBusyChanged?.Invoke();
			
			} finally {
				m_isChangingState = wasChangingState;
			
			}

		}

	}

}
