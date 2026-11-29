using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class GridObject {

    public event Action OnUnitsChanged;

    private readonly GridMap m_gridSystem;
    private readonly Vector2Int m_gridPosition;
    private readonly HashSet<Unit> m_units;
    private Component m_blocker;

    internal bool HasBlocker => m_blocker != null;

    public GridMap gridSystem => m_gridSystem;
    public Vector2Int gridPosition => m_gridPosition;

    public GridObject(
        GridMap gridSystem, 
        Vector2Int position) {
        
        m_gridSystem = gridSystem;
        m_gridPosition = position;
        m_units = new HashSet<Unit>();

    }

	public override string ToString() {
        
        StringBuilder sb = new StringBuilder();
        sb.Append($"{m_gridPosition.x}, {m_gridPosition.y}");

        foreach (Unit unit in m_units) {
			sb.AppendLine();
			sb.Append(unit.ToString());
        }

		return sb.ToString();

	}

    public bool AddUnit(Unit unit) {

        if (unit == null)
            return false;

        if (!m_units.Add(unit))
            return false;

        OnUnitsChanged?.Invoke();
        return true;

    }

    public bool RemoveUnit(Unit unit) {

        if (!m_units.Remove(unit))
            return false;

        OnUnitsChanged?.Invoke();
        return true;

    }

    internal void AppendUnitsTo(List<Unit> results) {
        results.AddRange(m_units);
    }

    public bool ContainsUnit(Unit unit) => m_units.Contains(unit);

    internal static bool TryMoveOccupant(GridObject source, GridObject destination, Unit unit) {

        if (!source.ContainsUnit(unit) || !destination.m_units.Add(unit))
            return false;

        source.m_units.Remove(unit);
        return true;

    }

    internal static bool TrySwapOccupants(GridObject firstCell, Unit first, GridObject secondCell, Unit second) {

        if (firstCell == secondCell || firstCell.m_units.Count != 1 || 
            secondCell.m_units.Count != 1)
            return false;

        if (!firstCell.ContainsUnit(first) || !secondCell.ContainsUnit(second))
            return false;

        firstCell.m_units.Remove(first);
        secondCell.m_units.Remove(second);
        
        firstCell.m_units.Add(second);
        secondCell.m_units.Add(first);

        return true;

    }

    internal void NotifyUnitsChanged() => OnUnitsChanged?.Invoke();

    internal bool TryBlock(Component owner) {

        if (owner == null || HasBlocker)
            return false;

        m_blocker = owner;
        return true;

    }

    internal bool TryUnblock(Component owner) {

        if (ReferenceEquals(owner, null) || !ReferenceEquals(m_blocker, owner))
            return false;

        m_blocker = null;
        return true;

    }

    public bool HasOtherUnit(Unit actor) {

        foreach (Unit unit in m_units) {
            if (unit != null && unit != actor && unit.isActiveAndEnabled)
                return true;
        }

        return false;

    }

}
