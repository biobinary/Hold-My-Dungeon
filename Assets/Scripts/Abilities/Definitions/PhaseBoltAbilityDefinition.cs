using UnityEngine;

[CreateAssetMenu(
	fileName = "PhaseBoltAbilityDefinition", 
	menuName = "Abilities/Definition/Phase Bolt")]
public sealed class PhaseBoltAbilityDefinition : ProjectileAbilityDefinition {

	public override IUnitAction CreateAction(
		Unit caster,
		AbilityTarget target,
		CombatManager combatManager,
		AbilityVFXController abilityVFXController = null) {

		if (!HasValidTargetingConfiguration() || !HasValidProjectileConfiguration)
			return null;

		PhaseBoltAction action = new(
			caster,
			this,
			target,
			ProjectilePrefab,
			FlightConfiguration,
			abilityVFXController
		);

		return new CastAction(
			action, 
			AnimationData, 
			abilityVFXController, 
			this,
			facingTarget: target
		);

	}

	public override bool TryGetEffect(out AbilityEffects abilityEffects) {

		abilityEffects = default;
		return HasValidTargetingConfiguration() && base.TryGetEffect(out abilityEffects);

	}

	private bool HasValidTargetingConfiguration() {

		AbilityTargetRules rules = TargetRules;
		if (TargetingStrategy is not ProjectileStrategy || rules == null)
			return false;

		if (rules.Selection != AbilityTargetSelection.SingleWorldTarget || rules.TargetCount != 1)
			return false;

		return rules.Relation == AbilityTargetRelation.Any;

	}

}
