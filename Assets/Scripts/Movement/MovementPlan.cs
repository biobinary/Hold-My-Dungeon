using System;
using System.Collections.Generic;
using UnityEngine;

// Immutable snapshot of a direct move. Traversal/obstacle safety is not checked yet.
public sealed class MovementPlan {

	public Unit Actor { get; }
	public Vector2Int Origin { get; }
	public Vector2Int Destination { get; }
	public Vector3 StartPosition => m_waypoints[0];
	public Vector3 DestinationPosition => m_waypoints[m_waypoints.Count - 1];
	public IReadOnlyList<Vector3> Waypoints => m_waypoints;
	public int APCost { get; }

	public float GridDistance { get; }
	public float WorldDistance { get; }

	private readonly IReadOnlyList<Vector3> m_waypoints;

	internal MovementPlan(
		Unit actor,
		Vector2Int origin,
		Vector2Int destination,
		Vector3 startPosition,
		Vector3 destinationPosition,
		int apCost) {

		if (apCost < 0)
			throw new ArgumentOutOfRangeException(nameof(apCost));

		Actor = actor;
		Origin = origin;
		Destination = destination;
		APCost = apCost;
		m_waypoints = Array.AsReadOnly(new[] { startPosition, destinationPosition });

		GridDistance = Vector2Int.Distance(origin, destination);
		Vector3 offset = destinationPosition - startPosition;
		offset.y = 0.0f;
		WorldDistance = offset.magnitude;

		// TODO: add final path cost and world revision when their systems exist.

	}

}
