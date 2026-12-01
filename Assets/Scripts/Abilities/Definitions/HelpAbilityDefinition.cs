using UnityEngine;

[CreateAssetMenu(
	fileName = "HelpAbilityDefinition",
	menuName = "Abilities/Definition/Help")]
public sealed class HelpAbilityDefinition : AbilityDefinition {

	[SerializeField, Min(1)] private int m_healAmount = 1;

	public override IUnitAction CreateAction(
		Unit caster,
		AbilityTarget target,
		CombatManager combatManager,
		AbilityVFXController abilityVFXController = null,
		AbilitySFXController abilitySFXController = null) {

		if (!TryGetEffect(out AbilityEffects effects))
			return null;

		IUnitAction action = new HelpAction(
			caster,
			this,
			target,
			effects.HealAmount,
			abilityVFXController,
			abilitySFXController: abilitySFXController
		);

		return new CastAction(
			action,
			AnimationData,
			abilityVFXController,
			this,
			facingTarget: target,
			abilitySFXController: abilitySFXController
		);

	}

	public override bool TryGetEffect(out AbilityEffects abilityEffects) {

		abilityEffects = default;

		AbilityTargetRules rules = TargetRules;
		if (rules == null || rules.Selection != AbilityTargetSelection.SingleUnit)
			return false;

		if (!rules.RequireKnockdown || m_healAmount <= 0)
			return false;

		abilityEffects = new AbilityEffects(0, m_healAmount, DamageType.None, null);
		return true;

	}

}
