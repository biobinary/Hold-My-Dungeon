using UnityEngine;

[CreateAssetMenu(fileName = "MeleeAbilityDefinition", menuName = "Abilities/Definition/Melee")]
public sealed class MeleeAbilityDefinition : AbilityDefinition {

	[Header("Melee Properties")]
	[SerializeField, Min(1)] private int m_baseDamage = 10;

	public override IUnitAction CreateAction(
		Unit caster, 
		AbilityTarget target, 
		AbilityVFXController abilityVFXController = null) {
		
		IUnitAction action = new MeleeAction(
			caster,
			this,
			target,
			m_baseDamage,
			abilityVFXController
		);
	
		return new CastAction(
			action, 
			AnimationData,
			abilityVFXController,
			this
		);
	
	}
}
