using System;
using UnityEngine.UIElements;

public sealed class EnemySpawnCountdownPresenter : IDisposable {

	private readonly EnemySpawnCountdown m_countdown;
	private readonly VisualElement m_panel;
	private readonly Label m_timeLabel;

	private bool m_isDisposed;

	public EnemySpawnCountdownPresenter(
		EnemySpawnCountdown countdown, VisualElement panel, Label timeLabel) {

		m_countdown = countdown ?? throw new ArgumentNullException(nameof(countdown));
		m_panel = panel ?? throw new ArgumentNullException(nameof(panel));
		m_timeLabel = timeLabel ?? throw new ArgumentNullException(nameof(timeLabel));

		m_countdown.Changed += Refresh;
		Refresh();

	}

	public void Dispose() {
		
		if (m_isDisposed)
			return;

		m_isDisposed = true;
		
		m_countdown.Changed -= Refresh;
		m_panel.style.display = DisplayStyle.None;

	}

	private void Refresh() {
		
		if (m_isDisposed)
			return;

		if (m_countdown.RemainingSeconds is not int seconds) {
			m_panel.style.display = DisplayStyle.None;
			return;
		}

		m_timeLabel.text = $"{seconds / 60:00}:{seconds % 60:00}";
		m_panel.style.display = DisplayStyle.Flex;

	}

}
