
using UnityEngine;

public static class DamageResolver {
	public static int Resolve(DamageContext context) {

		if (context == null || context.Target == null)
			return 0;

		if (!context.Target.IsAlive || context.Target.IsKnockdown)
			return 0;

		if (!context.IsTransferred && context.Source != null) {

			PlayerStats playerStats = context.Source.PlayerStats;
			if (playerStats != null && playerStats.AttackDamageBonusPercent > 0)
				context.Damage = (float)(context.Damage * (100d + playerStats.AttackDamageBonusPercent) / 100d);

			context.Source.UnitStatusEffects
				.ModifyOutgoingDamage(context);
		}

		context.Target.UnitStatusEffects
			.ModifyIncomingDamage(context);

		context.Damage = Mathf.Max(
			0,
			Mathf.CeilToInt(context.Damage)
		);

		if (!context.IsTransferred) {
			context.Target.UnitStatusEffects
				.RedirectIncomingDamage(context);
		}

		int finalDamage = Mathf.Max(
			0,
			Mathf.RoundToInt(context.Damage)
		);

		UnitHealth health = context.Target.UnitHealth;
		
		bool willApplyDamage = finalDamage > 0 && health.HasHealth;
		context.CompleteDamageApplication(willApplyDamage);
		if (willApplyDamage)
			health.TakeDamage(finalDamage);

		foreach (DamageTransfer transfer in context.Transfers) {

			if (transfer.Target == null)
				continue;

			if (!transfer.Target.IsAlive || transfer.Target.IsKnockdown || 
				!transfer.Target.IsOnGrid)
				continue;

			DamageContext transferredContext = new DamageContext(
				source: context.Source,
				target: transfer.Target,
				baseDamage: transfer.Amount,
				type: context.Type,
				isProjectile: false,
				isTransferred: true
			);

			Resolve(transferredContext);

		}

		return finalDamage;

	}

}
