using TMPro;
using UnityEngine;

public class GridDebugObject : MonoBehaviour {

	[Header("References")]
	[SerializeField] private TextMeshPro m_debugLabel;

	private GridObject m_gridObject = null;

	public void SetGridObject(GridObject gridObject) {
		
		if (m_gridObject != null)
			m_gridObject.OnUnitsChanged -= UpdateVisual;

		m_gridObject = gridObject;

		if (isActiveAndEnabled)
			m_gridObject.OnUnitsChanged += UpdateVisual;

		UpdateVisual();

	}

	private void OnEnable() {
		
		if (m_gridObject == null)
			return;

		m_gridObject.OnUnitsChanged += UpdateVisual;
		UpdateVisual();

	}

	private void OnDisable() {
		
		if (m_gridObject != null)
			m_gridObject.OnUnitsChanged -= UpdateVisual;
	
	}

	private void UpdateVisual() {
		m_debugLabel.text = m_gridObject.ToString();
	}

}
