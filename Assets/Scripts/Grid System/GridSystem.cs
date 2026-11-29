using System;
using UnityEngine;
using Sisus.Init;

[Service]
public sealed class GridSystem {

	private readonly TraversalQuery m_query = null;
	private readonly MovementPlanner m_planner = null;
	private readonly GridPathfinder m_pathfinder = null;
	private GridMap m_activeGridMap = null;
	private MovementPlan m_reservedMovement;

    public GridMap GridMap => m_activeGridMap;
	public MovementPlanner Planner => m_planner;
	public TraversalQuery Query => m_query;
	public long OccupancyRevision { get; private set; }

	public bool HasActiveGrid => m_activeGridMap != null && m_activeGridMap.IsInitialized;
	internal MovementPlan ReservedMovement => HasActiveGrid ? m_reservedMovement : null;

	private readonly LayerMask m_obstacleMask;

	public GridSystem() {

		m_obstacleMask = LayerMask.GetMask(
			"Default",
			"Unit_Motor",
			"Obstacles"
		);

		m_query = new TraversalQuery(this, m_obstacleMask);
		m_pathfinder = new GridPathfinder(m_query);
		m_planner = new MovementPlanner(m_query, m_pathfinder);

	}

    public GridMap RegisterNewGridMap(Transform owner, GridMapDefinition gridMapData) {

		if (gridMapData == null)
			throw new ArgumentNullException(nameof(gridMapData));

		GridMap newGridMap = new GridMap(
			owner,
			gridMapData.Width,
			gridMapData.Height,
			gridMapData.CellSize,
			gridMapData.GridDebugPreview
		);

		newGridMap.Initialize();

		ClearGridMap();
		m_activeGridMap = newGridMap;
		return newGridMap;

    }

	public void ClearGridMap() {
		if (m_reservedMovement != null)
			ReleaseMovementReservation(m_reservedMovement);

		m_activeGridMap?.ClearDebugPreview();
		m_activeGridMap = null;
	}

	public bool ClearGridMap(GridMap expectedGridMap) {

		if (expectedGridMap == null || !ReferenceEquals(m_activeGridMap, expectedGridMap))
			return false;

		ClearGridMap();
		return true;

	}

	internal bool TryReserveMovement(MovementPlan plan) {

		if (plan == null || m_reservedMovement != null || !HasActiveGrid)
			return false;

		if (!ReferenceEquals(plan.Map, m_activeGridMap) || plan.Origin == plan.Destination)
			return false;

		Unit actor = plan.Actor;
		if (actor == null || !actor.IsOnGrid || !ReferenceEquals(actor.GridSystem, this))
			return false;

		if (actor.GridPosition != plan.Origin ||
			!TryGetGridObject(plan.Origin, out GridObject origin) || !origin.ContainsUnit(actor))
			return false;

		if (!IsCellAvailableTo(plan.Destination, actor))
			return false;

		m_reservedMovement = plan;
		OccupancyRevision++;
		return true;

	}

	internal bool OwnsMovementReservation(MovementPlan plan) =>
		plan != null && ReferenceEquals(ReservedMovement, plan);

	internal void ReleaseMovementReservation(MovementPlan plan) {

		if (plan == null || !ReferenceEquals(m_reservedMovement, plan))
			return;

		m_reservedMovement = null;
		OccupancyRevision++;

	}

	internal bool IsCellAvailableTo(Vector2Int position, Unit unit) =>
		TryGetGridObject(position, out GridObject cell) && IsCellAvailableTo(cell, unit);

	private bool IsCellAvailableTo(GridObject cell, Unit unit) {

		MovementPlan reservation = ReservedMovement;
		if (reservation != null && reservation.Destination == cell.gridPosition &&
			!ReferenceEquals(reservation.Actor, unit))
			return false;

		return !cell.HasBlocker && !cell.HasOtherUnit(unit);

	}

	internal bool TryBlockCell(GridObject cell, Component owner) {

		if (cell == null || !TryGetGridObject(cell.gridPosition, out GridObject activeCell))
			return false;

		if (!ReferenceEquals(cell, activeCell) || !IsCellAvailableTo(cell, null))
			return false;

		if (!m_query.IsMovementPathClearWithSpawnAt(cell.gridPosition))
			return false;

		if (!cell.TryBlock(owner))
			return false;

		OccupancyRevision++;
		return true;

	}

	internal void ReleaseCellBlock(GridObject cell, Component owner) {

		if (cell == null || !cell.TryUnblock(owner))
			return;

		if (ReferenceEquals(cell.gridSystem, m_activeGridMap))
			OccupancyRevision++;

	}

	public bool TryAddUnitAtGridPosition(Vector2Int position, Unit unit) {

		if (!TryGetGridObject(position, out GridObject gridObject) ||
			!IsCellAvailableTo(gridObject, unit))
			return false;

		if (!gridObject.AddUnit(unit))
			return false;

		OccupancyRevision++;
		return true;

	}

	public bool TryRemoveUnitAtGridPosition(Vector2Int position, Unit unit) {

		if (!TryGetGridObject(position, out GridObject gridObject))
			return false;

		if (gridObject == null)
			return false;

		if (!gridObject.RemoveUnit(unit))
			return false;

		OccupancyRevision++;
		return true;

	}

