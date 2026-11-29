using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class UnitAbilitySet : MonoBehaviour {

	public event Action OnAbilitiesChanged;

	[SerializeField] private List<AbilityDefinition> m_startingAbilities = new();

	private List<AbilityInstance> m_abilities = new();
	public IReadOnlyList<AbilityInstance> Abilities => m_abilities.ToList();

	public bool Contains(AbilityInstance ability) {
		return ability != null && m_abilities.Contains(ability);
	}

	internal bool TryReplaceLoadout(IReadOnlyList<AbilityDefinition> definitions) {

		if (definitions == null || definitions.Count == 0)
			return false;

		HashSet<AbilityDefinition> uniqueDefinitions = new();
		List<AbilityInstance> replacement = new(definitions.Count);

		foreach (AbilityDefinition definition in definitions) {
			if (definition == null || !uniqueDefinitions.Add(definition))
				return false;

			AbilityInstance existing = m_abilities.Find(ability => ability?.Definition == definition);
			replacement.Add(existing ?? new AbilityInstance(definition));
		}

		m_abilities = replacement;
		OnAbilitiesChanged?.Invoke();
		return true;

	}

	public void TickCooldowns() {
		foreach (AbilityInstance ability in m_abilities.ToArray())
			ability?.TickCooldown();
	}

	public void ResetCooldowns() {
		foreach (AbilityInstance ability in m_abilities.ToArray())
			ability?.ResetCooldown();
	}

	private void Awake() {

		foreach (AbilityDefinition ability in m_startingAbilities) {
			AbilityInstance instance = new AbilityInstance(ability);
			m_abilities.Add(instance);
		}

		OnAbilitiesChanged?.Invoke();

	}

	public void AddAbility(AbilityDefinition abilityDefinition) {
		AbilityInstance instance = new AbilityInstance(abilityDefinition);
		m_abilities.Add(instance);
		OnAbilitiesChanged?.Invoke();
	}

	public void RemoveAbility(AbilityInstance abilityInstance) { 
		if (m_abilities.Remove(abilityInstance))
			OnAbilitiesChanged?.Invoke();
	}

}
