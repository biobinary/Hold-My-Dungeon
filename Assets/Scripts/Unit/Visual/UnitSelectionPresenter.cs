using UnityEngine;
using Sisus.Init;

public class UnitSelectionPresenter : MonoBehaviour {

	[Header("References")]
	[SerializeField] private UnitSelectionController m_controller;

	private void Awake() {
		ValidateController();
	}

	private bool ValidateController() {

		if (m_controller != null)
			return true;

		Debug.LogError("UnitSelectionPresenter requires a UnitSelectionController reference.", this);
		enabled = false;
		return false;

	}

	private void OnEnable() {
		if (!ValidateController())
			return;

		m_controller.OnSelectionChanged += OnSelectionChanged;
		SetVisual(m_controller.SelectedUnit, true);
	}

	private void OnDisable() {
		if (m_controller == null)
			return;

		m_controller.OnSelectionChanged -= OnSelectionChanged;
		SetVisual(m_controller.SelectedUnit, false);
	}

	private void OnSelectionChanged(Unit previous, Unit current) {
		SetVisual(previous, false);
		SetVisual(current, true);
	}

	private void SetVisual(Unit unit, bool selected) {

		if (unit == null)
			return;

		if (unit.TryGetComponent(out UnitSelectionView view))
			view.SetVisual(selected);

	}

}
