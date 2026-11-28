using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UIElements;
using Sisus.Init;

public sealed class DeathMenuPresenter : MonoBehaviour<GlobalState> {

	private const string DeathDescriptionFormat =
		"For {0} waves, you defied death. In the end, fate could not be denied.";

	[Header("References")]
	[SerializeField] private PanelRenderer m_panelRenderer;

	[Header("Settings")]
	[SerializeField, Min(0f)] private float m_fadeDuration = 0.4f;

	public event Action ResurrectRequested;

	private VisualElement m_menuRoot;
	private Label m_deathDescription;
	private Button m_resurrectButton;
	private Tween m_fadeTween;

	private float m_opacity;
	private bool m_shouldBeVisible;

	private GlobalState m_globalState;

	protected override void Init(GlobalState globalState) {
		m_globalState = globalState;
	}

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
		SetVisibilityTarget(true);
	}

	public void FadeOut() {
		SetVisibilityTarget(false);
	}

	private void SetVisibilityTarget(bool visible) {

		if (m_shouldBeVisible != visible) {

			m_shouldBeVisible = visible;
			
			m_fadeTween?.Kill();
			m_fadeTween = null;
		
			SetOpacity(m_opacity);
		
		}

		TryStartFade();

	}

	private void OnUIReload(PanelRenderer renderer, VisualElement root, int version) {

		UnbindView();

		if (root == null)
			return;

		root.pickingMode = PickingMode.Ignore;

		m_menuRoot = root.Q<VisualElement>("DeathMenuRoot");
		m_deathDescription = root?.Q<Label>("DeathMenuDescription");
		m_resurrectButton = m_menuRoot?
			.Q<VisualElement>("ResurrectButton")?
			.Q<Button>("RetroButtonFlat");

		if (m_resurrectButton != null)
			m_resurrectButton.clicked += HandleResurrectClicked;

		SetDeathDescription(m_globalState.CurrentWave.Value);
		SetOpacity(m_opacity);
		TryStartFade();

	}

	public void SetDeathDescription(int waveCount) {
		
		if (m_deathDescription == null)
			return;

		m_deathDescription.text = string.Format(
			DeathDescriptionFormat,
			waveCount
		);

	}

	private void UnbindView() {

		if (m_resurrectButton != null)
			m_resurrectButton.clicked -= HandleResurrectClicked;

		m_resurrectButton = null;
		m_menuRoot = null;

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
				m_fadeTween = null;
				SetOpacity(targetOpacity);
			});

	}

	private void SetOpacity(float opacity) {

		m_opacity = opacity;

		if (m_menuRoot == null)
			return;

		m_menuRoot.style.opacity = opacity;
		m_menuRoot.visible = opacity > 0f;
		m_resurrectButton?.SetEnabled(m_shouldBeVisible && opacity >= 1f);

	}

	private void HandleResurrectClicked() {

		if (m_shouldBeVisible && m_opacity >= 1f)
			ResurrectRequested?.Invoke();

	}

}
