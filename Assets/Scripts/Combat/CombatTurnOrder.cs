using System;
using System.Collections.Generic;

public sealed class CombatTurnOrder {
	
	private readonly List<UnitFaction> m_factions = new();
	private readonly Dictionary<UnitFaction, HashSet<Unit>> m_units = new();

	private int m_index = -1;
	private int m_round;

	public IReadOnlyList<UnitFaction> Factions => m_factions;

	public int CurrentRound => m_round;

	public bool RegisterUnit(UnitFaction faction, Unit unit) {
		
		if (unit == null)
			return false;

		if (!m_units.TryGetValue(faction, out var units)) {
			units = new HashSet<Unit>();

			m_units.Add(faction, units);
			m_factions.Add(faction);
		}

		return units.Add(unit);
	
	}

	public bool UnregisterUnit(UnitFaction faction, Unit unit) {
		
		if (ReferenceEquals(unit, null))
			return false;

		if (!m_units.TryGetValue(faction, out var units))
			return false;

		if (!units.Remove(unit))
			return false;

		if (units.Count == 0)
			RemoveFaction(faction);

		return true;
	
	}

	private void RemoveFaction(UnitFaction faction) {
		
		int removedIndex = m_factions.IndexOf(faction);

		if (removedIndex < 0)
			return;

		m_units.Remove(faction);
		m_factions.RemoveAt(removedIndex);

		if (removedIndex <= m_index)
			m_index--;

		if (m_factions.Count < 2) {
			m_index = -1;
			m_round = 0;
		}

	}

	public bool TryNext(
		out UnitFaction faction, out HashSet<Unit> units, 
		out int round
	) {
		
		faction = default;
		units = new HashSet<Unit>();
		round = m_round;

		if (m_factions.Count < 2)
			return false;

		int previousIndex = m_index;

		m_index = (m_index + 1) % m_factions.Count;

		if (m_round == 0 || (m_index == 0 && previousIndex >= 0))
			m_round++;

		faction = m_factions[m_index];
		units = m_units[faction];
		round = m_round;

		return true;

	}

	public void Clear() {
		
		m_units.Clear();
		m_factions.Clear();

		m_index = -1;
		m_round = 0;

	}

}