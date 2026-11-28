using System;
using System.Collections;
using UnityEngine;

public sealed class EnemySpawnCountdown : ObservableState<int?> {

	public int? RemainingSeconds => Value;
	public bool IsRunning => Value.HasValue;

	public EnemySpawnCountdown() : base(null) { }

	public IEnumerator Run(int duration, Action<int> onTick = null) {

		var oneSecond = new WaitForSeconds(1f);

		for (int seconds = Mathf.Max(1, duration); seconds >= 0; seconds--) {

			SetValue(seconds);
			onTick?.Invoke(seconds);

			if (seconds > 0)
				yield return oneSecond;

		}

		Reset();

	}

	public void Reset() {
		SetValue(null);
	}

}