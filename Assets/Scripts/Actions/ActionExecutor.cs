using Sisus.Init;
using System;
using System.Collections;
using UnityEngine;

[Service(LoadScene = "PreloadScene")]
public class ActionExecutor : MonoBehaviour<CombatManager> {

	public System.Action OnBusyChanged;

	private CombatManager m_combatManager;
	private Coroutine m_executionCoroutine;
	private Unit m_actor;

	private long m_actionTicket;
	private bool m_isExecuting;
	private bool m_isChangingState;

	public bool IsExecuting => m_isExecuting;

	protected override void Init(CombatManager combatManager) {
		m_combatManager = combatManager;
	}

	public bool TryExecute(IUnitAction action) {
		
		if(!isActiveAndEnabled || m_combatManager == null) 
			return false;

		if (m_isExecuting || m_isChangingState || action == null)
			return false;
		
		Unit actor = action.Actor;
		if (!m_combatManager.TryReserveAction(actor, out m_actionTicket, out bool usesAP))
			return false;

		m_actor = actor;
		m_isExecuting = true;
		m_isChangingState = true;
		bool started = false;
		
		try {
		
			OnBusyChanged?.Invoke();
			if (!action.TryPrepare())
				return false;

			if (usesAP && !actor.ActionPoints.TrySpend(action.APCost))
				return false;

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
				if (!started)
					CompleteExecution(m_actionTicket);
			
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
				m_combatManager.IsInCombat &&
				actor != null &&
				actor.UnitFaction == UnitFaction.Player
			);

			bool hasDrainedAP = (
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
