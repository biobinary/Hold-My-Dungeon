using UnityEngine;

public class UnitDeathAnimator : MonoBehaviour {

	[SerializeField] private Animator m_animator;

	private readonly int m_deathParam =
		Animator.StringToHash("Death");

	private readonly int m_knockdownParam =
		Animator.StringToHash("Knockdown");

	public void Play(bool isKnockdown) {
		int triggerHash = isKnockdown ? m_knockdownParam : m_deathParam;
		m_animator.SetTrigger(triggerHash);
	}

}
