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

		bool isEnvironmentTurn = m_combatManager.IsInCombat &&
			m_combatManager.ActiveFaction == UnitFaction.Environment;

		if (isEnemyTurn)
			m_view.SetTitle("ENEMY TURN");
		
		else if (isEnvironmentTurn)
			m_view.SetTitle("ENVIRONMENT TURN");

		m_view.SetVisibility(isEnemyTurn || isEnvironmentTurn);

	}

	public void Dispose() {

		if (m_isDisposed)
			return;

		m_isDisposed = true;

		m_combatManager.TurnChanged -= Refresh;
		m_combatManager.CombatEnded -= Refresh;

	}

}
