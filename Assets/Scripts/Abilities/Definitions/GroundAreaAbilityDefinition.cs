using UnityEngine;

[CreateAssetMenu(fileName = "AreaAbilityDefinition", menuName = "Abilities/Definition/Ground Area")]
public sealed class GroundAreaAbilityDefinition : AbilityDefinition {

	public override IUnitAction CreateAction(
		Unit caster, 
		AbilityTarget target, 
		AbilityVFXController abilityVFXController = null) {
		
		IUnitAction groundAreaAction = new GroundAreaAction(
			caster, 
			this, 
			target,
			abilityVFXController
		);

		return new CastAction(
			groundAreaAction,
			AnimationData,
			abilityVFXController,
			this
		);

	}

}
