using UnityEngine;

[CreateAssetMenu(
	fileName = "Chilled",
	menuName = "Combat/Status Effects/Chilled")]
public class ChilledStatusEffect : StatusEffectDefinition {

	[Header("Chilled Settings")]
	[SerializeField] private float m_reductionPerStack = 0.05f;

	public override float ModifyDistancePerAP(
		StatusEffectInstance effect, float currentDistancePerAP) {

		float reduction = m_reductionPerStack * effect.Stacks;

		float multiplier = Mathf.Clamp(
			1.0f - reduction, 
			0.1f, 
			1.0f
		);

		return currentDistancePerAP * multiplier;

	}

}
