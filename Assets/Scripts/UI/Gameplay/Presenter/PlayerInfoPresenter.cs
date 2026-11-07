using System;

public sealed class PlayerInfoPresenter : IDisposable {

	private readonly UnitSelectionController m_selectionController;
	private readonly PlayerInteractionController m_interactionController;
	private readonly ActionPointIndicatorsView m_view;

	private ActionPoints m_actionPoints;
	private int m_previewCost;
	private bool m_isDisposed;

	public PlayerInfoPresenter(
		UnitSelectionController unitSelectionController,
		PlayerInteractionController interactionController,
		ActionPointIndicatorsView actionPointIndicatorsView) {

		if (unitSelectionController == null)
			throw new ArgumentNullException(
				nameof(unitSelectionController)
			);

		if (interactionController == null)
			throw new ArgumentNullException(
				nameof(interactionController)
			);

		m_selectionController = unitSelectionController;
		m_interactionController = interactionController;
		m_view = actionPointIndicatorsView
			?? throw new ArgumentNullException(
				nameof(actionPointIndicatorsView)
			);

		m_previewCost = m_interactionController.ExpectedActionPointCost;

		m_selectionController.OnSelectionChanged += OnSelectionChanged;
		m_interactionController.OnExpectedActionPointChanged += OnExpectedActionPointChanged;

		BindUnit(m_selectionController.SelectedUnit);

	}

	private void OnSelectionChanged(Unit previous, Unit current) {

		if (m_isDisposed)
			return;

		m_previewCost = 0;
		BindUnit(current);

	}

	private void BindUnit(Unit unit) {

		DetachActionPoints();

		m_actionPoints = unit != null ? unit.ActionPoints : null;

		if (m_actionPoints != null)
			m_actionPoints.OnChanged += OnActionPointsChanged;

		Refresh();

	}

	private void OnActionPointsChanged(int current, int max) {
		Refresh();
	}

	private void OnExpectedActionPointChanged(int cost) {

		if (m_isDisposed)
			return;

		m_previewCost = cost;
		Refresh();

	}

	private void Refresh() {

		if (m_isDisposed)
			return;

		if (m_actionPoints == null) {
			m_view.Clear();
			return;
		}

		m_view.Bind(
			m_actionPoints.Current,
			m_actionPoints.Max,
			m_previewCost
		);

	}

	private void DetachActionPoints() {

		if (!ReferenceEquals(m_actionPoints, null))
			m_actionPoints.OnChanged -= OnActionPointsChanged;

		m_actionPoints = null;

	}

	public void Dispose() {

		if (m_isDisposed)
			return;

		m_isDisposed = true;

		m_selectionController.OnSelectionChanged -= OnSelectionChanged;
		m_interactionController.OnExpectedActionPointChanged -= OnExpectedActionPointChanged;

		DetachActionPoints();
		m_view.Clear();

	}

}