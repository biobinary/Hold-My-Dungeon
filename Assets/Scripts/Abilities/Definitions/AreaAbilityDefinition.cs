using UnityEngine;

[CreateAssetMenu(fileName = "AreaAbilityDefinition", menuName = "Abilities/Definition/Ground Area")]
public sealed class AreaAbilityDefinition : AbilityDefinition {

	public override IUnitAction CreateAction(Unit caster, AbilityTarget target) {
		return new GroundAreaAction(
			caster, 
			this, 
			target
		);
	}

}
