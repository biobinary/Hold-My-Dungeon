using System.Collections;
using UnityEngine;

public sealed class MeleeAction : IUnitAction {

	private readonly Unit m_actor;
	private readonly int m_apCost;
	private readonly EnemyMeleeStrategy m_strategy;
	private readonly AbilityTarget m_target;
	private readonly int m_damage;

	public Unit Actor => m_actor;
	public int APCost => m_apCost;

	public MeleeAction(
		Unit actor, int apCost, 
		EnemyMeleeStrategy enemyMeleeStrategy, 
		AbilityTarget target, 
		int damage) {
		
		m_actor = actor;
		m_apCost = apCost;
		m_strategy = enemyMeleeStrategy;
		m_target = target;
		m_damage = damage;

	}

	public bool TryPrepare() {

		if (m_strategy == null || m_damage <= 0 || m_target.Caster != m_actor)
			return false;
		
		if (m_target.Targets == null || m_target.Targets.Count != 1)
			return false;
		
		return m_strategy.IsValidTarget(m_actor, m_target.Targets[0]);

	}

	public IEnumerator Execute() {

		if(TryPrepare()) {
			Unit target = m_target.Targets[0].Collider.GetComponentInParent<Unit>();
			target.UnitHealth.TakeDamage(m_damage);
		}

		yield break;

	}

}
