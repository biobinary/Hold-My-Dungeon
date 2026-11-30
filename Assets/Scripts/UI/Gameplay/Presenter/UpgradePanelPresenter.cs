using System;
using System.Collections.Generic;

internal sealed class UpgradePanelPresenter : IDisposable {

	private readonly WaveProgression m_waveProgression;

	private readonly UpgradePanelView m_panelView;
	private int m_displayedWave;
	private IReadOnlyList<UpgradeDefinition> m_displayedOptions;

	public UpgradePanelPresenter(WaveProgression waveProgression, UpgradePanelView panelView) {

		m_waveProgression = waveProgression;
		m_panelView = panelView;

		m_waveProgression.OnOptionsAvailable += HandleOptionsAvailable;
		m_waveProgression.OnCompleted += HandleProgressionEnded;
		m_waveProgression.OnCancelled += HandleProgressionEnded;
		m_panelView.OptionSelected += HandleOptionSelected;

		if (m_waveProgression.HasPendingUpgrade) {
			HandleOptionsAvailable(
				m_waveProgression.CurrentWave,
				m_waveProgression.PendingOptions
			);
		}

	}

	private void HandleOptionsAvailable(int wave, IReadOnlyList<UpgradeDefinition> options) {

		m_displayedWave = wave;
		m_displayedOptions = options;

		string[] descriptions = new string[options.Count];
		for (int index = 0; index < descriptions.Length; index++)
			descriptions[index] = options[index].Description;

		m_panelView.Show(descriptions);

	}

	private void HandleOptionSelected(int index) {

		if (m_displayedOptions == null || index < 0 || index >= m_displayedOptions.Count)
			return;

		m_waveProgression.TryApplyUpgrade(
			m_displayedWave, 
			m_displayedOptions[index]
		);

	}

	private void HandleProgressionEnded(int wave) {

		if (m_displayedOptions == null || wave != m_displayedWave)
			return;

		m_displayedOptions = null;
		m_panelView.Hide();

	}

	public void Dispose() {

		m_waveProgression.OnOptionsAvailable -= HandleOptionsAvailable;
		m_waveProgression.OnCompleted -= HandleProgressionEnded;
		m_waveProgression.OnCancelled -= HandleProgressionEnded;
		m_panelView.OptionSelected -= HandleOptionSelected;

		m_displayedOptions = null;
		m_panelView.Dispose();

	}

}
