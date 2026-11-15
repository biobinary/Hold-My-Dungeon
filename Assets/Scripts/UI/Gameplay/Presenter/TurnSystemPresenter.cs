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

		bool isEnemyTurn = m_combatManager.IsInCombat &&
			m_combatManager.ActiveFaction == UnitFaction.Enemy;

		m_view.SetVisibility(isEnemyTurn);

	}

	public void Dispose() {

		if (m_isDisposed)
			return;

		m_isDisposed = true;

		m_combatManager.TurnChanged -= Refresh;
		m_combatManager.CombatEnded -= Refresh;

	}

}
