using System;

public sealed class PlayerInfoPresenter : IDisposable {

	private readonly UnitSelectionController m_selectionController;
	private readonly PlayerInteractionController m_interactionController;
	private readonly ActionPointIndicatorsView m_APIndicatorsView;
	private readonly UnitHealthView m_unitHealthView;

	private ActionPoints m_actionPoints;
	private UnitHealth m_health;

	private int m_previewCost;
	private bool m_isDisposed;

	public PlayerInfoPresenter(
		UnitSelectionController unitSelectionController,
		PlayerInteractionController interactionController,
		ActionPointIndicatorsView actionPointIndicatorsView,
		UnitHealthView unitHealthView) {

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
		m_APIndicatorsView = actionPointIndicatorsView;
		m_unitHealthView = unitHealthView;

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
		DetachHealth();

		m_actionPoints = unit != null ? unit.ActionPoints : null;
		m_health = unit != null ? unit.UnitHealth : null;

		if (m_actionPoints != null)
			m_actionPoints.OnChanged += OnActionPointsChanged;

		if (m_health)
			m_health.OnChanged += OnHealthChanged;

		RefreshActionPoints();
		RefreshHealth(true);

	}

	private void OnActionPointsChanged(int current, int max) {
		RefreshActionPoints();
	}

	private void OnHealthChanged(int current, int max) {
		RefreshHealth(false);
	}

	private void OnExpectedActionPointChanged(int cost) {

		if (m_isDisposed)
			return;

		m_previewCost = cost;
		RefreshActionPoints();

	}

	private void RefreshActionPoints() {

		if (m_isDisposed)
			return;

		if (m_actionPoints == null) {
			m_APIndicatorsView.Clear();
			return;
		}

		m_APIndicatorsView.Bind(
			m_actionPoints.Current,
			m_actionPoints.Max,
			m_previewCost
		);

	}

	private void RefreshHealth(bool immediateBinding) {

		if (m_isDisposed)
			return;

		if (m_health == null) {
			m_unitHealthView.Clear();
			return;
		}

		if (immediateBinding) {
		
			m_unitHealthView.BindImmediate(
				m_health.Current,
				m_health.Max
			);
		
		} else {

			m_unitHealthView.Bind(
				m_health.Current,
				m_health.Max
			);

		}

	}

	private void DetachActionPoints() {

		if (!ReferenceEquals(m_actionPoints, null))
			m_actionPoints.OnChanged -= OnActionPointsChanged;

		m_actionPoints = null;

	}

	private void DetachHealth() {
		
		if (!ReferenceEquals(m_health, null))
			m_health.OnChanged -= OnHealthChanged;

		m_health = null;

	}

	public void Dispose() {

		if (m_isDisposed)
			return;

		m_isDisposed = true;

		m_selectionController.OnSelectionChanged -= OnSelectionChanged;
		m_interactionController.OnExpectedActionPointChanged -= OnExpectedActionPointChanged;

		DetachActionPoints();
		DetachHealth();

		m_APIndicatorsView.Clear();
		m_unitHealthView.Clear();

	}

}
