using UnityEngine;
using Sisus.Init;
using System.Collections;

[Service(LoadScene = "PreloadScene")]
public class ActionExecutor : MonoBehaviour {

	public System.Action<bool> OnBusyChanged;

	private CombatManager m_turns;

	private bool m_isExecuting;

	public bool IsExecuting => m_isExecuting;

	public bool TryExecute(IUnitAction action) {

		if (!isActiveAndEnabled || m_isExecuting ||
			action == null || m_turns == null)
			return false;

		bool started = false;
		m_isExecuting = true;

		try {

			if (!action.TryPrepare())
				return false;

			if (!action.Actor.ActionPoints.TrySpend(action.APCost))
				return false;

			StartCoroutine(ExecuteRoutine(action));
			started = true;
			return true;

		} finally {

			if (!started)
				m_isExecuting = false;

		}

	}

	private IEnumerator ExecuteRoutine(IUnitAction action) {

		try {
			OnBusyChanged?.Invoke(true);
			yield return action.Execute();
		
		} finally {
			m_isExecuting = false;
			OnBusyChanged?.Invoke(false);
		
		}

	}

}
