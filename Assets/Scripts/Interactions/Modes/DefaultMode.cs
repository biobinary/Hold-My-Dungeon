using System.Collections.Generic;
using UnityEngine;

public sealed class DefaultMode : IInteractionMode {

	private readonly GridSystem m_gridSystem;
	private readonly UnitSelectionController m_selectionController;
	private readonly CombatManager m_combatManager;
	private readonly ActionExecutor m_actionExecutor;
	private readonly TargetingPreviewPresenter m_targetingPreviewPresenter;
	private readonly MovementRangeQuery m_rangeQuery;
	
	private readonly List<Vector2Int> m_reachableCells = new();
	private readonly Dictionary<Vector2Int, MovementPlan> m_reachablePlans = new();

	private bool m_isActive;
	private bool m_hasRangeCache;
	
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
		TargetingPreviewPresenter previewPresenter) {
		
		m_gridSystem = gridSystem;
		m_selectionController = selection;
		m_combatManager = combatManager;
		m_actionExecutor = actionExecutor;
		m_targetingPreviewPresenter = previewPresenter;
		m_rangeQuery = new MovementRangeQuery(gridSystem);
	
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
		UpdateMovementHover(target);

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

	public void OnRightClicked() {  }

	public void OnExit() {
		m_isActive = false;
		ClearMovementArea();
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
		UpdateMovementHover(target);

	}

	private void UpdateMovementHover(WorldTarget target) {

		if (!m_isActive)
			return;

		if (!m_hasRangeCache || !target.HasHit || target.Object == null) {
			ClearMovementHover();
			return;
		}

		Unit targetUnit = target.Object.GetComponentInParent<Unit>();
		if (targetUnit != null && targetUnit != m_cachedActor) {
			ClearMovementHover();
			return;
		}

		if (!m_gridSystem.TryGetGridPosition(target.Position, out Vector2Int destination) ||
			!m_reachablePlans.TryGetValue(destination, out MovementPlan plan)) {
			ClearMovementHover();
			return;
		}

		ExpectedActionPointCost = m_combatManager.IsInCombat ? plan.APCost : 0;
		m_targetingPreviewPresenter.SetHoveredCell(destination);
		m_targetingPreviewPresenter.ShowPathNavigation(plan.Waypoints);

	}

	private void ClearMovementHover() {
		ExpectedActionPointCost = 0;
		m_targetingPreviewPresenter?.SetHoveredCell(null);
		m_targetingPreviewPresenter?.ShowPathNavigation(null);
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
		m_targetingPreviewPresenter?.ClearPreview();
	
	}

}
