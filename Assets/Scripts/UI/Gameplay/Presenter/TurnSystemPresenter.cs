public class TurnSystemPresenter {

    private readonly CombatManager m_combatManager;
    private readonly TurnSystemView m_view;

    private bool m_isDisposed = false;

	public TurnSystemPresenter(
        CombatManager combatManager,
        TurnSystemView view) { 
        
        m_combatManager = combatManager;
        m_combatManager.TurnChanged += OnTurnChanged;
        
        m_view = view;

        m_view.SetVisibility(
            m_combatManager.ActiveFaction != UnitFaction.Player &&
            m_combatManager.ActiveFaction != UnitFaction.None
        );

    }

    private void OnTurnChanged() {

        if(m_isDisposed)
            return;

		m_view.SetVisibility(
	        m_combatManager.ActiveFaction != UnitFaction.Player &&
			m_combatManager.ActiveFaction != UnitFaction.None
		);

	}

	public void Dispose() {

        if (m_isDisposed)
            return;

		m_combatManager.TurnChanged -= OnTurnChanged;

        m_isDisposed = true;

	}


}
