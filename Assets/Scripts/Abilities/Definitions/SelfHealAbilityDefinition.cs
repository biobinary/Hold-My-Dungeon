using UnityEngine;

[CreateAssetMenu(
	fileName = "SelfHealAbilityDefinition",
	menuName = "Abilities/Definition/Self Heal")]
public sealed class SelfHealAbilityDefinition : AbilityDefinition {

	[SerializeField, Min(1)] private int m_healAmount = 15;

	public override IUnitAction CreateAction(
		Unit caster,
		AbilityTarget target,
		CombatManager combatManager,
		AbilityVFXController abilityVFXController = null) {

		if (!TryGetEffect(out AbilityEffects effects))
			return null;

		IUnitAction action = new SelfHealAction(
			caster,
			this,
			target,
			effects.HealAmount,
			abilityVFXController
		);
		
		return new CastAction(
			action, 
			AnimationData, 
			abilityVFXController, 
			this
		);
	
	}

	public override bool TryGetEffect(out AbilityEffects abilityEffects) {

		abilityEffects = default;
		
		if (TargetRules?.Selection != AbilityTargetSelection.Self)
			return false;
		
		if (m_healAmount <= 0)
			return false;

		abilityEffects = new AbilityEffects(
			0, 
			m_healAmount, 
			DamageType.None, 
			null
		);

		return true;

	}

}
