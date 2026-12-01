using UnityEngine;

[CreateAssetMenu(fileName = "TeleportAbilityDefinition", menuName = "Abilities/Definition/Teleportation")]
public class TeleportAbilityDefinition : AbilityDefinition {
	
	public override IUnitAction CreateAction(
		Unit caster, 
		AbilityTarget target,
		CombatManager combatManager,
		AbilityVFXController abilityVFXController = null,
		AbilitySFXController abilitySFXController = null) {

		IUnitAction projectileAction = new TeleportationAction(
			caster, 
			this, 
			target, 
			abilityVFXController,
			abilitySFXController: abilitySFXController
		);

		return new CastAction(
			projectileAction, 
			AnimationData,
			abilityVFXController,
			this,
			abilitySFXController: abilitySFXController
		);

	}

	public override bool TryGetEffect(out AbilityEffects abilityEffects) {

		abilityEffects = default;

		if (TargetRules.Selection != AbilityTargetSelection.SingleGridCell)
			return false;

		abilityEffects = new AbilityEffects(
			0,
			0,
			DamageType.None,
			null,
			movesCaster: true
		);

		return true;

	}
}
