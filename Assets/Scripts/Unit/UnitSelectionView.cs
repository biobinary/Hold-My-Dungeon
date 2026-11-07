using UnityEngine;
using DG.Tweening;

public class UnitSelectionView : MonoBehaviour {
	
	[Header("References")]
	[SerializeField] private GameObject m_indicator;
	[SerializeField] private UnitHealthbar m_healthbar;

	[Header("Pop Animation")]
	[SerializeField] private float m_startScale = 0.2f;
	[SerializeField] private float m_popScale = 1.15f;
	[SerializeField] private float m_popDuration = 0.2f;
	[SerializeField] private float m_settleDuration = 0.15f;

	[Header("Floating Animation")]
	[SerializeField] private float m_floatHeight = 0.15f;
	[SerializeField] private float m_floatDuration = 0.8f;

	private Transform m_visual;
	private Vector3 m_originalScale;
	private Vector3 m_originalPosition;

	private Sequence m_popSequence;
	private Tween m_floatTween;

	private void Awake() {
		
		if (m_indicator == null)
			return;

		m_visual = m_indicator.transform;
		m_originalScale = m_visual.localScale;
		m_originalPosition = m_visual.localPosition;

		SetVisual(false);
	
	}

	public void SetVisual(bool selected) {
		
		if (m_visual == null)
			return;

		KillAnimations();

		m_visual.localScale = m_originalScale;
		m_visual.localPosition = m_originalPosition;

		m_indicator.SetActive(selected);
		
		if(m_healthbar != null)
			m_healthbar.SetActive(!selected);

		if (!selected)
			return;

		PlayShowAnimation();
	
	}

	private void PlayShowAnimation() {
		
		m_visual.localScale = m_originalScale * m_startScale;

		m_popSequence = DOTween.Sequence()
			.Append(
				m_visual.DOScale(
					m_originalScale * m_popScale,
					m_popDuration
				).SetEase(Ease.OutCubic)
			)
			.Append(
				m_visual.DOScale(
					m_originalScale,
					m_settleDuration
				).SetEase(Ease.OutBack)
			)
			.OnComplete(PlayFloatingAnimation);

	}

	private void PlayFloatingAnimation() {
		
		m_floatTween = m_visual
			.DOLocalMoveY(
				m_originalPosition.y + m_floatHeight,
				m_floatDuration
			)
			.SetEase(Ease.InOutSine)
			.SetLoops(-1, LoopType.Yoyo);
	
	}

	private void KillAnimations() {
	
		m_popSequence?.Kill();
		m_floatTween?.Kill();

		m_popSequence = null;
		m_floatTween = null;
	
	}

	private void OnDestroy() {
		KillAnimations();
	}

}
