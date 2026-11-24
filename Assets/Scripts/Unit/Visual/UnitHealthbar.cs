using UnityEngine;
using UnityEngine.UIElements;

public class UnitHealthbar : MonoBehaviour {

	[Header("Dependencies")]
	[SerializeField] private Unit m_unit;
	[SerializeField] private PanelRenderer m_panelRenderer;
	[SerializeField] private LookAtCamera m_smoothLookAtCamera;

	private UnitHealthView m_view;
	private Unit m_boundUnit;
	private UnitHealth m_health;
	private bool m_requestedVisible = true;
	private bool m_hiddenForCutscene;

	private void OnEnable() {

		AttachUnit();
		RefreshVisibility();

		if (m_panelRenderer != null)
			m_panelRenderer.RegisterUIReloadCallback(OnUIReload);

	}

	private void Start() {
		RefreshHealth(true);
	}

	private void OnDisable() {

		if (m_panelRenderer != null)
			m_panelRenderer.UnregisterUIReloadCallback(OnUIReload);

		DetachUnit();
		DisposeView();

	}

	public void SetActive(bool isActive) {
		m_requestedVisible = isActive;
		RefreshVisibility();

	}

	public void SetHiddenForCutscene(bool hidden) {
		m_hiddenForCutscene = hidden;
		RefreshVisibility();

	}

	private void AttachUnit() {

		DetachUnit();

		m_boundUnit = m_unit;
		if (m_boundUnit == null)
			return;

		m_boundUnit.OnLifeStateChanged += OnLifeStateChanged;
		m_health = m_boundUnit.UnitHealth;

		if (m_health != null)
			m_health.OnChanged += OnHealthChanged;

	}

	private void DetachUnit() {

		if (!ReferenceEquals(m_boundUnit, null))
			m_boundUnit.OnLifeStateChanged -= OnLifeStateChanged;

		if (!ReferenceEquals(m_health, null))
			m_health.OnChanged -= OnHealthChanged;

		m_boundUnit = null;
		m_health = null;

	}

	private void InitializeHealthbar(VisualElement root) {

		ProgressBar healthBar = root.Q<ProgressBar>(
			"HealthBar"
		);

		if (healthBar == null) {
			Debug.LogError("Healthbar component is missing", this);
			return;
		}

		m_view = new UnitHealthView(healthBar);
		RefreshHealth(true);

	}

	private void OnHealthChanged(int current, int max) {
		RefreshHealth(false);
	}

	private void OnLifeStateChanged(UnitLifeState state) {
		RefreshVisibility();
	}

	private void RefreshHealth(bool immediateBinding) {

		if (m_view == null)
			return;

		if (m_health == null) {
			m_view.Clear();
		
		} else if (immediateBinding) {

			m_view.BindImmediate(
				m_health.Current,
				m_health.Max
			);

		} else {

			m_view.Bind(
				m_health.Current,
				m_health.Max
			);

		}

		m_view.SetRed(
			m_boundUnit != null && 
			m_boundUnit.UnitFaction == UnitFaction.Enemy
		);

		RefreshVisibility();

	}

	private void RefreshVisibility() {

		bool isVisible = isActiveAndEnabled &&
			m_requestedVisible &&
			!m_hiddenForCutscene &&
			m_view != null &&
			m_boundUnit != null &&
			m_health != null &&
			m_boundUnit.LifeState != UnitLifeState.Dead;

		m_view?.SetVisibility(isVisible);

		if (m_smoothLookAtCamera != null)
			m_smoothLookAtCamera.enabled = isVisible;

	}

	private void OnUIReload(
		PanelRenderer renderer,
		VisualElement root,
		int version) {

		DisposeView();

		if (!isActiveAndEnabled || root == null)
			return;

		InitializeHealthbar(root);

	}

	private void DisposeView() {

		if (m_view != null) {
			m_view.SetVisibility(false);
			m_view.Dispose();
			m_view = null;
		}

		RefreshVisibility();

	}

}
