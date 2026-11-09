using UnityEngine;

public class UnitSelectionView : MonoBehaviour {

	[Header("References")]
	[SerializeField] private UnitSelectionMarker m_marker;
	[SerializeField] private UnitHealthbar m_healthbar;

	private void Awake() {
		SetVisual(false);
	}

	public void SetVisual(bool selected) {

		if (m_marker == null || !m_marker.Initialize())
			return;

		m_marker.ResetAnimation();
		m_marker.Indicator.SetActive(selected);

		if (m_healthbar != null)
			m_healthbar.SetActive(!selected);

		if (selected)
			m_marker.PlayShowAnimation();

	}

}
