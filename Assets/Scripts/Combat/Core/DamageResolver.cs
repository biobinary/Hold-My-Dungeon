using UnityEngine;

public static class DamageResolver {

	public static int Resolve(DamageContext context) {
	
		if (context == null || context.Target == null)
			return 0;

		if (context.Source != null) {
			context.Source.UnitStatusEffects
				.ModifyOutgoingDamage(context);
		}

		context.Target.UnitStatusEffects
			.ModifyIncomingDamage(context);

		int finalDamage = Mathf.Max(
			0, Mathf.CeilToInt(context.Damage)
		);

		context.Target.UnitHealth.TakeDamage(finalDamage);

		return finalDamage;
	}

}
