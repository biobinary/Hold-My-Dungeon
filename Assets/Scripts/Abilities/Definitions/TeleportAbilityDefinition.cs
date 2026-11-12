using UnityEngine;

[CreateAssetMenu(fileName = "TeleportAbilityDefinition", menuName = "Abilities/Definition/Teleportation")]
public class TeleportAbilityDefinition : AbilityDefinition {
	
	public override IUnitAction CreateAction(
		Unit caster, 
		AbilityTarget target) {

		IUnitAction projectileAction = new TeleportationAction(
			caster, this, target
		);

		return new CastAction(projectileAction, AnimationData);

	}

}
