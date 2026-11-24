using System;

public class TurnSystemPresenter : IDisposable {

	private readonly CombatManager m_combatManager;
	private readonly TurnSystemView m_view;

	private bool m_isDisposed = false;

	public TurnSystemPresenter(
		CombatManager combatManager,
		TurnSystemView view) {

		m_combatManager = combatManager;
		m_view = view;

		m_combatManager.TurnChanged += Refresh;
		m_combatManager.CombatEnded += Refresh;

		Refresh();

	}

	private void Refresh() {

		if (m_isDisposed)
			return;

		UnitFaction activeFaction = m_combatManager.IsInCombat
			? m_combatManager.ActiveFaction
			: UnitFaction.None;

		string title = activeFaction switch {
			UnitFaction.Enemy => "ENEMY TURN",
			UnitFaction.Environment => "ENVIRONMENT TURN",
			UnitFaction.Player => "YOUR TURN",
			_ => null
		};

		bool isVisible = title != null;

		m_view.SetTitleVariant(activeFaction);

		if (isVisible)
			m_view.SetTitle(title);

		m_view.SetVisibility(isVisible);

	}

	public void Dispose() {

		if (m_isDisposed)
			return;

		m_isDisposed = true;

		m_combatManager.TurnChanged -= Refresh;
		m_combatManager.CombatEnded -= Refresh;

	}

}
