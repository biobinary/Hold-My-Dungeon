using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class MovementPlanner {

	private readonly GridPathfinder m_pathfinder;
	private readonly TraversalQuery m_traversalQuery;

	public MovementPlanner(TraversalQuery query, GridPathfinder pathfinder) {
		m_traversalQuery = query;
		m_pathfinder = pathfinder;
	}

	public bool TryCreatePathPlan( 
		Unit actor,
		CharacterController body,
		Vector2Int destination,
		out MovementPlan plan,
		out TraversalQueryResult validationResult) {

		plan = null;
		validationResult = TraversalQueryResult.InvalidUnit;

		if (actor == null || body == null)
			return false;

		if (!actor.isActiveAndEnabled || !actor.IsAlive || actor.IsKnockdown)
			return false;

		GridSystem grid = m_traversalQuery.GridSystem;
		if (!grid.HasActiveGrid) {
			validationResult = TraversalQueryResult.GridUnavailable;
			return false;
		}

		GridMap map = grid.GridMap;
		Vector2Int origin = actor.GridPosition;
		if (!actor.IsOnGrid || 
			!ReferenceEquals(actor.GridSystem, grid) ||
			!map.TryGetGridObject(origin, out GridObject source) || 
			!source.ContainsUnit(actor)) {
			validationResult = TraversalQueryResult.UnitNotOnGrid;
			return false;
		}

		if (!m_traversalQuery.IsConfigurationSupported(actor, body) ||
			float.IsNaN(actor.MovementDistancePerAP) || 
			float.IsInfinity(actor.MovementDistancePerAP)) {
			validationResult = TraversalQueryResult.UnsupportedConfiguration;
			return false;
		}

		if (!map.TryGetGridObject(destination, out GridObject target)) {
			validationResult = TraversalQueryResult.OutsideGrid;
			return false;
		}

		if (destination == origin) {
			validationResult = TraversalQueryResult.SameGridObject;
			return false;
		}

		if (target.HasOtherUnit(actor)) {
			validationResult = TraversalQueryResult.Occupied;
			return false;
		}

		Vector3 startPosition = actor.transform.position;
		Vector3 destinationPosition = map.GridToWorld(destination.x, destination.y);
		destinationPosition.y = startPosition.y;

		if (!m_traversalQuery.CanOccupyCell(actor, body, destination) ||
			!m_traversalQuery.CanTraverseSegment(actor, body, startPosition, startPosition)) {
			validationResult = TraversalQueryResult.Blocked;
			return false;
		}

		List<Vector3> rawWaypoints = new List<Vector3> { startPosition };

		if (m_traversalQuery.CanTraverseSegment(actor, body, startPosition, destinationPosition)) {
			rawWaypoints.Add(destinationPosition);

		} else {

			List<Vector2Int> cells = new List<Vector2Int>();
			
			if (!m_pathfinder.TryFindPath(actor, body, destination, cells)) {
				validationResult = TraversalQueryResult.NoPath;
				return false;
			}

			for (int i = 1; i < cells.Count; i++) {
				Vector3 point = map.GridToWorld(cells[i].x, cells[i].y);
				point.y = startPosition.y;
				rawWaypoints.Add(point);
			}

		}

		if (rawWaypoints.Count < 2) {
			validationResult = TraversalQueryResult.NoPath;
			return false;
		}

		for (int i = 1; i < rawWaypoints.Count; i++) {
			if (!m_traversalQuery.CanTraverseSegment(actor, body, rawWaypoints[i - 1], rawWaypoints[i])) {
				validationResult = TraversalQueryResult.NoPath;
				return false;
			}
		}

		List<Vector3> waypoints = SimplifyPath(actor, body, m_traversalQuery, rawWaypoints);
		float gridDistance = 0.0f;
		float worldDistance = 0.0f;
		
		for (int i = 1; i < waypoints.Count; i++) {
			
			Vector2Int a = map.WorldToGrid(waypoints[i]);
			Vector2Int b = map.WorldToGrid(waypoints[i - 1]);
			Vector2Int gridOffset = a - b;
			gridDistance += gridOffset.magnitude;

			Vector3 worldOffset = waypoints[i] - waypoints[i - 1];
			worldOffset.y = 0.0f;
			worldDistance += worldOffset.magnitude;

		}
		
		double apCost = Math.Ceiling(
			(double)gridDistance / actor.MovementDistancePerAP
		);
		
		if (double.IsNaN(apCost) || double.IsInfinity(apCost) || apCost > int.MaxValue) {
			validationResult = TraversalQueryResult.UnsupportedConfiguration;
			return false;
		}

		if (!grid.HasActiveGrid || !ReferenceEquals(map, grid.GridMap)) {
			validationResult = TraversalQueryResult.GridUnavailable;
			return false;
		}

		plan = new MovementPlan(
			actor, 
			map, 
			origin, 
			destination, 
			waypoints,
			gridDistance, 
			worldDistance, 
			(int)apCost
		);
		
		validationResult = TraversalQueryResult.Valid;
		
		return true;

	}

	private static List<Vector3> SimplifyPath(
		Unit actor,
		CharacterController body,
		TraversalQuery traversal,
		IReadOnlyList<Vector3> source) {

		List<Vector3> result = new List<Vector3>(source.Count) { source[0] };
		int anchor = 0;

		while (anchor < source.Count - 1) {
			
			int next = anchor + 1;
			
			for (int candidate = source.Count - 1; candidate > anchor + 1; candidate--) {
			
				if (traversal.CanTraverseSegment(actor, body, source[anchor], source[candidate])) {
					next = candidate;
					break;
				
				}

			}

			result.Add(source[next]);
			anchor = next;
		}

		return result;

	}

}
