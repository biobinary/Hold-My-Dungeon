using System.Collections.Generic;
using UnityEngine;

public sealed class DefaultMode : IInteractionMode {

	private readonly GridSystem m_gridSystem;
	private readonly UnitSelectionController m_selectionController;
	private readonly ActionExecutor m_actionExecutor;
	private readonly TargetingPreviewPresenter m_targetingPreviewPresenter;
	private readonly MovementQuery m_movementQuery;
	
	private readonly List<Vector2Int> m_reachableCells = new();

	public DefaultMode(
		GridSystem gridSystem,
		UnitSelectionController selection,
		ActionExecutor actionExecutor,
		TargetingPreviewPresenter previewPresenter) {
		
		m_gridSystem = gridSystem;
		m_selectionController = selection;
		m_actionExecutor = actionExecutor;
		m_targetingPreviewPresenter = previewPresenter;
		m_movementQuery = new MovementQuery(gridSystem);
	
	}

	public void OnEnter() {
		m_selectionController.OnSelectionChanged += OnSelectionChanged;
		RefreshPreview();
	}

	public void Tick(WorldTarget target) {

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

		if (target.Object.TryGetComponent(out Unit unit)) {

			if(unit != selectedUnit) {

				if (unit.UnitFaction == UnitFaction.Player)
					m_selectionController.Select(unit);

				RefreshPreview();
				return;

			}

		}

		if (selectedUnit == null || 
			!selectedUnit.isActiveAndEnabled || 
			selectedUnit.UnitFaction != UnitFaction.Player)
			return;

		if (!selectedUnit.TryGetComponent(out UnitMotor motor))
			return;

		IUnitAction action = new MoveAction(
			m_gridSystem,
			selectedUnit,
			motor,
			target.Position,
			m_movementQuery
		);

		bool accepted = m_actionExecutor.TryExecute( action );
		if (!accepted)
			Debug.Log("Cannot execute action.");

		RefreshPreview();

	}

	public void OnRightClicked() {
		; // Inspect Something
	}

	public void OnExit() {
		m_selectionController.OnSelectionChanged -= OnSelectionChanged;
		ClearPreview();
	}

	private void OnSelectionChanged(Unit prev, Unit current) {
		RefreshPreview();
	}

	private void RefreshPreview() {

		if (m_targetingPreviewPresenter == null)
			return;

		Unit selectedUnit = m_selectionController.SelectedUnit;
		if (selectedUnit == null || 
			!selectedUnit.isActiveAndEnabled ||
			selectedUnit.UnitFaction != UnitFaction.Player || 
			m_actionExecutor.IsExecuting) {
			ClearPreview();
			return;
		}

		m_movementQuery.GetReachableCells(selectedUnit, m_reachableCells);
		m_targetingPreviewPresenter.ShowGridHighlight(m_reachableCells);

	}

	private void ClearPreview() {
		m_reachableCells.Clear();
		m_targetingPreviewPresenter.ClearPreview();
	}

}
