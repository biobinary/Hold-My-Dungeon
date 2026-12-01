using System.Collections.Generic;
using System.Diagnostics.Metrics;
using UnityEngine;

[CreateAssetMenu(fileName = "MeleeAbilityDefinition", menuName = "Abilities/Definition/Melee")]
public sealed class MeleeAbilityDefinition : AbilityDefinition {

	[Header("Melee Properties")]
	[SerializeField, Min(1)] private int m_baseDamage = 10;
	[SerializeField] private DamageType m_damageType = DamageType.None;

	[Header("Status Effects")]
	[SerializeField] private List<StatusEffectDefinition> m_statusEffects = new();

	public override IUnitAction CreateAction(
		Unit caster, 
		AbilityTarget target, 
		CombatManager combatManager,
		AbilityVFXController abilityVFXController = null,
		AbilitySFXController abilitySFXController = null) {
		
		IUnitAction action = new MeleeAction(
			caster,
			this,
			target,
			m_baseDamage,
			m_damageType,
			m_statusEffects,
			abilityVFXController,
			abilitySFXController: abilitySFXController
		);
	
		return new CastAction(
			action, 
			AnimationData,
			abilityVFXController,
			this,
			facingTarget: target,
			abilitySFXController: abilitySFXController
		);
	
	}

	public override bool TryGetEffect(out AbilityEffects abilityEffects) {
		
		abilityEffects = default;

		if (TargetRules.Selection != AbilityTargetSelection.SingleUnit)
			return false;

		if (m_baseDamage <= 0 || m_statusEffects == null)
			return false;

		abilityEffects = new AbilityEffects(
			m_baseDamage, 
			0, 
			m_damageType,
			m_statusEffects
		);
		
		return true;

	}
}
