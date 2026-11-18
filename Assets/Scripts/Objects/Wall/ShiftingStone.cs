using System.Collections;
using UnityEngine;

public class ShiftingStone : MonoBehaviour {

	[Header("References")]
	[SerializeField] private Animator m_animator;

	private const string BuryStateName = "Bury";
	private const string RiseStateName = "Rise";
	private const float AnimationTimeout = 5f;

	private static readonly int BuryTrigger =
		Animator.StringToHash("Bury");

	private static readonly int RiseTrigger =
		Animator.StringToHash("Rise");

	public bool HasCompletedBury {
		get {
			if (m_animator == null || !m_animator.isActiveAndEnabled)
				return false;

			if (m_animator.runtimeAnimatorController == null || m_animator.layerCount == 0)
				return false;

			AnimatorStateInfo state = m_animator.GetCurrentAnimatorStateInfo(0);
			if (!state.IsName(BuryStateName))
				return false;

			return state.normalizedTime >= 1f;
		}
	}

	public IEnumerator PlayRise() {
		yield return PlayAndWait(
			RiseTrigger,
			RiseStateName
		);
	}

	public IEnumerator PlayBury() {
		yield return PlayAndWait(
			BuryTrigger,
			BuryStateName
		);
	}

	private IEnumerator PlayAndWait(
		int triggerHash,
		string stateName
	) {

		if (m_animator == null || !m_animator.isActiveAndEnabled ||
			m_animator.runtimeAnimatorController == null || m_animator.layerCount == 0)
			yield break;

		m_animator.ResetTrigger(BuryTrigger);
		m_animator.ResetTrigger(RiseTrigger);

		AnimatorStateInfo currentState = m_animator.GetCurrentAnimatorStateInfo(0);
		if (!currentState.IsName(stateName))
			m_animator.SetTrigger(triggerHash);

		bool enteredState = false;
		float previousTime = 0f;
		float elapsedWithoutProgress = 0f;

		while (true) {
			
			if (m_animator == null || !m_animator.isActiveAndEnabled ||
				m_animator.runtimeAnimatorController == null || m_animator.layerCount == 0)
				yield break;

			AnimatorStateInfo state = m_animator.GetCurrentAnimatorStateInfo(0);
			
			if (state.IsName(stateName)) {
			
				if (state.normalizedTime >= 1f)
					yield break;

				if (!enteredState || !Mathf.Approximately(state.normalizedTime, previousTime)) {
					enteredState = true;
					previousTime = state.normalizedTime;
					elapsedWithoutProgress = 0f;
				
				} else {
					elapsedWithoutProgress += Time.deltaTime;
				
				}

			} else {
				
				if (enteredState)
					yield break;

				elapsedWithoutProgress += Time.deltaTime;

			}

			if (elapsedWithoutProgress >= AnimationTimeout)
				yield break;

			yield return null;

		}

	}

}
