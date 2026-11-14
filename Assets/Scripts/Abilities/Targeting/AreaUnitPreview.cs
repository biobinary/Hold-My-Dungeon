using System.Collections.Generic;
using UnityEngine;

internal sealed class AreaUnitPreview {

	private readonly TargetingPreviewPresenter m_presenter;
	private readonly AreaUnitQuery m_unitQuery = new();
	private readonly List<Unit> m_affectedUnits = new();
	private readonly Dictionary<Vector2Int, UnitFaction> m_affectedCells = new();
	private readonly Dictionary<Vector2Int, long> m_unitMarkerIds = new();
	private readonly List<Vector2Int> m_cellsToClear = new();

	public AreaUnitPreview(TargetingPreviewPresenter presenter) {
		m_presenter = presenter;
	}

	public void Update(
		AbilityDefinition definition,
		Unit caster,
		IReadOnlyList<Vector3> impactCenters) {

		if (m_presenter == null)
			return;
		
		if (impactCenters.Count == 0) {
			Clear();
			return;
		}

		m_unitQuery.CollectAffectedUnits(definition, caster, impactCenters, m_affectedUnits);
		CollectAffectedCells(caster);
		UpdateUnitGridMarkers();

	}

	public void Clear() {
		
		if (m_presenter != null) {
			foreach (long id in m_unitMarkerIds.Values)
				m_presenter.HideUnitGridIndicator(id);
		}
		
		m_unitMarkerIds.Clear();
		m_affectedUnits.Clear();
	
	}

	private void CollectAffectedCells(Unit caster) {

		m_affectedCells.Clear();

		foreach (Unit unit in m_affectedUnits) {
			
			Vector2Int gridPosition = unit.GridPosition;
			UnitFaction faction = unit.UnitFaction;
			bool isAlly = faction == caster.UnitFaction;

			if (isAlly && m_affectedCells.ContainsKey(gridPosition))
				continue;

			m_affectedCells[gridPosition] = faction;

		}

	}

	private void UpdateUnitGridMarkers() {
		
		m_cellsToClear.Clear();
		
		foreach (var marker in m_unitMarkerIds) {
		
			if (m_affectedCells.ContainsKey(marker.Key))
				continue;

			m_presenter.HideUnitGridIndicator(marker.Value);
			m_cellsToClear.Add(marker.Key);
		
		}

		foreach (Vector2Int gridPosition in m_cellsToClear)
			m_unitMarkerIds.Remove(gridPosition);

		foreach (var cell in m_affectedCells) {
			
			Vector2Int gridPosition = cell.Key;
			UnitFaction faction = cell.Value;
			
			if (m_unitMarkerIds.TryGetValue(gridPosition, out long id)) {
			
				if (m_presenter.UpdateUnitGridIndicator(id, gridPosition, faction))
					continue;
				
				m_unitMarkerIds.Remove(gridPosition);

			}
			
			if (m_presenter.TryShowUnitGridIndicator(gridPosition, faction, out id))
				m_unitMarkerIds.Add(gridPosition, id);
		
		}

	}
}
