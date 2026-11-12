using UnityEngine;

[CreateAssetMenu(fileName = "GroundAreaAbilityDefinition", menuName = "Abilities/Definition/Ground Area")]
public sealed class GroundAreaAbilityDefinition : AbilityDefinition {

	public override IUnitAction CreateAction(Unit caster, AbilityTarget target) {
		return new GroundAreaAction(
			caster, 
			this, 
			target
		);
	}

}
