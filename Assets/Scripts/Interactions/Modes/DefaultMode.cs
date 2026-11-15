using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class DefaultMode : IInteractionMode {

	private readonly GridSystem m_gridSystem;
	private readonly UnitSelectionController m_selectionController;
	private readonly CombatManager m_combatManager;
	private readonly ActionExecutor m_actionExecutor;
	private readonly TargetingPreviewPresenter m_targetingPreviewPresenter;
	private readonly MovementRangeQuery m_rangeQuery;
	private readonly Action<Unit> m_requestInspect;
	
	private readonly List<Vector2Int> m_reachableCells = new();
	private readonly Dictionary<Vector2Int, MovementPlan> m_reachablePlans = new();
	private readonly List<Unit> m_hoveredCellUnits = new();

	private bool m_isActive;
	private bool m_hasRangeCache;
	private long m_unitGridIndicatorId = -1;
	
	private Unit m_cachedActor;
	private GridMap m_cachedMap;
	private Vector3 m_cachedPosition;
	private Vector2Int m_cachedGridPosition;
	private float m_cachedDistancePerAP;
	private int m_cachedAPBudget;
	private long m_cachedOccupancyRevision;

	public int ExpectedActionPointCost { get; private set; } = 0;

	public DefaultMode(
		GridSystem gridSystem,
		UnitSelectionController selection,
		CombatManager combatManager,
		ActionExecutor actionExecutor,
		TargetingPreviewPresenter previewPresenter,
		Action<Unit> requestInspect) {
		
		m_gridSystem = gridSystem;
		m_selectionController = selection;
		m_combatManager = combatManager;
		m_actionExecutor = actionExecutor;
		m_targetingPreviewPresenter = previewPresenter;
		m_rangeQuery = new MovementRangeQuery(gridSystem);
		m_requestInspect = requestInspect;
	
	}

	public void OnEnter() {
		m_isActive = true;
		ExpectedActionPointCost = 0;
		RefreshMovementArea();
	}

	public void Tick(WorldTarget target) {

		if (!m_isActive)
			return;

		RefreshMovementArea();
		UpdateHover(target);

	}

	public void OnLeftClicked(WorldTarget target) {

		if (!m_isActive || !target.HasHit || target.Object == null)
			return;

		Unit selectedUnit = m_selectionController.SelectedUnit;
		Unit targetUnit = target.Object.GetComponentInParent<Unit>();

		if (targetUnit != null) {

			if (!targetUnit.isActiveAndEnabled || !targetUnit.IsAlive)
				return;

			if (targetUnit != selectedUnit) {

				if (targetUnit.UnitFaction == UnitFaction.Player)
					m_selectionController.Select(targetUnit);

				RefreshMovementArea();
				return;

			}

		}

		TryMoveToTarget(target);

	}

	public void OnRightClicked(WorldTarget target) {

		if (!m_isActive || !target.HasHit || target.Object == null)
			return;

		if (!m_gridSystem.TryGetGridPosition(target.Position, out Vector2Int hoveredCell))
			return;

		Unit targetUnit = target.Object.GetComponentInParent<Unit>();
		Unit hoveredUnit = ResolveHoveredUnit(target, targetUnit, hoveredCell);
		
		if (hoveredUnit != null)
			m_requestInspect?.Invoke(hoveredUnit);

	}

	public void OnExit() {
		m_isActive = false;
		ClearMovementArea();
		ClearUnitGridHover();
	}

	private void TryMoveToTarget(WorldTarget target) {

		RefreshMovementArea();
		
		if (!m_isActive || !m_hasRangeCache)
			return;

		if (!m_gridSystem.TryGetGridPosition(target.Position, out Vector2Int destination) ||
			!m_reachablePlans.TryGetValue(destination, out MovementPlan previewPlan)) {
			ClearMovementHover();
			return;
		}

		Unit actor = m_cachedActor;
		MoveAction action = new MoveAction(
			m_gridSystem,
			actor,
			target.Position
		);

		bool actionStarted = m_actionExecutor.TryExecute(action);

		if (!m_isActive)
			return;

		if (!actionStarted) {
			Debug.Log("Cannot execute action.");
			ClearMovementArea();
		}

		RefreshMovementArea();
		UpdateHover(target);

	}

	private void UpdateHover(WorldTarget target) {

		if (!target.HasHit || target.Object == null ||
			!m_gridSystem.TryGetGridPosition(target.Position, out Vector2Int hoveredCell)) {
			ClearMovementHover();
			ClearUnitGridHover();
			return;
		}

		Unit targetUnit = target.Object.GetComponentInParent<Unit>();
		MovementPlan previewPlan = UpdateMovementHover(targetUnit, hoveredCell);
		Unit hoveredUnit = ResolveHoveredUnit(target, targetUnit, hoveredCell);
		
		UpdateUnitGridHover(hoveredUnit, previewPlan);

	}

	private MovementPlan UpdateMovementHover(Unit targetUnit, Vector2Int destination) {

		bool canPreview = m_hasRangeCache && (targetUnit == null || targetUnit == m_cachedActor);
		if (!canPreview || !m_reachablePlans.TryGetValue(destination, out MovementPlan plan)) {
			ClearMovementHover();
			return null;
		}

		ExpectedActionPointCost = m_combatManager.IsInCombat ? plan.APCost : 0;
		m_targetingPreviewPresenter.SetHoveredCell(destination);
		m_targetingPreviewPresenter.ShowPathNavigation(plan.Waypoints);
		
		return plan;

	}

	private void ClearMovementHover() {
		ExpectedActionPointCost = 0;
		m_targetingPreviewPresenter?.SetHoveredCell(null);
		m_targetingPreviewPresenter?.ShowPathNavigation(null);
	}

	private Unit ResolveHoveredUnit(WorldTarget target, Unit targetUnit, Vector2Int hoveredCell) {

		if (targetUnit != null)
			return CanShowUnitGridIndicator(targetUnit) ? targetUnit : null;

		if (target.Collider == null)
			return null;

		if (!m_gridSystem.TryGetGridObject(hoveredCell, out GridObject cell))
			return null;

		cell.AppendUnitsTo(m_hoveredCellUnits);
		Unit hoveredUnit = null;

		foreach (Unit unit in m_hoveredCellUnits) {
			
			if (!CanShowUnitGridIndicator(unit))
				continue;

			hoveredUnit = unit;
			break;
		
		}

		m_hoveredCellUnits.Clear();
		return hoveredUnit;

	}

	private bool CanShowUnitGridIndicator(Unit unit) {

		if (unit == null || !unit.isActiveAndEnabled || !unit.IsAlive)
			return false;

		return unit.IsOnGrid && ReferenceEquals(unit.GridSystem, m_gridSystem);

	}

	private void UpdateUnitGridHover(Unit unit, MovementPlan previewPlan) {

		if (unit == null || m_targetingPreviewPresenter == null) {
			ClearUnitGridHover();
			return;
		}

		Vector2Int gridPosition = unit.GridPosition;
		if (previewPlan != null && PathTouchesCell(previewPlan, gridPosition)) {
			ClearUnitGridHover();
			return;
		}

		UnitFaction faction = unit.UnitFaction;
		if (m_unitGridIndicatorId >= 0 &&
			m_targetingPreviewPresenter.UpdateUnitGridIndicator(
					m_unitGridIndicatorId, 
					gridPosition, 
					faction
				)
			)
			return;

		m_targetingPreviewPresenter.TryShowUnitGridIndicator(
			gridPosition, 
			faction, 
			out m_unitGridIndicatorId
		);

	}

	private void ClearUnitGridHover() {

		if (m_unitGridIndicatorId < 0)
			return;

		if (m_targetingPreviewPresenter != null)
			m_targetingPreviewPresenter.HideUnitGridIndicator(m_unitGridIndicatorId);

		m_unitGridIndicatorId = -1;

	}

	private static bool PathTouchesCell(MovementPlan plan, Vector2Int cell) {

		GridMap map = plan.Map;
		IReadOnlyList<Vector3> waypoints = plan.Waypoints;
		Vector2 start = map.WorldToGridCoordinates(waypoints[0]);

		for (int i = 1; i < waypoints.Count; i++) {

			Vector2 end = map.WorldToGridCoordinates(waypoints[i]);
			Vector2 offset = end - start;
			float enter = 0f;
			float exit = 1f;

			if (ClipToCellAxis(start.x, offset.x, cell.x, ref enter, ref exit) &&
				ClipToCellAxis(start.y, offset.y, cell.y, ref enter, ref exit))
				return true;

			start = end;

		}

		return false;

	}

	private static bool ClipToCellAxis(float start, float offset, int cell, ref float enter, ref float exit) {

		float max = cell + 1f;

		if (offset == 0f)
			return start >= cell && start <= max;

		float tMin = (cell - start) / offset;
		float tMax = (max - start) / offset;

		enter = Mathf.Max(enter, Mathf.Min(tMin, tMax));
		exit = Mathf.Min(exit, Mathf.Max(tMin, tMax));

		return enter <= exit;

	}

	private bool CanMove(Unit unit) {

		if (unit == null || !unit.isActiveAndEnabled || !unit.IsOnGrid)
			return false;

		UnitMotor motor = unit.UnitMotor;
		if (motor == null || !motor.isActiveAndEnabled)
			return false;

		CharacterController body = motor.Controller;
		if (body == null || !body.enabled || !body.gameObject.activeInHierarchy)
			return false;

		if (m_gridSystem == null ||
			!m_gridSystem.HasActiveGrid ||
			!ReferenceEquals(unit.GridSystem, m_gridSystem))
			return false;

		if (m_actionExecutor == null || !m_actionExecutor.isActiveAndEnabled ||
			m_actionExecutor.IsExecuting)
			return false;

		return m_combatManager != null && m_combatManager.CanAct(unit);

	}

	private void RefreshMovementArea() {

		if (!m_isActive)
			return;

		Unit selectedUnit = m_selectionController.SelectedUnit;
		if (!CanMove(selectedUnit) || 
			m_targetingPreviewPresenter == null ||
			!m_targetingPreviewPresenter.isActiveAndEnabled) {
			ClearMovementArea();
			return;
		}

		CharacterController body = selectedUnit.UnitMotor.Controller;
		ActionPoints unitAP = selectedUnit.ActionPoints;

		int apBudget = unitAP == null ? 0 : unitAP.Current;

		if (IsRangeCacheCurrent(selectedUnit, apBudget))
			return;

		RebuildMovementArea(selectedUnit, body, apBudget);

	}

	private void RebuildMovementArea(Unit actor, CharacterController body, int apBudget) {

		ClearMovementHover();
		RememberRangeContext(actor, apBudget);

		m_rangeQuery.GetReachablePlans(actor, body, apBudget, m_reachablePlans);
		m_reachableCells.Clear();
		m_reachableCells.AddRange(m_reachablePlans.Keys);

		m_hasRangeCache = true;
		m_targetingPreviewPresenter.ShowGridHighlight(m_reachableCells);

	}

	private void RememberRangeContext(Unit actor, int apBudget) {

		m_cachedActor = actor;
		m_cachedMap = m_gridSystem.GridMap;
		m_cachedPosition = actor.transform.position;
		m_cachedGridPosition = actor.GridPosition;
		m_cachedDistancePerAP = actor.MovementDistancePerAP;
		m_cachedAPBudget = apBudget;
		m_cachedOccupancyRevision = m_gridSystem.OccupancyRevision;

	}

	private bool IsRangeCacheCurrent(Unit actor, int? apBudget) {

		if (!m_hasRangeCache)
			return false;

		if (m_cachedActor != actor)
			return false;

		if (!ReferenceEquals(m_cachedMap, m_gridSystem.GridMap))
			return false;

		if (m_cachedPosition != actor.transform.position ||
			m_cachedGridPosition != actor.GridPosition)
			return false;

		if (m_cachedDistancePerAP != actor.MovementDistancePerAP ||
			m_cachedAPBudget != apBudget)
			return false;

		return m_cachedOccupancyRevision == m_gridSystem.OccupancyRevision;

	}

	private void ClearMovementArea() {
	
		m_hasRangeCache = false;
		m_cachedActor = null;
		m_cachedMap = null;
		
		ExpectedActionPointCost = 0;
		
		m_reachablePlans.Clear();
		m_reachableCells.Clear();
		if (m_targetingPreviewPresenter != null)
			m_targetingPreviewPresenter.ShowGridHighlight(null);
	
	}

}
