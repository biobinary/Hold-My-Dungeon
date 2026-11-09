using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class MovementRangeQuery {

	private readonly GridSystem m_gridSystem;

	public MovementRangeQuery(GridSystem gridSystem) {
		m_gridSystem = gridSystem ?? throw new ArgumentNullException(nameof(gridSystem));
	}

	public void GetReachablePlans(
		Unit actor, 
		CharacterController body, 
		int apBudget,
		Dictionary<Vector2Int, MovementPlan> results) {

		if (results == null)
			return;

		results.Clear();

		if (actor == null || body == null)
			return;

		if (!actor.isActiveAndEnabled || !actor.IsAlive || actor.IsKnockdown)
			return;

		if (!m_gridSystem.HasActiveGrid || 
			!ReferenceEquals(actor.GridSystem, m_gridSystem) ||
			!actor.IsOnGrid)
			return;

		float distancePerAP = actor.MovementDistancePerAP;
		if (distancePerAP <= 0.0f)
			return;

		if (float.IsNaN(distancePerAP) || float.IsInfinity(distancePerAP))
			return;

		if (!m_gridSystem.Query.IsConfigurationSupported(actor, body))
			return;

		GridMap map = m_gridSystem.GridMap;
		Vector2Int origin = actor.GridPosition;
		
		if (!map.TryGetGridObject(origin, out GridObject source) || 
			!source.ContainsUnit(actor))
			return;

		for (int x = 0; x < map.Width; x++) {
			
			for (int z = 0; z < map.Height; z++) {

				Vector2Int destination = new Vector2Int(x, z);
				
				if (destination == origin)
					continue;

				Vector2Int offset = new Vector2Int(x, z) - origin;
				float minimumGridDistance = offset.magnitude;
				double minimumAPCost = Math.Ceiling(
					(double)minimumGridDistance / distancePerAP
				);

				if (minimumAPCost > apBudget)
					continue;

				if (!m_gridSystem.Planner.TryCreatePathPlan(
					actor, body, destination, out MovementPlan plan, out _))
					continue;

				if (plan.APCost <= apBudget)
					results.Add(destination, plan);

			}

		}

		if (!m_gridSystem.HasActiveGrid || !ReferenceEquals(map, m_gridSystem.GridMap))
			results.Clear();

	}

	private Vector3 Flat(Vector3 vector) {
		return Vector3.ProjectOnPlane(vector, Vector3.up);
	}

}
