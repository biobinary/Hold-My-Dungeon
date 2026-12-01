using UnityEngine;

[CreateAssetMenu(
	fileName = "ApplyStatusToSelfAbilityDefinition",
	menuName = "Abilities/Definition/Apply Status to Self")]
public sealed class ApplyStatusToSelfAbilityDefinition : AbilityDefinition {

	[SerializeField] private StatusEffectDefinition m_statusEffect;

	public override IUnitAction CreateAction(
		Unit caster,
		AbilityTarget target,
		CombatManager combatManager,
		AbilityVFXController abilityVFXController = null,
		AbilitySFXController abilitySFXController = null) {

		if (!HasValidStatus())
			return null;

		IUnitAction action = new ApplyStatusToSelfAction(
			caster, 
			this, 
			target, 
			m_statusEffect,
			abilityVFXController,
			abilitySFXController: abilitySFXController
		);

		return new CastAction(
			action, 
			AnimationData, 
			abilityVFXController, 
			this,
			abilitySFXController: abilitySFXController
		);

	}

	public override bool TryGetEffect(out AbilityEffects abilityEffects) {
		
		abilityEffects = default;
		if (!HasValidStatus())
			return false;

		abilityEffects = new AbilityEffects(
			0, 
			0, 
			DamageType.None, 
			new[] { m_statusEffect }
		);
		
		return true;

	}

	private bool HasValidStatus() {
		
		if (TargetRules?.Selection != AbilityTargetSelection.Self)
			return false;

		return m_statusEffect != null && m_statusEffect.DurationTurns > 0;

	}

}
