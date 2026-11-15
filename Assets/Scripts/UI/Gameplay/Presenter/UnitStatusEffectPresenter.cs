using System;

public class UnitStatusEffectPresenter : IDisposable {

	private readonly PlayerInteractionController m_interactionController;
	private readonly UnitStatusEffectView m_view;
	private Unit m_inspectedUnit;
	private UnitStatusEffects m_statusEffects;
	private bool m_isDisposed;

	public UnitStatusEffectPresenter(
		PlayerInteractionController interactionController,
		UnitStatusEffectView view) {

		if (interactionController == null)
			throw new ArgumentNullException(nameof(interactionController));
		
		m_interactionController = interactionController;
		m_view = view ?? throw new ArgumentNullException(nameof(view));

		m_interactionController.OnInspectRequested += OnInspectRequested;
		m_view.OnCloseRequested += Close;

	}

	private void OnInspectRequested(Unit requestedUnit) {
		
		if (m_isDisposed || requestedUnit == null)
			return;

		bool resetPosition = requestedUnit != m_inspectedUnit;
		m_inspectedUnit = requestedUnit;
		DetachStatusEffects();
		m_statusEffects = requestedUnit.UnitStatusEffects;

		if (m_statusEffects != null)
			m_statusEffects.OnEffectsChanged += Refresh;

		Refresh();
		m_view.Show(resetPosition);

	}

	private void Refresh() {

		if (m_isDisposed)
			return;

		m_view.Bind(
			m_statusEffects != null ? m_statusEffects.ActiveEffects : null
		);

	}

	private void DetachStatusEffects() {

		if (!ReferenceEquals(m_statusEffects, null))
			m_statusEffects.OnEffectsChanged -= Refresh;

		m_statusEffects = null;

	}

	private void Close() {
		m_inspectedUnit = null;
		DetachStatusEffects();
		m_view.Hide();
	}

	public void Dispose() {

		if (m_isDisposed)
			return;

		m_isDisposed = true;

		m_interactionController.OnInspectRequested -= OnInspectRequested;
		m_view.OnCloseRequested -= Close;
		m_inspectedUnit = null;

		DetachStatusEffects();
		m_view.Dispose();

	}

}
