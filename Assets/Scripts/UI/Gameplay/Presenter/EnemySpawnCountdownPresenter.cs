using System;
using UnityEngine.UIElements;

public sealed class EnemySpawnCountdownPresenter : IDisposable {

	private readonly GlobalState m_globalState;
	private readonly VisualElement m_panel;
	private readonly Label m_timeLabel;

	private bool m_isDisposed;

	public EnemySpawnCountdownPresenter(
		GlobalState globalState, VisualElement panel, Label timeLabel) {

		m_globalState = globalState ?? 
			throw new ArgumentNullException(nameof(globalState));
		
		m_panel = panel ?? 
			throw new ArgumentNullException(nameof(panel));
		
		m_timeLabel = timeLabel ?? 
			throw new ArgumentNullException(nameof(timeLabel));

		m_globalState.EnemySpawnCountdown.OnValueChanged += HandleChanged;
		Refresh(m_globalState.EnemySpawnCountdown.Value);

	}

	public void Dispose() {
		
		if (m_isDisposed)
			return;

		m_isDisposed = true;

		m_globalState.EnemySpawnCountdown.OnValueChanged -= HandleChanged;
		m_panel.style.display = DisplayStyle.None;

	}
	
	private void HandleChanged(int? previous, int? current) {
		Refresh(current);
	}

	private void Refresh(int? current) {
		
		if (m_isDisposed)
			return;

		if (current is not int seconds) {
			m_panel.style.display = DisplayStyle.None;
			return;
		}

		m_timeLabel.text = $"{seconds / 60:00}:{seconds % 60:00}";
		m_panel.style.display = DisplayStyle.Flex;

	}

}
