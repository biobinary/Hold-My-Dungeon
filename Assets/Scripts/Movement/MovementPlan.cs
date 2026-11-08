using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class MovementPlan {

	public Unit Actor { get; }
	public GridMap Map { get; }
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
		Map = actor != null ? actor.GridSystem?.GridMap : null;
		Origin = origin;
		Destination = destination;
		APCost = apCost;
		m_waypoints = Array.AsReadOnly(new[] { startPosition, destinationPosition });

		GridDistance = Vector2Int.Distance(origin, destination);
		Vector3 offset = destinationPosition - startPosition;
		offset.y = 0.0f;
		WorldDistance = offset.magnitude;

	}

	internal MovementPlan(
		Unit actor,
		GridMap map,
		Vector2Int origin,
		Vector2Int destination,
		IReadOnlyList<Vector3> waypoints,
		float gridDistance,
		float worldDistance,
		int apCost) {

		if (actor == null)
			throw new ArgumentNullException(nameof(actor));
		
		if (map == null)
			throw new ArgumentNullException(nameof(map));
		
		if (waypoints == null)
			throw new ArgumentNullException(nameof(waypoints));
		
		if (waypoints.Count < 2)
			throw new ArgumentException("A movement plan requires a start and destination.", nameof(waypoints));
		
		if (gridDistance < 0.0f || float.IsNaN(gridDistance) || float.IsInfinity(gridDistance))
			throw new ArgumentOutOfRangeException(nameof(gridDistance));
		
		if (worldDistance < 0.0f || float.IsNaN(worldDistance) || float.IsInfinity(worldDistance))
			throw new ArgumentOutOfRangeException(nameof(worldDistance));
		
		if (apCost < 0)
			throw new ArgumentOutOfRangeException(nameof(apCost));

		Vector3[] snapshot = new Vector3[waypoints.Count];
		for (int i = 0; i < snapshot.Length; i++)
			snapshot[i] = waypoints[i];

		Actor = actor;
		Map = map;
		Origin = origin;
		Destination = destination;
		GridDistance = gridDistance;
		WorldDistance = worldDistance;
		APCost = apCost;
		m_waypoints = Array.AsReadOnly(snapshot);

	}

}
