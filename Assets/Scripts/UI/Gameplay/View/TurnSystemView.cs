using System;
using UnityEngine.UIElements;

public class TurnSystemView {

    private readonly VisualElement m_turnStatusPanel;

    public TurnSystemView(VisualElement turnStatusPanel) {

        if (turnStatusPanel == null)
			throw new ArgumentNullException(nameof(turnStatusPanel));

        m_turnStatusPanel = turnStatusPanel;

	}

    public void SetVisibility(bool isVisible) {

		m_turnStatusPanel.style.visibility = isVisible ? Visibility.Visible : Visibility.Hidden;
		m_turnStatusPanel.pickingMode = isVisible ? PickingMode.Position : PickingMode.Ignore;

		foreach (VisualElement element in m_turnStatusPanel.Children()) {
			element.pickingMode = isVisible ? PickingMode.Position : PickingMode.Ignore;
		}

	}

}
