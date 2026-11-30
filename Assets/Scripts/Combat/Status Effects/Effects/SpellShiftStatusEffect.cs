using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Spell Shift", menuName = "Combat/Status Effects/Spell Shift")]
public sealed class SpellShiftStatusEffect : StatusEffectDefinition {

	[Header("Spell Shift Settings")]
	[SerializeField, Min(1)] private int m_slotCount = 3;
	[SerializeField] private List<AbilityDefinition> m_pool = new();
	[SerializeField] private List<AbilityDefinition> m_excluded = new();

	[Header("VFX")]
	[SerializeField] private GameObject m_spellShiftVFXPrefab;

	private static readonly System.Random s_random = new();

	public override bool IsCombatOnly => true;

	public override bool CanApplyTo(Unit target) =>
		HasPlayerLoadout(target) && TryBuildEligiblePool(out _, out _);

	public override void OnExpired(StatusEffectInstance effect) {

		Unit owner = effect.Owner;
		if (!HasPlayerLoadout(owner))
			return;

		if (!TryBuildEligiblePool(out List<AbilityDefinition> eligible, out string problem)) {
			LogInvalidConfiguration(problem);
			return;
		}

		PlayerStats playerStats = owner.PlayerStats;
		int bonusSlots = playerStats != null ? playerStats.SpellShiftSlotBonus : 0;
		int slotCount = m_slotCount + Mathf.Min(bonusSlots, eligible.Count - m_slotCount);

		List<AbilityDefinition> loadout = new(slotCount);
		
		while (loadout.Count < slotCount) {
		
			int lastIndex = eligible.Count - 1;
			int index = s_random.Next(eligible.Count);
			
			loadout.Add(eligible[index]);
			
			eligible[index] = eligible[lastIndex];
			eligible.RemoveAt(lastIndex);
		
		}

		if (owner.UnitAbilitySet.TryReplaceLoadout(loadout))
			PlayReplaceVFX(owner);

	}

	private static bool HasPlayerLoadout(Unit target) {

		if (target == null || target.UnitFaction != UnitFaction.Player)
			return false;

		return target.UnitAbilitySet != null;

	}

	private void OnValidate() {

		if (!TryBuildEligiblePool(out _, out string problem))
			LogInvalidConfiguration(problem);

	}

	private void LogInvalidConfiguration(string problem) =>
		Debug.LogWarning($"Spell Shift configuration is invalid. {problem}", this);

	private bool TryBuildEligiblePool(out List<AbilityDefinition> eligible, out string problem) {

		eligible = null;
		if (m_slotCount < 1) {
			problem = "Slot Count must be positive.";
			return false;
		}

		if (!TryReadUniqueAbilities(m_pool, "Pool", out HashSet<AbilityDefinition> pool, out problem))
			return false;

		if (!TryReadUniqueAbilities(m_excluded, "Excluded", out HashSet<AbilityDefinition> excluded, out problem))
			return false;

		if (!excluded.IsSubsetOf(pool)) {
			problem = "Every Excluded ability must be present in Pool.";
			return false;
		}

		if (pool.Count - excluded.Count < m_slotCount) {
			problem = "Pool has too few eligible abilities to fill Slot Count.";
			return false;
		}

		List<AbilityDefinition> choices = new();
		foreach (AbilityDefinition ability in m_pool) {
			
			if (excluded.Contains(ability))
				continue;

			if (ability.TargetingStrategy == null || ability.TargetRules?.IsConfigured != true) {
				problem = $"Set a targeting strategy and rules for {ability.name}.";
				return false;
			}

			choices.Add(ability);
		
		}

		eligible = choices;
		problem = null;
		
		return true;

	}

	private static bool TryReadUniqueAbilities(
		List<AbilityDefinition> configured,
		string fieldName,
		out HashSet<AbilityDefinition> abilities,
		out string problem) {

		abilities = new();
		if (configured == null) {
			problem = $"{fieldName} is missing.";
			return false;
		}

		foreach (AbilityDefinition ability in configured) {
			
			if (ability == null) {
				problem = $"{fieldName} contains an empty reference.";
				return false;
			}

			if (!abilities.Add(ability)) {
				problem = $"{fieldName} contains {ability.name} more than once.";
				return false;
			}

		}

		problem = null;
		return true;

	}

	private void PlayReplaceVFX(Unit owner) {

		if (m_spellShiftVFXPrefab == null || owner == null)
			return;

		UnitStatusEffects statusEffects = owner.UnitStatusEffects;
		if (statusEffects != null && statusEffects.TryGetComponent(out UnitStatusEffectVFX visual))
			visual.PlayOneShot(m_spellShiftVFXPrefab);

	}

}
