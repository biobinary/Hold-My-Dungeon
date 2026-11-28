using UnityEngine;

public class UnitLifeStateAnimator : MonoBehaviour {

	[SerializeField] private Animator m_animator;

	private readonly int m_deathParam =
		Animator.StringToHash("Death");

	private readonly int m_knockdownParam =
		Animator.StringToHash("Knockdown");

	private readonly int m_recoverParam =
		Animator.StringToHash("Recovery");

	public void Play(bool isKnockdown) {

		if (m_animator == null || 
			!m_animator.isActiveAndEnabled ||
			m_animator.runtimeAnimatorController == null)
			return;

		int triggerHash = isKnockdown ? m_knockdownParam : m_deathParam;
		int previousTriggerHash = isKnockdown ? m_deathParam : m_knockdownParam;
		
		m_animator.ResetTrigger(previousTriggerHash);
		m_animator.SetTrigger(triggerHash);

	}

	public void Recover() {
	
		if (m_animator == null || 
			!m_animator.isActiveAndEnabled ||
			m_animator.runtimeAnimatorController == null)
			return;

		m_animator.ResetTrigger(m_knockdownParam);
		m_animator.SetTrigger(m_recoverParam);
	
	}

}
