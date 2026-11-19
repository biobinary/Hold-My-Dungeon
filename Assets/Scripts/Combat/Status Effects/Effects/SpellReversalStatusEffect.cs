using UnityEngine;

[CreateAssetMenu(
	fileName = "Spell Reversal",
	menuName = "Combat/Status Effects/Spell Reversal")]
public sealed class SpellReversalStatusEffect : StatusEffectDefinition {

	public override bool BlocksApplication(
		StatusEffectInstance effect, StatusEffectDefinition incoming) {

		return incoming is SpellReversalStatusEffect && incoming != this;

	}

	internal static StatusEffectInstance FindActive(UnitStatusEffects statusEffects) {
		
		if (statusEffects == null || !statusEffects.isActiveAndEnabled)
			return null;

		foreach (StatusEffectInstance effect in statusEffects.ActiveEffects) {
			
			if (effect.Definition != null && effect.Definition is SpellReversalStatusEffect)
				return effect;

		}

		return null;

	}

}
