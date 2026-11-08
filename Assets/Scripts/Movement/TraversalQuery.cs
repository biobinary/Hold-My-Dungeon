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

	private Vector3 GetCellPosition(Unit actor, Vector2Int cell) {
		Vector3 position = m_gridSystem.GridMap.GridToWorld(cell.x, cell.y);
		position.y = actor.transform.position.y;
		return position;
	}

	private bool IsCellFree(Unit actor, Vector2Int cell) {
		return m_gridSystem.TryGetGridObject(cell, out GridObject gridObject) &&
			!gridObject.HasOtherUnit(actor);
	}

	private bool IsBodyClear(
		Unit actor,
		CharacterController body,
		Vector3 start,
		Vector3 end) {

		Vector3 center = start + body.transform.TransformVector(body.center);
		float halfSegment = body.height * 0.5f - body.radius;
		Vector3 bottom = center - Vector3.up * halfSegment;
		Vector3 top = center + Vector3.up * halfSegment;
		Vector3 offset = end - start;

		foreach (Collider collider in Physics.OverlapCapsule(
			bottom, top, body.radius, m_obstacleMask, QueryTriggerInteraction.Ignore)) {
			
			if (IsBlockingCollider(actor, collider))
				return false;

		}

		float distance = offset.magnitude;
		if (distance == 0f)
			return true;

		foreach (Collider collider in Physics.OverlapCapsule(
			bottom + offset, top + offset, body.radius, m_obstacleMask,
			QueryTriggerInteraction.Ignore)) {
			
			if (IsBlockingCollider(actor, collider))
				return false;

		}

		foreach (RaycastHit hit in Physics.CapsuleCastAll(
			bottom, top, body.radius, offset / distance, distance,
			m_obstacleMask, QueryTriggerInteraction.Ignore)) {
			
			if (IsBlockingCollider(actor, hit.collider))
				return false;
		
		}

		return true;

	}

	private bool IsBlockingCollider(Unit actor, Collider collider) {
		
		if (collider == null || 
			collider.isTrigger || 
			collider.transform.IsChildOf(actor.transform))
			return false;

		return true;

	}

	private bool AreCrossedCellsFree(Unit actor, Vector3 start, Vector3 end) {
		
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

			if (!IsCellFree(actor, cell))
				return false;

			if (cell == destination)
				return true;

			if (Mathf.Abs(nextX - nextZ) <= Tolerance) {
			
				if (!IsCellFree(actor, cell + new Vector2Int(stepX, 0)) ||
					!IsCellFree(actor, cell + new Vector2Int(0, stepZ)))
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
