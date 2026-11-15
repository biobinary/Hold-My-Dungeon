using System.Collections.Generic;
using UnityEngine;

public sealed class AreaUnitQuery {

	private readonly List<Unit> m_gridUnits = new();
	private readonly HashSet<Unit> m_processedUnits = new();
	private readonly List<Vector2Int> m_gridImpactCenters = new();

	public void CollectAffectedUnits(
		AbilityDefinition definition,
		Unit caster,
		IReadOnlyList<Vector3> impactCenters,
		List<Unit> results) {

		if (caster == null || !caster.IsOnGrid) {
			results.Clear();
			return;
		}

		CollectAffectedUnits(definition, caster.GridSystem, caster.UnitFaction,
			impactCenters, results, useLiveGridPosition: false);
	}

	internal void CollectAffectedUnits(
		AbilityDefinition definition,
		GridSystem grid,
		UnitFaction casterFaction,
		IReadOnlyList<Vector3> impactCenters,
		List<Unit> results) {

		CollectAffectedUnits(definition, grid, casterFaction,
			impactCenters, results, useLiveGridPosition: true);
	}

	private void CollectAffectedUnits(
		AbilityDefinition definition,
		GridSystem grid,
		UnitFaction casterFaction,
		IReadOnlyList<Vector3> impactCenters,
		List<Unit> results,
		bool useLiveGridPosition) {

		results.Clear();

		if (definition == null || grid == null || !grid.HasActiveGrid)
			return;

		if (impactCenters == null || impactCenters.Count == 0)
			return;

		AbilityTargetRules rules = definition.TargetRules;
		if (rules == null)
			return;

		float radius = definition.ImpactRadius;
		if (!(radius > 0f) || float.IsInfinity(radius))
			return;

		bool useGridDistance = rules.RangeMode == AbilityTargetRangeMode.GridDistance;
		if (useGridDistance) {
			CollectGridImpactCenters(grid, impactCenters);
			if (m_gridImpactCenters.Count == 0)
				return;
		}

		float radiusSquared = radius * radius;
		grid.GridMap.CopyUnits(m_gridUnits);

		foreach (Unit unit in m_gridUnits) {
			
			if (unit == null || !unit.isActiveAndEnabled)
				continue;

			if (!unit.IsAlive || !unit.IsOnGrid)
				continue;

			if (!AbilityTargetValidator.IsRelationValid(rules.Relation, casterFaction, unit))
				continue;

			if (!m_processedUnits.Add(unit))
				continue;

			if (useGridDistance) {

				Vector2Int position = unit.GridPosition;

				if (useLiveGridPosition &&
					!AbilityTargetValidator.TryGetGroundCell(grid, unit.transform.position, out position))
					continue;

				AddGridImpactHits(unit, position, radiusSquared, results);

			} else {
				AddWorldImpactHits(unit, impactCenters, radiusSquared, results);

			}
		
		}

		m_gridUnits.Clear();
		m_processedUnits.Clear();

	}

	private void CollectGridImpactCenters(GridSystem grid, IReadOnlyList<Vector3> impactCenters) {
		
		m_gridImpactCenters.Clear();

		for (int i = 0; i < impactCenters.Count; i++) {
			if (AbilityTargetValidator.TryGetGroundCell(grid, impactCenters[i], out Vector2Int cell))
				m_gridImpactCenters.Add(cell);
		}

	}

	private void AddGridImpactHits(
		Unit unit, Vector2Int position, float radiusSquared, List<Unit> results) {

		foreach (Vector2Int center in m_gridImpactCenters) {
			float x = (float)position.x - center.x;
			float z = (float)position.y - center.y;

			if (x * x + z * z <= radiusSquared)
				results.Add(unit);
		}

	}

	private static void AddWorldImpactHits(
		Unit unit, IReadOnlyList<Vector3> impactCenters, float radiusSquared, List<Unit> results) {

		Vector3 position = unit.transform.position;
		for (int i = 0; i < impactCenters.Count; i++) {
			Vector3 center = impactCenters[i];
			float x = position.x - center.x;
			float z = position.z - center.z;

			if (x * x + z * z <= radiusSquared)
				results.Add(unit);
		}

	}

}
