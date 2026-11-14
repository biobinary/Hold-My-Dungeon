using System.Collections;
using UnityEngine;

public sealed class MeleeAction : IUnitAction {

	private readonly Unit m_actor;
	private readonly int m_apCost;
	private readonly AbilityDefinition m_definition;
	private readonly AbilityTarget m_target;
	private readonly int m_damage;

	public Unit Actor => m_actor;
	public int APCost => m_definition != null ? m_definition.APCost : 0;

	public MeleeAction(
		Unit actor,
		AbilityDefinition definition, 
		AbilityTarget target, 
		int damage) {
		
		m_actor = actor;
		m_definition = definition;
		m_target = target;
		m_damage = damage;

	}

	public bool TryPrepare() {

		if (m_definition == null || m_damage <= 0)
			return false;

		return AbilityTargetValidator.IsSelectionValid(m_definition, m_actor, m_target);

	}

	public IEnumerator Execute() {

		if(TryPrepare()) {
			Unit target = m_target.Targets[0].Collider.GetComponentInParent<Unit>();
			target.UnitHealth.TakeDamage(m_damage);
		}

		yield break;

	}

}
