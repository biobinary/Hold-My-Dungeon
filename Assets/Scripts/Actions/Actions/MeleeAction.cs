using System.Collections;
using UnityEngine;

public sealed class MeleeAction : IUnitAction {

	private readonly Unit m_actor;
	private readonly int m_apCost;
	private readonly AbilityDefinition m_definition;
	private readonly AbilityTarget m_target;
	private readonly AbilityVFXController m_abilityVFXController;
	private readonly int m_damage;

	public Unit Actor => m_actor;
	public int APCost => m_definition != null ? m_definition.APCost : 0;

	public MeleeAction(
		Unit actor,
		AbilityDefinition definition, 
		AbilityTarget target,
		int damage,
		AbilityVFXController abilityVFXController) {

		m_actor = actor;
		m_definition = definition;
		m_target = target;
		m_damage = damage;
		m_abilityVFXController = abilityVFXController;

	}

	public bool TryPrepare() {

		if (m_definition == null || m_damage <= 0)
			return false;

		if (m_definition.TargetRules?.Selection != AbilityTargetSelection.SingleUnit)
			return false;

		return AbilityTargetValidator.IsSelectionValid(m_definition, m_actor, m_target);

	}

	public IEnumerator Execute() {

		if (!TryPrepare())
			yield break;

		UnitVFXAnchors anchors = m_actor.GetComponent<UnitVFXAnchors>();

		if (m_abilityVFXController != null && anchors != null) {

			m_abilityVFXController.PlayRelease(
				m_definition.VFXProfile,
				anchors.CreateContext()
			);

		}

		Unit target = m_target.TargetUnit;
		target.UnitHealth.TakeDamage(m_damage);

		if (m_abilityVFXController == null || target == null)
			yield break;

		UnitVFXAnchors targetAnchors = target.GetComponent<UnitVFXAnchors>();
		if (targetAnchors == null)
			yield break;

		m_abilityVFXController.PlayImpact(
			m_definition.VFXProfile,
			targetAnchors.CreateContext()
		);

		yield break;

	}

}
