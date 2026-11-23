using DG.Tweening;
using UnityEngine;
using UnityEngine.UIElements;

public sealed class MainMenuPresenter : MonoBehaviour {

	[Header("References")]
	[SerializeField] private PanelRenderer m_panelRenderer;

	[Header("Settings")]
	[SerializeField, Min(0f)] private float m_fadeDuration = 0.4f;

	private VisualElement m_menuRoot;
	private Tween m_fadeTween;
	private float m_opacity;
	private bool m_shouldBeVisible;

	public bool IsFadeInComplete => m_menuRoot != null && m_opacity >= 1f && m_fadeTween == null;

	private void OnEnable() {

		if (m_panelRenderer == null ) {

			Debug.LogError(
				"Assign the panel renderer.",
				this
			);

			return;

		}

		m_panelRenderer.RegisterUIReloadCallback(OnUIReload);

	}

	private void OnDisable() {
		
		if (m_panelRenderer != null)
			m_panelRenderer.UnregisterUIReloadCallback(OnUIReload);

		m_fadeTween?.Kill();
	
		m_fadeTween = null;
		m_menuRoot = null;
	
	}

	public void FadeIn() {
		SetVisibilityTarget(true);
	}

	public void Hide() {
		SetVisibilityTarget(false);
	}

	private void SetVisibilityTarget(bool visible) {
		if (m_shouldBeVisible != visible) {
			m_shouldBeVisible = visible;
			m_fadeTween?.Kill();
			m_fadeTween = null;
		}

		TryStartFade();
	}

	private void OnUIReload(PanelRenderer renderer, VisualElement root, int version) {
		m_menuRoot = root?.Q<VisualElement>("Root");
		SetOpacity(m_opacity);
		TryStartFade();
	}

	private void TryStartFade() {
		
		if (m_menuRoot == null || m_fadeTween != null)
			return;

		float targetOpacity = m_shouldBeVisible ? 1f : 0f;
		if (m_opacity == targetOpacity)
			return;

		if (m_fadeDuration <= 0f) {
			SetOpacity(targetOpacity);
			return;
		}

		m_fadeTween = DOTween.To(() => m_opacity, SetOpacity, targetOpacity, m_fadeDuration)
			.SetEase(Ease.OutSine)
			.SetUpdate(true)
			.OnComplete(() => {
				SetOpacity(targetOpacity);
				m_fadeTween = null;
			});
	
	}

	private void SetOpacity(float opacity) {
	
		m_opacity = opacity;
		if (m_menuRoot == null)
			return;

		m_menuRoot.style.opacity = opacity;
		m_menuRoot.visible = opacity > 0f;
	
	}

}
