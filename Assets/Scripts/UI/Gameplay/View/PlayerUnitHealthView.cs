using System;
using UnityEngine;
using UnityEngine.UIElements;

public class PlayerUnitHealthView {

	private readonly ProgressBar m_healthBar;

	public PlayerUnitHealthView(ProgressBar healthBar) {

		m_healthBar = healthBar
			?? throw new ArgumentNullException(nameof(healthBar));

		Clear();

	}

	public void Bind(int current, int max) {

		max = Mathf.Max(0, max);
		current = Mathf.Clamp(current, 0, max);

		m_healthBar.lowValue = 0;
		m_healthBar.highValue = Mathf.Max(1, max);
		m_healthBar.SetValueWithoutNotify(current);
		m_healthBar.title = $"{current} / {max}";

	}

	public void Clear() {
		Bind(0, 0);
	}

}
