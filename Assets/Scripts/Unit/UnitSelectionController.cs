using System;
using UnityEngine;
using Sisus.Init;

[Service(LoadScene = "PreloadScene")]
public sealed class UnitSelectionController : MonoBehaviour {

	public event Action<Unit, Unit> OnSelectionChanged;

	public Unit SelectedUnit => m_selectedUnit;

	private Unit m_selectedUnit = null;

	public bool Select(Unit unit) {
		
		if (SelectedUnit == unit) 
			return true;

		SetSelection(unit);
		return true;

	}

	public void ClearSelection() {
		SetSelection(null);
	}

	private void SetSelection(Unit unit) {
		Unit previous = SelectedUnit;
		m_selectedUnit = unit;
		OnSelectionChanged?.Invoke(previous, SelectedUnit);
	}

}
