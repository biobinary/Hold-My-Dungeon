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

		results.Clear();

		if (definition == null || caster == null)
			return;

		if (!caster.IsOnGrid || impactCenters == null || impactCenters.Count == 0)
			return;

		AbilityTargetRules rules = definition.TargetRules;
		if (rules == null)
			return;

		float radius = definition.ImpactRadius;
		if (!(radius > 0f) || float.IsInfinity(radius))
			return;

		GridSystem grid = caster.GridSystem;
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

			if (!AbilityTargetValidator.IsRelationValid(rules.Relation, caster, unit))
				continue;

			if (!m_processedUnits.Add(unit))
				continue;

			if (useGridDistance)
				AddGridImpactHits(unit, radiusSquared, results);
			else
				AddWorldImpactHits(unit, impactCenters, radiusSquared, results);
		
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

	private void AddGridImpactHits(Unit unit, float radiusSquared, List<Unit> results) {

		Vector2Int position = unit.GridPosition;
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
