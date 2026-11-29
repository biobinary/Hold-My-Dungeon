using UnityEngine;
using UnityEngine.UIElements;

[DisallowMultipleComponent]
public sealed class FloatingHealthNumbersPresenter : MonoBehaviour {

	private const string LabelName = "HealthNumber";
	private const string HealingClass = "floating-health-number--healing";
	private const string DamageClass = "floating-health-number--damage";

	[SerializeField] private PanelRenderer m_panelRenderer;

	private Label m_label;
	private string m_numberText = string.Empty;
	private bool m_isHealing;

	private void OnEnable() {
		
		if (m_panelRenderer != null)
			m_panelRenderer.RegisterUIReloadCallback(OnUIReload);

	}

	private void OnDisable() {
		
		if (m_panelRenderer != null)
			m_panelRenderer.UnregisterUIReloadCallback(OnUIReload);

		m_label = null;

	}

	internal void Bind(string numberText, bool isHealing) {
		
		m_numberText = numberText;
		m_isHealing = isHealing;
		
		RefreshLabel();

	}

	private void OnUIReload(PanelRenderer renderer, VisualElement root, int version) {
		
		m_label = null;
		
		if (root == null)
			return;

		root.pickingMode = PickingMode.Ignore;
		m_label = root.Q<Label>(LabelName);
		
		RefreshLabel();

	}

	private void RefreshLabel() {
		
		if (m_label == null)
			return;

		m_label.text = m_numberText;
		m_label.EnableInClassList(HealingClass, m_isHealing);
		m_label.EnableInClassList(DamageClass, !m_isHealing);

	}

}
