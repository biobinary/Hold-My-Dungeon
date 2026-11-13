using UnityEngine;

[CreateAssetMenu(fileName = "TeleportAbilityDefinition", menuName = "Abilities/Definition/Teleportation")]
public class TeleportAbilityDefinition : AbilityDefinition {
	
	public override IUnitAction CreateAction(
		Unit caster, 
		AbilityTarget target,
		AbilityVFXController abilityVFXController = null) {

		IUnitAction projectileAction = new TeleportationAction(
			caster, 
			this, 
			target, 
			abilityVFXController
		);

		return new CastAction(
			projectileAction, 
			AnimationData,
			abilityVFXController,
			this
		);

	}

}
