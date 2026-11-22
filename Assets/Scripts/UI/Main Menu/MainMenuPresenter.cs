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
	private bool m_fadeRequested;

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
		m_fadeRequested = true;
		TryStartFade();
	}

	private void OnUIReload(PanelRenderer renderer, VisualElement root, int version) {
		m_menuRoot = root?.Q<VisualElement>("Root");
		SetOpacity(m_opacity);
		TryStartFade();
	}

	private void TryStartFade() {
		
		if (!m_fadeRequested || m_menuRoot == null)
			return;

		if (m_fadeTween != null || m_opacity >= 1f)
			return;

		if (m_fadeDuration <= 0f) {
			SetOpacity(1f);
			return;
		}

		m_fadeTween = DOTween.To(() => m_opacity, SetOpacity, 1f, m_fadeDuration)
			.SetEase(Ease.OutSine)
			.SetUpdate(true)
			.OnComplete(() => m_fadeTween = null);
	
	}

	private void SetOpacity(float opacity) {
	
		m_opacity = opacity;
		if (m_menuRoot == null)
			return;

		m_menuRoot.style.opacity = opacity;
		m_menuRoot.visible = opacity > 0f;
	
	}

}
