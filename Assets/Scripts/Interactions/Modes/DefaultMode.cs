using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class DefaultMode : IInteractionMode {

	private readonly GridSystem m_gridSystem;
	private readonly UnitSelectionController m_selectionController;
	private readonly CombatManager m_combatManager;
	private readonly ActionExecutor m_actionExecutor;
	private readonly TargetingPreviewPresenter m_targetingPreviewPresenter;
	private readonly MovementQuery m_movementQuery;
	
	private readonly List<Vector2Int> m_reachableCells = new();

	public int ExpectedActionPointCost { get; private set; }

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
		m_movementQuery = new MovementQuery(gridSystem);
	
	}

	public void OnEnter() {
		ExpectedActionPointCost = 0;
		RefreshPreview();
	}

	public void Tick(WorldTarget target) {

		ExpectedActionPointCost = GetExpectedMovementCost(target);

		RefreshPreview();

		if (m_targetingPreviewPresenter == null)
			return;

		Vector2Int? hoveredCell = null;
		if (target.HasHit && m_gridSystem.TryGetGridPosition(target.Position, out Vector2Int gridPosition))
			hoveredCell = gridPosition;

		m_targetingPreviewPresenter.SetHoveredCell(hoveredCell);

	}

	public void OnLeftClicked(WorldTarget target) {

		if (!target.HasHit)
			return;

		if (target.Object == null)
			return;

		Unit selectedUnit = m_selectionController.SelectedUnit;
		Unit targetUnit = target.Object.GetComponentInParent<Unit>();

		if (targetUnit != null) {

			if (!targetUnit.isActiveAndEnabled || !targetUnit.IsAlive)
				return;

			if(targetUnit != selectedUnit) {

				if (targetUnit.UnitFaction == UnitFaction.Player)
					m_selectionController.Select(targetUnit);

				RefreshPreview();
				return;

			}

		}

		if (!CanMove(selectedUnit))
			return;

		IUnitAction action = new MoveAction(
			m_gridSystem,
			selectedUnit,
			selectedUnit.UnitMotor,
			target.Position,
			m_movementQuery
		);

		bool accepted = m_actionExecutor.TryExecute( action );
		if (!accepted)
			Debug.Log("Cannot execute action.");

		RefreshPreview();

	}

	public void OnRightClicked() {  }

	public void OnExit() {
		ExpectedActionPointCost = 0;
		ClearPreview();
	}

	private int GetExpectedMovementCost(WorldTarget target) {

		Unit unit = m_selectionController.SelectedUnit;

		if (!target.HasHit || target.Object == null)
			return 0;

		if (!CanMove(unit) || unit.ActionPoints == null)
			return 0;

		Unit hoveredUnit = target.Object.GetComponentInParent<Unit>();

		if (hoveredUnit != null && 
			(!hoveredUnit.isActiveAndEnabled || !hoveredUnit.IsAlive || hoveredUnit != unit))
			return 0;

		if (!m_gridSystem.TryGetGridPosition(target.Position, out Vector2Int destination))
			return 0;

		if (m_movementQuery.ValidateDestination(unit, destination) != MovementQueryResult.Valid)
			return 0;

		return m_movementQuery.GetAPCost(unit, destination);

	}

	private bool CanMove(Unit unit) {

		bool isUnitValid = (
			unit != null &&
			unit.isActiveAndEnabled &&
			unit.UnitMotor != null &&
			unit.UnitMotor.isActiveAndEnabled
		);

		return (
			isUnitValid &&
			m_actionExecutor.isActiveAndEnabled && !m_actionExecutor.IsExecuting &&
			m_combatManager.CanAct(unit)
		);

	}

	private void RefreshPreview() {

		if (m_targetingPreviewPresenter == null)
			return;

		Unit selectedUnit = m_selectionController.SelectedUnit;
		if (!CanMove(selectedUnit)) {
			ClearPreview();
			return;
		}

		m_movementQuery.GetReachableCells(selectedUnit, m_reachableCells);
		m_targetingPreviewPresenter.ShowGridHighlight(m_reachableCells);

	}

	private void ClearPreview() {
		m_reachableCells.Clear();
		m_targetingPreviewPresenter?.ClearPreview();
	}

}
