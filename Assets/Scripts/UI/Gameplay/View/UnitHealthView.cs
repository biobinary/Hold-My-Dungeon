using DG.Tweening;
using System;
using UnityEngine;
using UnityEngine.UIElements;

public class UnitHealthView {
	
	private readonly ProgressBar m_healthBar;

	private Tween m_progressTween;

	private const float AnimationDuration = 0.4f;

	public UnitHealthView(ProgressBar healthBar) {
		
		m_healthBar = healthBar
			?? throw new ArgumentNullException(nameof(healthBar));

		Clear();
	
	}

	public void BindImmediate(int current, int max) {

		m_progressTween?.Kill();
		m_progressTween = null;

		max = Mathf.Max(0, max);
		current = Mathf.Clamp(current, 0, max);

		m_healthBar.lowValue = 0;
		m_healthBar.highValue = Mathf.Max(1, max);
		m_healthBar.SetValueWithoutNotify(current);
		m_healthBar.title = $"{current} / {max}";

	}

	public void Bind(int current, int max) {
		
		m_progressTween?.Kill();

		max = Mathf.Max(0, max);
		current = Mathf.Clamp(current, 0, max);

		m_healthBar.lowValue = 0;
		m_healthBar.highValue = Mathf.Max(1, max);
		m_healthBar.title = $"{current} / {max}";

		m_progressTween = DOTween.To(
			() => m_healthBar.value,
			x => m_healthBar.SetValueWithoutNotify(x),
			current,
			AnimationDuration
		)
		.SetEase(Ease.OutCubic);

	}

	public void SetRed(bool isRed) {
		m_healthBar.EnableInClassList(
			"healthbar-red",
			isRed
		);
	}

	public void SetVisibility(bool isVisible) {
		m_healthBar?.EnableInClassList(
			"health-bar--hidden",
			!isVisible
		);
	}

	public void Clear() {
		BindImmediate(0, 0);
		SetRed(false);
		SetVisibility(true);
	}

	public void Dispose() {
		m_progressTween?.Kill();
		m_progressTween = null;
	}

}
