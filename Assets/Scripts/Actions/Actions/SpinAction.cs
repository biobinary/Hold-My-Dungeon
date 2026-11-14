using System.Collections;
using UnityEngine;

public class SpinAction : IUnitAction {

	private readonly Unit m_actor;
	private readonly int m_APCost;
	private readonly float m_spinDurations;
	private readonly AbilityDefinition m_definition;
	private readonly AbilityTarget m_target;

	public Unit Actor => m_actor;
	public int APCost => m_APCost;

	public SpinAction(
		Unit actor, 
		int APCost,
		float spinDuration,
		AbilityDefinition definition,
		AbilityTarget target) {
		
		m_actor = actor;
		m_APCost = APCost;
		m_spinDurations = spinDuration;
		m_definition = definition;
		m_target = target;

	}

	public bool TryPrepare() {
		
		return AbilityTargetValidator.IsSelectionValid(m_definition, m_actor, m_target);

	}

	public IEnumerator Execute() {
	
		if (!TryPrepare())
			yield break;

		float elapsedTime = 0.0f;
		Transform unitTransform = m_actor.transform;
		Quaternion startRotation = unitTransform.rotation;

		while (elapsedTime < m_spinDurations) {

			if (m_actor == null || !m_actor.isActiveAndEnabled)
				yield break;

			if(!m_actor.IsAlive || m_actor.IsKnockdown)
				yield break;

			float t = Mathf.Clamp01(elapsedTime / m_spinDurations);
			float angle = Mathf.Lerp(0.0f, 360.0f, t);

			unitTransform.rotation = startRotation * Quaternion.Euler(0.0f, angle, 0.0f);
			elapsedTime += Time.deltaTime;

			yield return null;
	
		}

		if (m_actor != null && 
			m_actor.isActiveAndEnabled &&
			m_actor.IsAlive && 
			!m_actor.IsKnockdown)
			unitTransform.rotation = startRotation;
	
	}

}
