using System;
using UnityEngine.UIElements;

public class TurnSystemView {

    private const string PlayerTitleClass = "turn-status-title--player";
    private const string EnemyTitleClass = "turn-status-title--enemy";
    private const string OtherTitleClass = "turn-status-title--other";

    private readonly VisualElement m_turnStatusPanel;
    private readonly Label m_turnStatusTitle;

    public TurnSystemView(VisualElement turnStatusPanel) {

        if (turnStatusPanel == null)
			throw new ArgumentNullException(nameof(turnStatusPanel));

        m_turnStatusPanel = turnStatusPanel;
        m_turnStatusTitle = m_turnStatusPanel.Q<Label>() ??
            throw new ArgumentException(
                "Turn status panel must contain a title label.", nameof(turnStatusPanel));

	}

    public void SetTitle(string title) {
        m_turnStatusTitle.text = title;
    }

    public void SetTitleVariant(UnitFaction faction) {
        m_turnStatusTitle.EnableInClassList(PlayerTitleClass, faction == UnitFaction.Player);
        m_turnStatusTitle.EnableInClassList(EnemyTitleClass, faction == UnitFaction.Enemy);
        m_turnStatusTitle.EnableInClassList(OtherTitleClass, faction == UnitFaction.Environment);
    }

    public void SetVisibility(bool isVisible) {

		m_turnStatusPanel.style.visibility = isVisible ? Visibility.Visible : Visibility.Hidden;
		m_turnStatusPanel.pickingMode = isVisible ? PickingMode.Position : PickingMode.Ignore;

		foreach (VisualElement element in m_turnStatusPanel.Children()) {
			element.pickingMode = isVisible ? PickingMode.Position : PickingMode.Ignore;
		}

	}

}
