using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class WaveProgression : MonoBehaviour {

	private const int UpgradeWaveInterval = 3;
	private const int MaxChoices = 3;

	private enum State {
		Idle,
		AwaitingSelection,
		Applying,
		Completed,
		Cancelled
	}

	public event Action<int, IReadOnlyList<UpgradeDefinition>> OnOptionsAvailable;
	public event Action<int> OnCompleted;
	public event Action<int> OnCancelled;

	[Header("References")]
	[SerializeField] private PlayerParty m_playerParty;

	[Header("Progression")]
	[SerializeField] private UpgradePool m_upgradePool;

	public int CurrentWave => m_currentWave;

	public bool HasPendingUpgrade =>
		m_state == State.AwaitingSelection;

	public IReadOnlyList<UpgradeDefinition> PendingOptions =>
		m_pendingOptions;

	private readonly Dictionary<UpgradeDefinition, int> m_pickedAmounts = new();

	private int m_currentWave = -1;
	private State m_state = State.Idle;

	private IReadOnlyList<UpgradeDefinition> m_pendingOptions;

	public void PrepareWave(int wave) {

		if (m_state == State.Applying)
			return;

		if (m_currentWave == wave && m_state != State.Cancelled) {

			if (m_state == State.AwaitingSelection)
				NotifyOptionsAvailable();

			else if (m_state == State.Completed)
				OnCompleted?.Invoke(m_currentWave);

			return;

		}

		m_currentWave = wave;

		List<UpgradeDefinition> options = DrawOptions(wave);

		if (options == null || options.Count == 0) {
			Complete();
			return;
		}

		m_pendingOptions = options.AsReadOnly();
		m_state = State.AwaitingSelection;

		NotifyOptionsAvailable();

	}

	public bool TryApplyUpgrade(
		int wave, UpgradeDefinition upgrade) {

		if (wave != m_currentWave || !HasPendingUpgrade || upgrade == null || m_playerParty == null)
			return false;

		if (!ContainsOption(upgrade))
			return false;

		m_state = State.Applying;
		m_pendingOptions = null;

		try {

			upgrade.Apply(m_playerParty.Units);
			m_pickedAmounts[upgrade] = GetPickedAmount(upgrade) + 1;

		} finally {

			if (m_state == State.Applying)
				Complete();

		}

		return true;

	}

	public bool TrySkipUpgrade(int wave) {

		if (wave != m_currentWave || !HasPendingUpgrade)
			return false;

		Complete();
		return true;

	}

	public bool Cancel() {

		if (m_state != State.AwaitingSelection &&
			m_state != State.Applying)
			return false;

		m_pendingOptions = null;
		m_state = State.Cancelled;

		OnCancelled?.Invoke(m_currentWave);
		return true;

	}

	public bool IsWaveCompleted(int wave) {

		return (
			m_currentWave == wave &&
			m_state == State.Completed
		);

	}

	private void Complete() {
		m_pendingOptions = null;
		m_state = State.Completed;
		OnCompleted?.Invoke(m_currentWave);
	}

	private void NotifyOptionsAvailable() {

		var notify = OnOptionsAvailable;
		if (notify == null) {
			Debug.LogWarning($"No upgrade choice handler is available for wave {m_currentWave}.", this);
			Complete();
			return;
		}

		notify(m_currentWave, m_pendingOptions);

	}

	private bool ContainsOption(UpgradeDefinition upgrade) {

		foreach (UpgradeDefinition option in m_pendingOptions) {

			if (option == upgrade)
				return true;
		
		}

		return false;

	}

	private List<UpgradeDefinition> DrawOptions(int wave) {

		if (wave < UpgradeWaveInterval || wave % UpgradeWaveInterval != 0)
			return null;

		if (m_upgradePool == null || m_playerParty == null)
			return null;

		List<UpgradeDefinition> candidates = new();
		
		foreach (UpgradeDefinition upgrade in m_upgradePool.Upgrades) {

			if (upgrade == null || candidates.Contains(upgrade))
				continue;

			if (wave < upgrade.MinimumWave || GetPickedAmount(upgrade) >= upgrade.MaxPickedAmount)
				continue;

			if (upgrade.CanOffer(m_playerParty.Units))
				candidates.Add(upgrade);

		}

		int choiceCount = Mathf.Min(MaxChoices, candidates.Count);
		List<UpgradeDefinition> options = new(choiceCount);
		
		while (options.Count < choiceCount) {
			int index = UnityEngine.Random.Range(0, candidates.Count);
			options.Add(candidates[index]);
			candidates.RemoveAt(index);
		}

		return options;

	}

	private int GetPickedAmount(UpgradeDefinition upgrade) {
		return m_pickedAmounts.TryGetValue(upgrade, out int amount) ? amount : 0;
	}

}