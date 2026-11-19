using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

[CreateAssetMenu(
	fileName = "Resonant Defense",
	menuName = "Combat/Status Effects/Resonant Defense")]
public sealed class ResonantDefenseStatusEffect : StatusEffectDefinition {

	private const float DamageMultiplier = 0.5f;
	private readonly ConditionalWeakTable<StatusEffectInstance, Dictionary<Unit, bool>>
		m_reductionUsedByEffect = new();

	public override bool BlocksApplication(
		StatusEffectInstance effect,
		StatusEffectDefinition incoming) {

		return incoming is ResonantDefenseStatusEffect && incoming != this;

	}

	public override void ModifyIncomingDamage(StatusEffectInstance effect, DamageContext context) {
		
		Unit source = context?.Source;
		if (source == null || !(context.Damage > 0f))
			return;

		Dictionary<Unit, bool> reductionUsedBySource = m_reductionUsedByEffect.GetOrCreateValue(effect);
		
		if (!reductionUsedBySource.TryGetValue(source, out bool reductionUsed)) {
		
			context.DamageWillApply += () => {
				
				if (!reductionUsedBySource.ContainsKey(source))
					reductionUsedBySource.Add(source, false);

			};
			
			return;
		
		}

		if (reductionUsed)
			return;

		reductionUsedBySource[source] = true;
		context.Damage *= DamageMultiplier;

	}

}
