using System.Collections.Generic;
using UnityEngine;

public class PathIndicatorView : MonoBehaviour {

	[Header("References")]
	[SerializeField] private LineRenderer m_indicatorPrefab;

	[Header("Settings")]
	[SerializeField] private float m_heightOffset = 0.05f;
	[SerializeField] private float m_waypointTargetPadding = 0.25f;

	private readonly List<LineRenderer> m_indicators = new();
	private int m_activeCount;

	private void Awake() {
		transform.localEulerAngles = new Vector3(-90.0f, 0.0f, 0.0f);
	}

	public void SetPath(IReadOnlyList<Vector3> waypoints) {

		if (waypoints == null || waypoints.Count < 2) {
			Clear();
			return;
		}

		int segmentCount = waypoints.Count - 1;
		EnsurePool(segmentCount);

		Vector3 heightOffset = Vector3.up * m_heightOffset;

		for (int i = 0; i < segmentCount; i++) {

			LineRenderer indicator = m_indicators[i];

			Vector3 start = waypoints[i] + heightOffset;
			Vector3 end = waypoints[i + 1] + heightOffset;

			Vector3 direction = (end - start).normalized;
			Vector3 padding = direction * m_waypointTargetPadding;
			end -= padding;

			indicator.SetPosition(0, start);
			indicator.SetPosition(1, end);

			if (!indicator.gameObject.activeSelf)
				indicator.gameObject.SetActive(true);

		}

		for (int i = segmentCount; i < m_activeCount; i++)
			m_indicators[i].gameObject.SetActive(false);

		m_activeCount = segmentCount;

	}


	private void EnsurePool(int count) {

		while (m_indicators.Count < count) {

			LineRenderer instance = Instantiate(
				m_indicatorPrefab,
				transform
			);

			instance.useWorldSpace = true;
			instance.positionCount = 2;
			instance.gameObject.SetActive(false);

			m_indicators.Add(instance);

		}

	}

	public void Clear() {

		for (int i = 0; i < m_activeCount; i++)
			m_indicators[i].gameObject.SetActive(false);

		m_activeCount = 0;

	}

}