using System.Collections;
using System.Collections.Generic;

public sealed class MeleeAction : IUnitAction {

	private readonly Unit m_actor;
	private readonly AbilityDefinition m_definition;
	private readonly AbilityTarget m_target;
	private readonly AbilityVFXController m_abilityVFXController;
	private readonly AbilitySFXController m_abilitySFXController;
	private readonly int m_damage;
	private readonly DamageType m_damageType;
	private readonly List<StatusEffectDefinition> m_statusEffects;

	public Unit Actor => m_actor;
	public int APCost => m_definition != null ? m_definition.APCost : 0;

	public MeleeAction(
		Unit actor,
		AbilityDefinition definition, 
		AbilityTarget target,
		int damage,
		DamageType damageType,
		List<StatusEffectDefinition> statusEffects,
		AbilityVFXController abilityVFXController,
		AbilitySFXController abilitySFXController = null) {

		m_actor = actor;
		m_definition = definition;
		m_target = target;
		m_damage = damage;
		m_damageType = damageType;
		m_abilityVFXController = abilityVFXController;
		m_abilitySFXController = abilitySFXController;

		m_statusEffects = new();
		m_statusEffects.AddRange(statusEffects);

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

		DamageContext damageContext = new(
			m_actor,
			target,
			m_damageType,
			m_damage,
			isProjectile: false
		);

		if (target != null)
			m_abilitySFXController?.PlayImpact(m_definition.SFXProfile, target.transform);

		DamageResolver.Resolve(damageContext);

		bool isTargetValid = (
			target.isActiveAndEnabled &
			target.IsAlive &&
			!target.IsKnockdown
		);

		if (isTargetValid) {

			if (m_statusEffects != null) {

				foreach (StatusEffectDefinition effect in m_statusEffects) {

					if (effect == null)
						continue;

					target.UnitStatusEffects.TryApply(effect);

				}

			}

		}

		UnitVFXAnchors targetAnchors = target.GetComponent<UnitVFXAnchors>();
		
		if (target != null && targetAnchors != null && m_abilityVFXController != null) {

			m_abilityVFXController.PlayImpact(
				m_definition.VFXProfile,
				targetAnchors.CreateContext()
			);

		}

	}

}
