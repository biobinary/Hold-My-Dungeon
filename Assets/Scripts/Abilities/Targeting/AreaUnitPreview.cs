using System.Collections.Generic;
using UnityEngine;

internal sealed class AreaUnitPreview {

	private readonly TargetingPreviewPresenter m_presenter;
	private readonly List<Unit> m_gridUnits = new();
	private readonly Dictionary<Vector2Int, UnitFaction> m_affectedCells = new();
	private readonly Dictionary<Vector2Int, long> m_unitMarkerIds = new();
	private readonly List<Vector2Int> m_cellsToClear = new();

	public AreaUnitPreview(TargetingPreviewPresenter presenter) {
		m_presenter = presenter;
	}

	public void Update(
		Unit caster,
		AbilityTargetRelation relation,
		IReadOnlyList<Vector3> impactCenters,
		float radius) {

		if (m_presenter == null)
			return;
		
		if (impactCenters.Count == 0) {
			Clear();
			return;
		}

		CollectAffectedCells(caster, relation, impactCenters, radius * radius);
		UpdateUnitGridMarkers();

	}

	public void Clear() {
		
		if (m_presenter != null) {
			foreach (long id in m_unitMarkerIds.Values)
				m_presenter.HideUnitGridIndicator(id);
		}
		
		m_unitMarkerIds.Clear();
	
	}

	private void CollectAffectedCells(
		Unit caster, 
		AbilityTargetRelation relation, 
		IReadOnlyList<Vector3> impactCenters, 
		float radiusSquared) {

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
			
			if (!IsWithinImpactRadius(unit.transform.position, impactCenters, radiusSquared))
				continue;

			Vector2Int gridPosition = unit.GridPosition;
			if (isAlly && m_affectedCells.ContainsKey(gridPosition))
				continue;

			m_affectedCells[gridPosition] = faction;

		}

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
