using System;

public class TurnSystemPresenter : IDisposable {

	private readonly CombatManager m_combatManager;
	private readonly TurnSystemView m_view;

	private UnitFaction? m_displayedFaction;
	private bool m_isDisposed = false;

	public TurnSystemPresenter(
		CombatManager combatManager,
		TurnSystemView view) {

		m_combatManager = combatManager;
		m_view = view;

		m_combatManager.TurnChanged += OnTurnChanged;
		m_combatManager.CombatEnded += OnCombatEnded;

		Refresh(playTransition: false);

	}

	private void OnTurnChanged() {
		Refresh(playTransition: true);
	}

	private void OnCombatEnded() {
		Refresh(playTransition: false);
	}

	private void Refresh(bool playTransition) {

		if (m_isDisposed)
			return;

		UnitFaction activeFaction = m_combatManager.IsInCombat
			? m_combatManager.ActiveFaction
			: UnitFaction.None;

		if (activeFaction == m_displayedFaction)
			return;

		m_displayedFaction = activeFaction;

		string title = activeFaction switch {
			UnitFaction.Enemy => "ENEMY TURN",
			UnitFaction.Environment => "ENVIRONMENT TURN",
			UnitFaction.Player => "YOUR TURN",
			_ => null
		};

		m_view.SetTitleVariant(activeFaction);
		if (title == null) {
			m_view.SetVisibility(false);
			return;
		}

		m_view.SetTitle(title);

		if (playTransition)
			m_view.PlayTransition();
		else
			m_view.SetVisibility(true);

	}

	public void Dispose() {

		if (m_isDisposed)
			return;

		m_isDisposed = true;

		m_combatManager.TurnChanged -= OnTurnChanged;
		m_combatManager.CombatEnded -= OnCombatEnded;
		m_view.SetVisibility(false);

	}

}
