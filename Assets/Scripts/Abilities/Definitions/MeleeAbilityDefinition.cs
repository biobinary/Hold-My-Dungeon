using UnityEngine;

[CreateAssetMenu(fileName = "MeleeAbilityDefinition", menuName = "Abilities/Definition/Melee")]
public sealed class MeleeAbilityDefinition : AbilityDefinition {

	[Header("Melee Properties")]
	[SerializeField, Min(1)] private int m_baseDamage = 10;

	public override IUnitAction CreateAction(Unit caster, AbilityTarget target) {
		
		IUnitAction action = new MeleeAction(
			caster, 
			APCost, 
			TargetingStrategy as EnemyMeleeStrategy,
			target,
			m_baseDamage
		);
	
		return new CastAction(action, AnimationData);
	
	}
}
