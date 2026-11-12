using System.Collections.Generic;
using UnityEngine;

internal sealed class AreaUnitPreview {

	private readonly TargetingPreviewPresenter m_presenter;
	private readonly List<Unit> m_gridUnits = new();
	private readonly List<Vector2Int> m_gridImpactCenters = new();
	private readonly Dictionary<Vector2Int, UnitFaction> m_affectedCells = new();
	private readonly Dictionary<Vector2Int, long> m_unitMarkerIds = new();
	private readonly List<Vector2Int> m_cellsToClear = new();

	public AreaUnitPreview(TargetingPreviewPresenter presenter) {
		m_presenter = presenter;
	}

	public void Update(
		Unit caster,
		AbilityTargetRelation relation,
		AbilityTargetRangeMode rangeMode,
		IReadOnlyList<Vector3> impactCenters,
		float radius) {

		if (m_presenter == null)
			return;
		
		if (impactCenters.Count == 0) {
			Clear();
			return;
		}

		bool useGridDistance = rangeMode == AbilityTargetRangeMode.GridDistance;
		if (useGridDistance)
			CollectGridImpactCenters(caster.GridSystem, impactCenters);

		CollectAffectedCells(caster, relation, impactCenters, radius * radius, useGridDistance);
		UpdateUnitGridMarkers();

	}

	public void Clear() {
		
		if (m_presenter != null) {
			foreach (long id in m_unitMarkerIds.Values)
				m_presenter.HideUnitGridIndicator(id);
		}
		
		m_unitMarkerIds.Clear();
	
	}

	private void CollectGridImpactCenters(GridSystem grid, IReadOnlyList<Vector3> impactCenters) {
		m_gridImpactCenters.Clear();

		for (int i = 0; i < impactCenters.Count; i++) {
			if (!grid.TryGetGridPosition(impactCenters[i], out Vector2Int cell))
				continue;
			if (grid.IsValidGridPosition(cell))
				m_gridImpactCenters.Add(cell);
		}
	}

	private void CollectAffectedCells(
		Unit caster, 
		AbilityTargetRelation relation, 
		IReadOnlyList<Vector3> impactCenters, 
		float radiusSquared,
		bool useGridDistance) {

		m_affectedCells.Clear();
		caster.GridSystem.GridMap.CopyUnits(m_gridUnits);
		
		foreach (Unit unit in m_gridUnits) {
		
			if (unit == null || !unit.isActiveAndEnabled)
				continue;
			
			if (!unit.IsAlive || !unit.IsOnGrid)
				continue;

			UnitFaction faction = unit.UnitFaction;
			if (faction == UnitFaction.None)
				continue;

			bool isAlly = faction == caster.UnitFaction;
			
			if (relation == AbilityTargetRelation.Ally && !isAlly)
				continue;
			
			if (relation == AbilityTargetRelation.Enemy && isAlly)
				continue;
			
			Vector2Int gridPosition = unit.GridPosition;
			bool isWithinImpactRadius = useGridDistance
				? IsWithinGridImpactRadius(gridPosition, radiusSquared)
				: IsWithinImpactRadius(unit.transform.position, impactCenters, radiusSquared);
			
			if (!isWithinImpactRadius)
				continue;

			if (isAlly && m_affectedCells.ContainsKey(gridPosition))
				continue;

			m_affectedCells[gridPosition] = faction;

		}

	}

	private bool IsWithinGridImpactRadius(Vector2Int position, float radiusSquared) {
		
		foreach (Vector2Int center in m_gridImpactCenters) {
		
			float x = (float)position.x - center.x;
			float z = (float)position.y - center.y;
			
			if (x * x + z * z <= radiusSquared)
				return true;
		
		}

		return false;

	}

	private static bool IsWithinImpactRadius(
		Vector3 position, IReadOnlyList<Vector3> impactCenters, float radiusSquared) {

		for (int i = 0; i < impactCenters.Count; i++) {
			
			Vector3 center = impactCenters[i];
			float x = position.x - center.x;
			float z = position.z - center.z;
		
			if (x * x + z * z <= radiusSquared)
				return true;
		
		}
		
		return false;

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
