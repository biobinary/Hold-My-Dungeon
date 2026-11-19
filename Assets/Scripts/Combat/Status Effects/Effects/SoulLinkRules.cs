
using System.Collections.Generic;
using UnityEngine;

public static class SoulLinkRules {

	internal static bool CanLink(
		Unit caster, 
		Unit target, 
		SoulLinkStatusEffect definition, 
		IReadOnlyList<Unit> allies) {

		if (caster == null || target == null || definition == null || allies == null)
			return false;

		if (!caster.IsAlive || !target.IsAlive)
			return false;

		if (caster.IsKnockdown || target.IsKnockdown)
			return false;

		if (!caster.IsOnGrid || !target.IsOnGrid)
			return false;

		if (caster == target)
			return false;

		if (!ContainsUnit(allies, target))
			return false;

		UnitStatusEffects targetEffects = target.UnitStatusEffects;

		if (targetEffects == null)
			return false;

		foreach (var effect in targetEffects.ActiveEffects) {
			if (effect.Definition == definition &&
				effect.Source != caster)
				return false;
		}

		return true;

	}

	public static bool TryLink(
		Unit caster,
		Unit target,
		SoulLinkStatusEffect definition,
		IReadOnlyList<Unit> allies) {

		if (!CanLink(caster, target, definition, allies))
			return false;

		if (!target.UnitStatusEffects.TryApply(definition, caster))
			return false;

		foreach (Unit ally in allies) {

			if (ally == null || ally == target)
				continue;

			var effects = ally.GetComponent<UnitStatusEffects>();

			if (effects == null)
				continue;

			foreach (var effect in effects.ActiveEffects) {

				if (effect.Definition != definition || effect.Source != caster)
					continue;

				effects.Remove(definition);
				break;

			}

		}

		return true;

	}

	private static bool ContainsUnit(
		IReadOnlyList<Unit> units, Unit target) {

		foreach (var unit in units) {
			if (unit == target)
				return true;
		}

		return false;

	}

}
