using UnityEngine;

[CreateAssetMenu(
	fileName = "Wet",
	menuName = "Combat/Status Effects/Wet")]
public class WetStatusEffect : StatusEffectDefinition {

	[Header("Interactions")]
	[SerializeField] private StatusEffectDefinition m_burningEffect;
	[SerializeField] private float m_iceDamageIncrease = 0.25f;

	public override void OnApplied(StatusEffectInstance effect) {
		
		if (effect.Owner == null)
			return;

		UnitStatusEffects statusEffect = effect.Owner.UnitStatusEffects;
		if (statusEffect == null)
			return;

		statusEffect.Remove(m_burningEffect);

	}

	public override void ModifyIncomingDamage(
		StatusEffectInstance effect, 
		DamageContext context) {

		if (context == null)
			return;

		if (context.Type != DamageType.Ice)
			return;

		context.Damage *= 1.0f + m_iceDamageIncrease;

	}

}
