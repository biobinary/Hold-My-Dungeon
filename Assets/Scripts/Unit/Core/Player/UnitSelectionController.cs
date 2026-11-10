using System;
using UnityEngine;
using Sisus.Init;
using UnityEngine.InputSystem;

[Service(LoadScene = "PreloadScene")]
public sealed class UnitSelectionController : MonoBehaviour<CameraFocusController> {

	public event Action<Unit, Unit> OnSelectionChanged;

	[SerializeField] private InputActionReference m_refocusReference;

	private InputAction m_refocusAction;

	public Unit SelectedUnit => m_selectedUnit;

	private Unit m_selectedUnit = null;

	private CameraFocusController m_cameraFocusController;

	protected override void Init(CameraFocusController cameraFocusController) {
		m_cameraFocusController = cameraFocusController;
	}

	protected override void OnAwake() {
		m_refocusAction = m_refocusReference != null ? m_refocusReference.action : null;
	}

	private void OnEnable() {
	
		if (m_refocusAction != null) {
			m_refocusAction.Enable();
			m_refocusAction.performed += OnHandleRefocus;
		}
	
	}

	private void OnDisable() {
		
		if (m_refocusAction != null) {
			m_refocusAction.Disable();
			m_refocusAction.performed -= OnHandleRefocus;
		}

	}

	public bool Select(Unit unit) {

		if (unit != null && !unit.isActiveAndEnabled)
			return false;

		if (SelectedUnit == unit)
			return true;

		SetSelection(unit);
		return true;

	}

	private void SetSelection(Unit unit) {
		Unit previous = SelectedUnit;
		m_selectedUnit = unit;
		RefocusSelectedUnit();
		OnSelectionChanged?.Invoke(previous, SelectedUnit);
	}

	public void RefocusSelectedUnit() {
		Transform target = m_selectedUnit != null ? m_selectedUnit.transform : null;
		m_cameraFocusController.SetFollowTarget(target);
	}

	private void OnHandleRefocus(InputAction.CallbackContext callbackContext) {
		RefocusSelectedUnit();
	}

}
