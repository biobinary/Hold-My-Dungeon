using System;
using UnityEngine;

public sealed class MovementPlanner {

	private readonly MovementQuery m_movementQuery;

	public MovementPlanner(MovementQuery movementQuery) {
		m_movementQuery = movementQuery ?? throw new ArgumentNullException(nameof(movementQuery));
	}

	public bool TryCreatePlan(
		Unit unit,
		Vector2Int destination,
		out MovementPlan plan,
		out MovementQueryResult validationResult) {

		plan = null;
		validationResult = m_movementQuery.ValidateDestination(unit, destination);

		if (validationResult != MovementQueryResult.Valid)
			return false;

		Vector3 startPosition = unit.transform.position;
		if (!m_movementQuery.GridSystem.TryGetWorldPosition(destination, out Vector3 destinationPosition)) {
			validationResult = MovementQueryResult.GridUnavailable;
			return false;
		}

		// Blueprint: retain the existing direct movement, with start/end waypoints only.
		// TODO (Pathfinding): build a route using shared traversal rules, then simplify it.
		// TODO (Cost): calculate final route/terrain cost after pathfinding exists.
		// TODO (World revision): stamp the plan when grid/occupancy revision tracking exists.

		plan = new MovementPlan(
			unit,
			unit.GridPosition,
			destination,
			startPosition,
			destinationPosition,
			m_movementQuery.GetAPCost(unit, destination)
		);

		return true;

	}

}
