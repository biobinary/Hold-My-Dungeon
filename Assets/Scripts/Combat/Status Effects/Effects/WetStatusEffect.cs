using UnityEngine;

[CreateAssetMenu(
	fileName = "Wet",
	menuName = "Combat/Status Effects/Wet")]
public class WetStatusEffect : StatusEffectDefinition {

	[Header("Interactions")]
	[SerializeField] private StatusEffectDefinition m_burningEffect;

	public override void OnApplied(StatusEffectInstance effect) {
		
		if (effect.Owner == null)
			return;

		UnitStatusEffects statusEffect = effect.Owner.UnitStatusEffects;
		if (statusEffect == null)
			return;

		statusEffect.Remove(m_burningEffect);

	}

}
