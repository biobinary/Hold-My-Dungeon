using System;
using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UIElements;

public class SceneTransitionController : MonoBehaviour {

	public enum TransitionType {
		Open,
		Close
	}

	[Header("References")]
	[SerializeField] private PanelRenderer m_panelRenderer;
	[SerializeField] private Material m_transitionMaterial;

	[Header("Settings")]
	[SerializeField] private float m_transitionDuration = 0.5f;
	[SerializeField] private Ease m_transitionEase = Ease.InOutSine;

	public event Action<TransitionType> OnTransitionCompleted;

	private static readonly int k_progressProperty = Shader.PropertyToID("_Progress");

	private Material m_runtimeMaterial;
	private VisualElement m_transitionOverlay;
	private Tween m_transitionTween;

	private float m_currentOpenness;
	private bool m_blocksRaycasts;

	private void Awake() {

		if (m_transitionMaterial != null && 
			m_transitionMaterial.HasProperty(k_progressProperty)) {
			m_runtimeMaterial = new Material(m_transitionMaterial);
		}

		SetOpenness(0f);
		SetBlockRaycast(true);

	}

	private void OnEnable() {
		
		if (m_panelRenderer != null)
			m_panelRenderer.RegisterUIReloadCallback(OnUIReload);

	}

	private void OnDisable() {

		if (m_panelRenderer != null)
			m_panelRenderer.UnregisterUIReloadCallback(OnUIReload);

	}

	private void Start() {
		StartCoroutine(OpenTransition());
	}

	private void OnDestroy() {

		if (m_transitionTween != null && m_transitionTween.IsActive()) {
			m_transitionTween.Kill();
		}

		if (m_runtimeMaterial != null) {
			Destroy(m_runtimeMaterial);
		}

	}

	public IEnumerator CloseTransition() {

		SetBlockRaycast(true);

		KillCurrentTween();

		m_transitionTween = CreateVisualTween(
			m_currentOpenness,
			0f,
			TransitionType.Close
		);

		yield return m_transitionTween.WaitForCompletion();

	}

	public IEnumerator OpenTransition() {

		KillCurrentTween();

		m_transitionTween = CreateVisualTween(
			m_currentOpenness,
			1f,
			TransitionType.Open
		);

		yield return m_transitionTween.WaitForCompletion();

		SetBlockRaycast(false);

	}

	private Tween CreateVisualTween(float from, float to, TransitionType transitionType) {

		float distance = Mathf.Abs(from - to);
		float actualDuration = m_transitionDuration * distance;

		if (actualDuration <= 0.001f) {

			SetOpenness(to);

			if (transitionType == TransitionType.Open) {
				SetBlockRaycast(false);
			}

			OnTransitionCompleted?.Invoke(transitionType);
			return DOVirtual.DelayedCall(0f, () => { });

		}

		SetOpenness(from);

		return DOTween
			.To(
				() => m_currentOpenness,
				SetOpenness,
				to,
				actualDuration
			)
			.SetEase(m_transitionEase)
			.OnComplete(() => {

				SetOpenness(to);
				m_transitionTween = null;

				OnTransitionCompleted?.Invoke(transitionType);

			});

	}

	private void KillCurrentTween() {

		if (m_transitionTween != null && m_transitionTween.IsActive()) {
			m_transitionTween.Kill();
			m_transitionTween = null;
		}

	}

	private void OnUIReload(PanelRenderer renderer, VisualElement root, int version) {
		
		m_transitionOverlay = root?.Q<VisualElement>("DitherOverlay");
		
		if (m_transitionOverlay == null)
			return;

		root.pickingMode = PickingMode.Ignore;
		root.style.flexGrow = 1f;
		SetBlockRaycast(m_blocksRaycasts);

		if (m_runtimeMaterial == null) {
			m_transitionOverlay.style.backgroundColor = Color.clear;
			return;
		}

		m_transitionOverlay.style.unityMaterial = new StyleMaterialDefinition(m_runtimeMaterial);

	}

	private void SetOpenness(float openness) {

		m_currentOpenness = openness;

		if (m_runtimeMaterial != null) {
			m_runtimeMaterial.SetFloat(k_progressProperty, 1f - openness);
		}

	}

	private void SetBlockRaycast(bool block) {

		m_blocksRaycasts = block;
		if (m_transitionOverlay != null) {
			m_transitionOverlay.pickingMode = block ? PickingMode.Position : PickingMode.Ignore;
		}

	}

}