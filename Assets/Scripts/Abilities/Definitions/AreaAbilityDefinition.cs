using UnityEngine;

[CreateAssetMenu(fileName = "AreaAbilityDefinition", menuName = "Abilities/Definition/Ground Area")]
public sealed class AreaAbilityDefinition : AbilityDefinition {

	public override IUnitAction CreateAction(
		Unit caster, 
		AbilityTarget target, 
		AbilityVFXController abilityVFXController = null) {
		
		return new GroundAreaAction(
			caster, 
			this, 
			target
		);

	}

}
