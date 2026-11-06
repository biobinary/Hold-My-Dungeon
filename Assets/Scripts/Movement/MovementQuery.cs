using System;
using System.Collections.Generic;
using UnityEngine;

// Read-only movement queries. Never start movement or spend resources here.
public sealed class MovementQuery {

	public GridSystem GridSystem { get; }

	public MovementQuery(GridSystem gridSystem) {
		GridSystem = gridSystem ?? throw new ArgumentNullException(nameof(gridSystem));
	}

	public MovementQueryResult ValidateDestination(Unit unit, Vector2Int destination) {

		if (unit == null || !unit.isActiveAndEnabled || !unit.IsAlive || unit.IsKnockdown)
			return MovementQueryResult.InvalidUnit;

		if (!GridSystem.HasActiveGrid)
			return MovementQueryResult.GridUnavailable;

		Vector2Int origin = unit.GridPosition;
		if (!unit.IsOnGrid || !ReferenceEquals(unit.GridSystem, GridSystem) ||
			!GridSystem.TryGetGridObject(origin, out GridObject source) || !source.ContainsUnit(unit))
			return MovementQueryResult.UnitNotOnGrid;

		if (!GridSystem.TryGetGridObject(destination, out GridObject gridObject))
			return MovementQueryResult.OutsideGrid;

		if (destination == origin)
			return MovementQueryResult.SameGridObject;

		if (gridObject.HasOtherUnit(unit))
			return MovementQueryResult.Occupied;

		int apCost = GetAPCost(unit, destination);
		if (!unit.ActionPoints.CanSpend(apCost))
			return MovementQueryResult.OutOfRange;

		// TODO (Turns): reject units that cannot act once turn ownership exists.
		// TODO (Traversal): add shared terrain/clearance queries when map rules exist.

		return MovementQueryResult.Valid;

	}

	public int GetAPCost(Unit unit, Vector2Int destination) {

		if (unit == null)
			throw new ArgumentNullException(nameof(unit));

		float distance = Vector2Int.Distance(unit.GridPosition, destination);
		return Mathf.CeilToInt(distance / unit.MovementDistancePerAP);

	}

	public void GetReachableCells(Unit unit, List<Vector2Int> results) {

		if (results == null)
			throw new ArgumentNullException(nameof(results));

		results.Clear();

		if (unit == null || !unit.isActiveAndEnabled || !unit.IsAlive ||
			unit.IsKnockdown || !unit.IsOnGrid)
			return;

		if (!GridSystem.HasActiveGrid || !ReferenceEquals(unit.GridSystem, GridSystem))
			return;

		if (unit.ActionPoints == null || unit.ActionPoints.Current <= 0)
			return;

		int width = GridSystem.GetWidth();
		int height = GridSystem.GetHeight();

		for (int x = 0; x < width; x++) {
			
			for (int z = 0; z < height; z++) {
				
				Vector2Int destination = new Vector2Int(x, z);
				if (ValidateDestination(unit, destination) == MovementQueryResult.Valid)
					results.Add(destination);

			}

		}

	}

}
