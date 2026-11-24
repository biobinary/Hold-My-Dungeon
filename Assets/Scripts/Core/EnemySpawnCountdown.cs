using System;
using System.Collections;
using UnityEngine;

public sealed class EnemySpawnCountdown {

	public int? RemainingSeconds { get; private set; }

	public event Action Changed;

	public IEnumerator Run(int duration, Action<int> onTick = null) {
		
		var oneSecond = new WaitForSeconds(1f);

		for (int seconds = Mathf.Max(1, duration); seconds >= 0; seconds--) {
			
			SetRemainingSeconds(seconds);
			onTick?.Invoke(seconds);

			if (seconds > 0)
				yield return oneSecond;
		
		}

		Reset();

	}

	public void Reset() {
		SetRemainingSeconds(null);
	}

	private void SetRemainingSeconds(int? seconds) {
		
		if (RemainingSeconds == seconds)
			return;

		RemainingSeconds = seconds;
		Changed?.Invoke();
	
	}

}
