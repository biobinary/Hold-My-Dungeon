using UnityEngine;

[CreateAssetMenu(
	fileName = "ApplyStatusToUnitAbilityDefinition",
	menuName = "Abilities/Definition/Apply Status to Unit")]
public sealed class ApplyStatusToUnitAbilityDefinition : AbilityDefinition {

	[Header("Status Effect")]
	[SerializeField] private StatusEffectDefinition m_statusEffect;

	public override IUnitAction CreateAction(
		Unit caster,
		AbilityTarget target,
		CombatManager combatManager,
		AbilityVFXController abilityVFXController = null,
		AbilitySFXController abilitySFXController = null) {

		IUnitAction action = new ApplyStatusToUnitAction(
			caster,
			this,
			target,
			m_statusEffect,
			combatManager,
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
		if (TargetRules?.Selection != AbilityTargetSelection.SingleUnit)
			return false;
		if (m_statusEffect == null || m_statusEffect.DurationTurns <= 0)
			return false;

		abilityEffects = new AbilityEffects(
			0,
			0,
			DamageType.None,
			new[] { m_statusEffect }
		);

		return true;

	}

}
