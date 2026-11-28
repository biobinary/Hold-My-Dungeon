using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UIElements;

public sealed class DeathMenuPresenter : MonoBehaviour {

	[Header("References")]
	[SerializeField] private PanelRenderer m_panelRenderer;

	[Header("Settings")]
	[SerializeField, Min(0f)] private float m_fadeDuration = 0.4f;

	public event Action ResurrectRequested;

	private VisualElement m_menuRoot;
	private Button m_resurrectButton;
	private Tween m_fadeTween;
	private float m_opacity;
	private bool m_shouldBeVisible;

	private void OnEnable() {

		if (m_panelRenderer == null) {

			Debug.LogError("Assign the death menu panel renderer.", this);
			return;

		}

		m_panelRenderer.RegisterUIReloadCallback(OnUIReload);

	}

	private void OnDisable() {

		if (m_panelRenderer != null)
			m_panelRenderer.UnregisterUIReloadCallback(OnUIReload);

		m_fadeTween?.Kill();
		m_fadeTween = null;

		SetOpacity(0f);
		UnbindView();

	}

	public void FadeIn() {

		m_shouldBeVisible = true;
		TryStartFade();

	}

	private void OnUIReload(PanelRenderer renderer, VisualElement root, int version) {

		UnbindView();

		if (root == null)
			return;

		root.pickingMode = PickingMode.Ignore;

		m_menuRoot = root.Q<VisualElement>("DeathMenuRoot");
		m_resurrectButton = m_menuRoot?
			.Q<VisualElement>("ResurrectButton")?
			.Q<Button>("RetroButtonFlat");

		if (m_resurrectButton != null)
			m_resurrectButton.clicked += HandleResurrectClicked;

		SetOpacity(m_opacity);
		TryStartFade();

	}

	private void UnbindView() {

		if (m_resurrectButton != null)
			m_resurrectButton.clicked -= HandleResurrectClicked;

		m_resurrectButton = null;
		m_menuRoot = null;

	}

	private void TryStartFade() {

		if (!m_shouldBeVisible || m_opacity >= 1f)
			return;

		if (m_menuRoot == null || m_fadeTween != null)
			return;

		if (m_fadeDuration <= 0f) {
			SetOpacity(1f);
			return;
		}

		m_fadeTween = DOTween.To(() => m_opacity, SetOpacity, 1f, m_fadeDuration)
			.SetEase(Ease.OutSine)
			.SetUpdate(true)
			.OnComplete(CompleteFadeIn);

	}

	private void CompleteFadeIn() {

		m_fadeTween = null;
		SetOpacity(1f);

	}

	private void SetOpacity(float opacity) {

		m_opacity = opacity;

		if (m_menuRoot == null)
			return;

		m_menuRoot.style.opacity = opacity;
		m_menuRoot.visible = opacity > 0f;
		m_resurrectButton?.SetEnabled(opacity >= 1f);

	}

	private void HandleResurrectClicked() {

		if (m_opacity >= 1f)
			ResurrectRequested?.Invoke();

	}

}
