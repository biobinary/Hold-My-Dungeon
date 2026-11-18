using UnityEngine;

[CreateAssetMenu(
	fileName = "Warded",
	menuName = "Combat/Status Effects/Warded")]
public class WardedStatusEffect : StatusEffectDefinition {

	[Header("Warded Settings")]
	[SerializeField, Range(0.1f, 0.99f)] private float m_damageReduction = 0.5f;

	public override void ModifyIncomingDamage(
		StatusEffectInstance effect,
		DamageContext context) {

		if (context == null)
			return;

		context.Damage *= 1.0f - m_damageReduction;

	}

}
