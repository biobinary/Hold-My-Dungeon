using System.Collections.Generic;
using UnityEngine;

public sealed class AreaUnitQuery {

	internal readonly struct AffectedUnitQuery {

		public AbilityDefinition Definition { get; }
		public GridSystem Grid { get; }
		public UnitFaction CasterFaction { get; }
		public IReadOnlyList<Vector3> ImpactCenters { get; }

		public bool UseLiveGridPosition { get; }
		public MovementPlan ProjectedMove { get; }

		public AffectedUnitQuery(
			AbilityDefinition definition,
			GridSystem grid,
			UnitFaction casterFaction,
			IReadOnlyList<Vector3> impactCenters,
			bool useLiveGridPosition,
			MovementPlan projectedMove = null) {

			Definition = definition;
			Grid = grid;
			CasterFaction = casterFaction;
			ImpactCenters = impactCenters;

			UseLiveGridPosition = useLiveGridPosition;
			ProjectedMove = projectedMove;
		
		}

	}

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

		AffectedUnitQuery affectedUnitQuery = new(
			definition,
			caster.GridSystem,
			caster.UnitFaction,
			impactCenters,
			useLiveGridPosition: false
		);

		CollectAffectedUnits(
			in affectedUnitQuery, 
			results
		);

	}

	internal void CollectAffectedUnitsAfterMove(
		AbilityDefinition definition,
		Unit caster,
		IReadOnlyList<Vector3> impactCenters,
		MovementPlan move,
		List<Unit> results) {

		if (!AbilityTargetValidator.IsMovementProjectionValid(caster, move)) {
			results.Clear();
			return;
		}

		AffectedUnitQuery affectedUnitQuery = new(
			definition,
			caster.GridSystem,
			caster.UnitFaction,
			impactCenters,
			useLiveGridPosition: false,
			projectedMove: move
		);	

		CollectAffectedUnits(
			in affectedUnitQuery,
			results
		);

	}

	internal void CollectAffectedUnits(
		AbilityDefinition definition,
		GridSystem grid,
		UnitFaction casterFaction,
		IReadOnlyList<Vector3> impactCenters,
		List<Unit> results) {

		AffectedUnitQuery affectedUnitQuery = new(
			definition,
			grid,
			casterFaction,
			impactCenters,
			useLiveGridPosition: true
		);

		CollectAffectedUnits(
			in affectedUnitQuery,
			results
		);

	}

	private void CollectAffectedUnits(in AffectedUnitQuery query, List<Unit> results) {

		results.Clear();

		if (query.Definition == null)
			return;

		if (query.Grid == null || !query.Grid.HasActiveGrid)
			return;

		if (query.ImpactCenters == null || query.ImpactCenters.Count == 0)
			return;

		AbilityTargetRules rules = query.Definition.TargetRules;
		if (rules == null)
			return;

		float radius = query.Definition.ImpactRadius;
		if (!(radius > 0f) || float.IsInfinity(radius))
			return;

		bool useGridDistance = rules.RangeMode == AbilityTargetRangeMode.GridDistance;
		if (useGridDistance) {
			CollectGridImpactCenters(query.Grid, query.ImpactCenters);
			if (m_gridImpactCenters.Count == 0)
				return;
		}

		float radiusSquared = radius * radius;
		GridMap gridMap = query.Grid.GridMap;
		gridMap.CopyUnits(m_gridUnits);

		foreach (Unit unit in m_gridUnits) {
			
			if (unit == null || !unit.isActiveAndEnabled)
				continue;

			if (!unit.IsAlive || !unit.IsOnGrid)
				continue;

			if (!AbilityTargetValidator.IsRelationValid(rules.Relation, query.CasterFaction, unit))
				continue;

			if (!m_processedUnits.Add(unit))
				continue;

			bool isProjectedCaster = (
				query.ProjectedMove != null && 
				unit == query.ProjectedMove.Actor
			);

			if (useGridDistance) {

				Vector2Int position = unit.GridPosition;

				if (isProjectedCaster)
					position = query.ProjectedMove.Destination;

				else if (query.UseLiveGridPosition &&
					!AbilityTargetValidator.TryGetGroundCell(query.Grid, unit.transform.position, out position))
					continue;

				AddGridImpactHits(unit, position, radiusSquared, results);

			} else {
				
				Vector3 position = isProjectedCaster ? 
					query.ProjectedMove.DestinationPosition : unit.transform.position;
				
				AddWorldImpactHits(
					unit, 
					position, 
					query.ImpactCenters, 
					radiusSquared, 
					results
				);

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
		Unit unit, 
		Vector3 position, 
		IReadOnlyList<Vector3> impactCenters, 
		float radiusSquared, 
		List<Unit> results) {

		for (int i = 0; i < impactCenters.Count; i++) {
			Vector3 center = impactCenters[i];
			float x = position.x - center.x;
			float z = position.z - center.z;

			if (x * x + z * z <= radiusSquared)
				results.Add(unit);
		}

	}

}
