using System.Collections.Generic;
using Unity.ProjectAuditor.Editor;
using UnityEngine;

[CreateAssetMenu(fileName = "AreaAbilityDefinition", menuName = "Abilities/Definition/Ground Area")]
public sealed class GroundAreaAbilityDefinition : AbilityDefinition {

	[Header("Ground Area Settings")]
	[SerializeField, Min(0.0f)] private float m_impactDelay = 1.0f;
	[SerializeField] private PersistentArea m_persistentAreaPrefab;

	[Header("Damage")]
	[SerializeField, Min(0)] private int m_baseDamage = 15;
	[SerializeField] private DamageType m_damageType = DamageType.None;

	[Header("Heal")]
	[SerializeField, Min(0)] private int m_healAmount = 0;

	[Header("Status Effects")]
	[SerializeField] private List<StatusEffectDefinition> m_statusEffects = new();

	public override IUnitAction CreateAction(
		Unit caster, 
		AbilityTarget target, 
		CombatManager combatManager,
		AbilityVFXController abilityVFXController = null,
		AbilitySFXController abilitySFXController = null) {
		
		IUnitAction groundAreaAction = new GroundAreaAction(
			caster, 
			this, 
			target,
			m_impactDelay,
			m_baseDamage,
			m_damageType,
			m_healAmount,
			m_statusEffects,
			abilityVFXController,
			m_persistentAreaPrefab,
			abilitySFXController: abilitySFXController
		);

		return new CastAction(
			groundAreaAction,
			AnimationData,
			abilityVFXController,
			this,
			facingTarget: target,
			abilitySFXController: abilitySFXController
		);

	}

	public override bool TryGetEffect(out AbilityEffects abilityEffects) {
		
		abilityEffects = default;

		if (!AbilityTargetValidator.TryGetGroundAreaTargetCount(this, out _))
			return false;

		abilityEffects = new AbilityEffects(
			m_baseDamage,
			m_healAmount,
			m_damageType,
			m_statusEffects
		);

		return true;

	}

}
