using System.Collections.Generic;

public sealed class CombatTurnRegistry {

	private readonly List<UnitFaction> m_factions = new();
	private readonly Dictionary<UnitFaction, HashSet<Unit>> m_units = new();
	private int m_index = -1;

	public IReadOnlyList<UnitFaction> Factions { get; }

	public CombatTurnRegistry() {
		Factions = m_factions.AsReadOnly();
	}

	private static bool IsEligible(Unit unit, UnitFaction faction) {
		
		if (unit == null || !unit.isActiveAndEnabled)
			return false;

		if (!unit.IsAlive || unit.IsKnockdown)
			return false;

		if (unit.ActionPoints == null)
			return false;

		if (faction == UnitFaction.None || unit.UnitFaction != faction)
			return false;

		return true;

	}

	public IEnumerable<Unit> GetUnits(UnitFaction faction) {

		if (!m_units.TryGetValue(faction, out HashSet<Unit> units))
			yield break;

		foreach (Unit unit in units)
			yield return unit;

	}

	public bool Contains(Unit unit) {
		return unit != null && IsEligible(unit, unit.UnitFaction) &&
			m_units.TryGetValue(unit.UnitFaction, out var units) && units.Contains(unit);
	}

	public bool RegisterUnit(Unit unit) {
		
		if (unit == null || !IsEligible(unit, unit.UnitFaction))
			return false;

		foreach (HashSet<Unit> registered in m_units.Values)
			if (registered.Contains(unit))
				return false;

		if (!m_units.TryGetValue(unit.UnitFaction, out var units)) {
			
			units = new HashSet<Unit>();
			m_units.Add(unit.UnitFaction, units);

			if (unit.UnitFaction == UnitFaction.Player) {
			
				m_factions.Insert(0, unit.UnitFaction);
				if (m_index >= 0)
					m_index++;
			
			} else {
				m_factions.Add(unit.UnitFaction);
			
			}

		}

		return units.Add(unit);
	
	}

	public bool UnregisterUnit(Unit unit) {

		if (ReferenceEquals(unit, null))
			return false;

		for (int i = 0; i < m_factions.Count; i++) {

			UnitFaction faction = m_factions[i];
			HashSet<Unit> units = m_units[faction];

			if (!units.Remove(unit))
				continue;

			if (units.Count == 0)
				RemoveFaction(faction);

			return true;

		}

		return false;

	}

	private void RemoveFaction(UnitFaction faction) {
	
		int removedIndex = m_factions.IndexOf(faction);
		
		m_units.Remove(faction);
		m_factions.RemoveAt(removedIndex);
		
		if (removedIndex <= m_index)
			m_index--;
		
		if (m_factions.Count == 0)
			m_index = -1;
	
	}

	public bool TryNext(out UnitFaction faction, out HashSet<Unit> units) {
	
		faction = UnitFaction.None;
		units = new HashSet<Unit>();

		for (int attempt = 0; attempt < m_factions.Count; attempt++) {
		
			m_index = (m_index + 1) % m_factions.Count;
			UnitFaction candidate = m_factions[m_index];

			foreach (Unit unit in m_units[candidate])
			
				if (IsEligible(unit, candidate))
					units.Add(unit);

			if (units.Count == 0)
				continue;

			faction = candidate;
			return true;

		}

		return false;

	}

	public bool HasOpposingFactions() {
		return HasUnits(UnitFaction.Player) && HasUnits(UnitFaction.Enemy);
	}

	private bool HasUnits(UnitFaction faction) {
		if (m_units.TryGetValue(faction, out var units))
			foreach (Unit unit in units)
				if (IsEligible(unit, faction))
					return true;
		return false;
	}

	public void Clear() {
		m_units.Clear();
		m_factions.Clear();
		m_index = -1;
	}
}
