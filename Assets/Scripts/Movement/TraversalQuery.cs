using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class TraversalQuery {

	private readonly GridSystem m_gridSystem;
	
	public GridSystem GridSystem => m_gridSystem;

	private const float Tolerance = 0.00001f;
	private readonly LayerMask m_obstacleMask;

	public TraversalQuery(GridSystem gridSystem, LayerMask obstacleMask) {
		m_gridSystem = gridSystem;
		m_obstacleMask = obstacleMask;
	}


	public bool IsConfigurationSupported(Unit actor, CharacterController body) {

		if (actor == null || body == null)
			return false;

		if (!m_gridSystem.HasActiveGrid ||
			!ReferenceEquals(actor.GridSystem, m_gridSystem))
			return false;

		if (body.transform != actor.transform ||
			!body.enabled ||
			!body.gameObject.activeInHierarchy)
			return false;

		if (!IsFinite(actor.transform.position) ||
			!IsFinite(body.center) ||
			!IsFinite(body.radius) ||
			!IsFinite(body.height))
			return false;

		return body.radius > 0f &&
			   body.height >= body.radius * 2f;

	}


	public bool CanOccupyCell(Unit actor, CharacterController body, Vector2Int cell) {

		if (!IsConfigurationSupported(actor, body) || !IsCellFree(actor, cell))
			return false;

		Vector3 position = GetCellPosition(actor, cell);
		
		return IsBodyClear(
			actor, 
			body, 
			position, 
			position
		);
	
	}

	public bool CanTraverseStep(
		Unit actor,
		CharacterController body,
		Vector2Int from,
		Vector2Int to) {

		Vector2Int delta = to - from;
		if (delta == Vector2Int.zero || Mathf.Abs(delta.x) > 1 || Mathf.Abs(delta.y) > 1)
			return false;

		if (!IsConfigurationSupported(actor, body) || 
			!IsCellFree(actor, from) ||
			!CanOccupyCell(actor, body, to))
			return false;

		if (delta.x != 0 && delta.y != 0) {
			Vector2Int sideX = from + new Vector2Int(delta.x, 0);
			Vector2Int sideZ = from + new Vector2Int(0, delta.y);
			if (!CanOccupyCell(actor, body, sideX) || !CanOccupyCell(actor, body, sideZ))
				return false;
		}

		Vector3 start = from == actor.GridPosition
			? actor.transform.position
			: GetCellPosition(actor, from);

		return CanTraverseSegment(actor, body, start, GetCellPosition(actor, to));

	}

	public bool CanTraverseSegment(
		Unit actor,
		CharacterController body,
		Vector3 start,
		Vector3 end) {

		if (!IsConfigurationSupported(actor, body))
			return false;

		if (!IsFinite(start) || !IsFinite(end))
			return false;

		return AreCrossedCellsFree(actor, start, end) && IsBodyClear(actor, body, start, end);

	}

	internal bool IsMovementPathClearWithSpawnAt(Vector2Int spawnCell) {

		MovementPlan plan = m_gridSystem.ReservedMovement;
		if (plan == null)
			return true;

		Unit actor = plan.Actor;
		CharacterController body = actor != null ? actor.UnitMotor?.Controller : null;
		if (!IsConfigurationSupported(actor, body))
			return false;

		IReadOnlyList<Vector3> waypoints = plan.Waypoints;
		for (int i = 1; i < waypoints.Count; i++) {
			Vector3 start = waypoints[i - 1];
			Vector3 end = waypoints[i];
			if (!AreCrossedCellsFree(actor, start, end, spawnCell) || !IsBodyClear(actor, body, start, end))
				return false;
		}

		return true;

	}

	internal bool CanSwapPositions(Unit first, Unit second) {

		CharacterController firstBody = first.UnitMotor.Controller;
		CharacterController secondBody = second.UnitMotor.Controller;
		if (!IsConfigurationSupported(first, firstBody) || !IsConfigurationSupported(second, secondBody))
			return false;

		Vector3 firstDestination = second.transform.position;
		Vector3 secondDestination = first.transform.position;

		if (SwapBodiesOverlap(firstBody, firstDestination, secondBody, secondDestination))
			return false;

		Physics.SyncTransforms();

		return IsBodyClear(first, firstBody, firstDestination, firstDestination, second) &&
			IsBodyClear(second, secondBody, secondDestination, secondDestination, first);

	}

	private static bool SwapBodiesOverlap(
		CharacterController first,
		Vector3 firstDestination,
		CharacterController second,
		Vector3 secondDestination) {

		GetBodyCapsule(
			first, 
			firstDestination, 
			out Vector3 firstBottom, 
			out Vector3 firstTop
		);
		
		GetBodyCapsule(
			second, 
			secondDestination, 
			out Vector3 secondBottom, 
			out Vector3 secondTop
		);

		Vector3 gap = firstBottom - secondBottom;
		gap.y = Mathf.Max(0f, Mathf.Max(firstBottom.y - secondTop.y, secondBottom.y - firstTop.y));
		float combinedRadius = first.radius + second.radius;
		
		return gap.sqrMagnitude < combinedRadius * combinedRadius;

	}

	private Vector3 GetCellPosition(Unit actor, Vector2Int cell) {
		Vector3 position = m_gridSystem.GridMap.GridToWorld(cell.x, cell.y);
		position.y = actor.transform.position.y;
		return position;
	}

	private bool IsCellFree(Unit actor, Vector2Int cell) {
		return m_gridSystem.IsCellAvailableTo(cell, actor);
	}

	private bool IsBodyClear(
		Unit actor,
		CharacterController body,
		Vector3 start,
		Vector3 end,
		Unit departingUnit = null) {

		GetBodyCapsule(body, start, out Vector3 bottom, out Vector3 top);
		Vector3 offset = end - start;

		foreach (Collider collider in Physics.OverlapCapsule(
			bottom, top, body.radius, m_obstacleMask, QueryTriggerInteraction.Ignore)) {
			
			if (IsBlockingCollider(actor, collider, departingUnit))
				return false;

		}

		float distance = offset.magnitude;
		if (distance == 0f)
			return true;

		foreach (Collider collider in Physics.OverlapCapsule(
			bottom + offset, top + offset, body.radius, m_obstacleMask,
			QueryTriggerInteraction.Ignore)) {
			
			if (IsBlockingCollider(actor, collider, departingUnit))
				return false;

		}

		foreach (RaycastHit hit in Physics.CapsuleCastAll(
			bottom, top, body.radius, offset / distance, distance,
			m_obstacleMask, QueryTriggerInteraction.Ignore)) {
			
			if (IsBlockingCollider(actor, hit.collider, departingUnit))
				return false;
		
		}

		return true;

	}

	private static void GetBodyCapsule(
		CharacterController body, Vector3 position, out Vector3 bottom, out Vector3 top) {

		Vector3 center = position + body.transform.TransformVector(body.center);
		Vector3 halfSegment = Vector3.up * (body.height * 0.5f - body.radius);
		bottom = center - halfSegment;
		top = center + halfSegment;

	}

	private bool IsBlockingCollider(Unit actor, Collider collider, Unit departingUnit) {
		
		if (collider == null || 
			collider.isTrigger || 
			collider.transform.IsChildOf(actor.transform))
			return false;

		return departingUnit == null || !collider.transform.IsChildOf(departingUnit.transform);

	}

	private bool AreCrossedCellsFree(Unit actor, Vector3 start, Vector3 end, Vector2Int? blockedCell = null) {
		
		GridMap map = m_gridSystem.GridMap;
		
		Vector2Int a = map.WorldToGrid(start);
		Vector2Int b = map.WorldToGrid(end);
		Vector2Int direction = b - a;

		Vector2Int cell = a;
		Vector2Int destination = b;

		int stepX = Math.Sign(direction.x);
		int stepZ = Math.Sign(direction.y);
		
		float deltaX = stepX == 0 ? float.PositiveInfinity : Mathf.Abs(1f / direction.x);
		float deltaZ = stepZ == 0 ? float.PositiveInfinity : Mathf.Abs(1f / direction.y);
		
		float nextX = stepX == 0 ? float.PositiveInfinity
			: ((stepX > 0 ? cell.x + 1f : cell.x) - a.x) / direction.x;
		float nextZ = stepZ == 0 ? float.PositiveInfinity
			: ((stepZ > 0 ? cell.y + 1f : cell.y) - a.y) / direction.y;

		int remainingSteps = map.Width + map.Height + 2;
		
		while (remainingSteps-- > 0) {

			if (cell == blockedCell || !IsCellFree(actor, cell))
				return false;

			if (cell == destination)
				return true;

			if (Mathf.Abs(nextX - nextZ) <= Tolerance) {
			
				Vector2Int sideX = cell + new Vector2Int(stepX, 0);
				Vector2Int sideZ = cell + new Vector2Int(0, stepZ);
				if (sideX == blockedCell || sideZ == blockedCell ||
					!IsCellFree(actor, sideX) || !IsCellFree(actor, sideZ))
					return false;

				cell += new Vector2Int(stepX, stepZ);
				nextX += deltaX;
				nextZ += deltaZ;
			
			} else if (nextX < nextZ) {
				cell.x += stepX;
				nextX += deltaX;
			
			} else {
				cell.y += stepZ;
				nextZ += deltaZ;
			
			}

		}

		return false;
	
	}

	private static bool IsFinite(Vector3 value) {
		return IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);
	}

	private static bool IsFinite(float value) {
		return !float.IsNaN(value) && !float.IsInfinity(value);
	}

}
