using Sisus.Init;
using System.Collections.Generic;

[Service]
public sealed class CombatManager {
    
	public event System.Action OnTurnChanged;

	public int Round {  get; private set; }

	private readonly CombatTurnOrder m_turnOrder = new();

	private HashSet<Unit> m_activeUnits = new();
	private UnitFaction m_activeFaction = UnitFaction.None;

	public bool RegisterUnit(Unit unit) {
		
		if(unit == null || !unit.isActiveAndEnabled || unit.ActionPoints == null)
			return false;

		return m_turnOrder.RegisterUnit(unit.UnitFaction, unit);

	}

	public bool UnregisterUnit(Unit unit) {

		if (unit == null || !unit.isActiveAndEnabled || unit.ActionPoints == null)
			return false;

		return m_turnOrder.UnregisterUnit(unit.UnitFaction, unit);

	}

}
