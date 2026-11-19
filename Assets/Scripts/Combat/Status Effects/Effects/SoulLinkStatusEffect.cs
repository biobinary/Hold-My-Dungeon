using UnityEngine;

[CreateAssetMenu(
	fileName = "Soul Link",
	menuName = "Combat/Status Effects/Soul Link")]
public class SoulLinkStatusEffect : StatusEffectDefinition {

	[Header("Soul Link Settings")]
	[SerializeField, Range(0f, 1f)] private float m_transferPercentage = 0.3f;

	public override void RedirectIncomingDamage(
		StatusEffectInstance effect, DamageContext context) {
		
		Unit protector = effect.Source;

		if (protector == null ||  !protector.isActiveAndEnabled ||
			!protector.IsAlive || protector.IsKnockdown)
			return;

		if (context.IsTransferred)
			return;

		context.TransferDamage(
			protector,
			m_transferPercentage
		);

	}

	public override void OnTurnStart(StatusEffectInstance effect) {

		if (effect.Source == null || !effect.Source.isActiveAndEnabled || 
			!effect.Source.IsAlive || effect.Source.IsKnockdown) {

			UnitStatusEffects unitStatusEffects = effect.Owner.UnitStatusEffects;

			if (unitStatusEffects != null)
				unitStatusEffects.Remove(effect);

		}

	}

}
