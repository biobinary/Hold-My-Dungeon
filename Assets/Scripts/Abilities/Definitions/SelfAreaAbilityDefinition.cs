using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "SelfAbilityDefinition", menuName = "Abilities/Definition/Self Area")]
public class SelfAreaAbilityDefinition : AbilityDefinition {

	[Header("Self Area Settings")]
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

		IUnitAction selfAreaAction = new SelfAreaAction(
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
			selfAreaAction, 
			AnimationData, 
			abilityVFXController, 
			this,
			abilitySFXController: abilitySFXController
		);
		
	}

	public override bool TryGetEffect(out AbilityEffects abilityEffects) {
		
		abilityEffects = default;
		
		if (!HasValidAreaSettings())
			return false;

		abilityEffects = new AbilityEffects(
			m_baseDamage, 
			m_healAmount, 
			m_damageType, 
			m_statusEffects
		);
		
		return true;

	}

	internal bool HasValidAreaSettings() {
		
		if (TargetRules?.Selection != AbilityTargetSelection.SelfArea)
			return false;

		return ImpactRadius > 0f && !float.IsInfinity(ImpactRadius);

	}

}