	public bool TryUnitMovedGridPosition(Unit unit, Vector2Int from, Vector2Int to) {

		if (unit == null ||
			!TryGetGridObject(from, out GridObject source) ||
			!TryGetGridObject(to, out GridObject destination))
			return false;

		if (from == to)
			return source.ContainsUnit(unit);

		if (!IsCellAvailableTo(destination, unit) || !GridObject.TryMoveOccupant(source, destination, unit))
			return false;

		unit.SetRegisteredGridPosition(to);
		OccupancyRevision++;

		try {
			source.NotifyUnitsChanged();

		} finally {
			destination.NotifyUnitsChanged();

		}

		return true;

	}

	internal bool TryRelocateUnit(Unit unit, Vector2Int destination) {

		if (!CanDisplaceUnit(unit))
			return false;

		Vector2Int source = unit.GridPosition;
		if (source == destination || !IsCellAvailableTo(destination, unit))
			return false;

		if (!TryGetGridObject(source, out GridObject sourceCell) || !sourceCell.ContainsUnit(unit))
			return false;

		Vector3 originalPosition = unit.transform.position;
		if (m_activeGridMap.WorldToGrid(originalPosition) != source)
			return false;

		Vector3 destinationPosition = m_activeGridMap.GridToWorld(destination.x, destination.y);
		destinationPosition.y = originalPosition.y;
		if (m_activeGridMap.WorldToGrid(destinationPosition) != destination)
			return false;

		UnitMotor motor = unit.UnitMotor;
		Physics.SyncTransforms();
		if (!m_query.CanOccupyCell(unit, motor.Controller, destination))
			return false;

		if (!m_query.IsMovementPathClearWithSpawnAt(destination))
			return false;

		motor.Teleport(destinationPosition);
		Physics.SyncTransforms();

		if (TryUnitMovedGridPosition(unit, source, destination))
			return true;

		motor.Teleport(originalPosition);
		Physics.SyncTransforms();
		return false;

	}

	internal bool TrySwapUnitPositions(Unit first, Unit second) {

		if (first == second || !CanDisplaceUnit(first) || !CanDisplaceUnit(second))
			return false;

		if (!TryGetGridObject(first.GridPosition, out GridObject firstCell) ||
			!TryGetGridObject(second.GridPosition, out GridObject secondCell) ||
			firstCell == secondCell)
			return false;

		if (!m_query.CanSwapPositions(first, second))
			return false;

		if (m_activeGridMap.WorldToGrid(first.transform.position) != first.GridPosition ||
			m_activeGridMap.WorldToGrid(second.transform.position) != second.GridPosition)
			return false;

		if (!GridObject.TrySwapOccupants(firstCell, first, secondCell, second))
			return false;

		UnitMotor.SwapPositions(first.UnitMotor, second.UnitMotor);

		first.SetRegisteredGridPosition(secondCell.gridPosition);
		second.SetRegisteredGridPosition(firstCell.gridPosition);

		OccupancyRevision++;

		Physics.SyncTransforms();

		try {
			firstCell.NotifyUnitsChanged();

		} finally {
			secondCell.NotifyUnitsChanged();

		}

		return true;

	}

	private bool CanDisplaceUnit(Unit unit) {

		if (unit == null || !unit.isActiveAndEnabled || !unit.IsAlive || unit.IsKnockdown)
			return false;

		if (!unit.IsOnGrid || !ReferenceEquals(unit.GridSystem, this))
			return false;

		if (ReferenceEquals(ReservedMovement?.Actor, unit))
			return false;

		UnitMotor motor = unit.UnitMotor;
		return motor != null && motor.isActiveAndEnabled && !motor.IsFollowingPath;

	}

	public int GetWidth() {

		if (!HasActiveGrid)
			return 0;

		return m_activeGridMap.Width;

	}

	public int GetHeight() {

		if (!HasActiveGrid)
			return 0;

		return m_activeGridMap.Height;

	}

	public int GetCellSize() {

		if (!HasActiveGrid)
			return 0;

		return m_activeGridMap.CellSize;

	}

	public bool TryGetGridObject(Vector2Int position, out GridObject gridObject) {
		gridObject = null;
		return HasActiveGrid && m_activeGridMap.TryGetGridObject(position, out gridObject);
	}

	public bool TryGetWorldPosition(Vector2Int position, out Vector3 worldPosition) {

		worldPosition = default;

		if (!IsValidGridPosition(position))
			return false;

		worldPosition = m_activeGridMap.GridToWorld(position.x, position.y);
		return true;

	}

	public bool TryGetGridPosition(Vector3 worldPosition, out Vector2Int gridPosition) {

		gridPosition = default;

		if (!HasActiveGrid)
			return false;

		gridPosition = m_activeGridMap.WorldToGrid(worldPosition);
		return true;

	}

	public bool IsValidGridPosition(Vector2Int position) =>
		HasActiveGrid && m_activeGridMap.IsValidGridPosition(position);

	public void ShowDebugPreview() {

		if (!HasActiveGrid)
			return;

		m_activeGridMap.ShowDebugPreview();

	}

	public void HideDebugPreview() {

		if (!HasActiveGrid)
			return;

		m_activeGridMap.HideDebugPreview();

	}

}
