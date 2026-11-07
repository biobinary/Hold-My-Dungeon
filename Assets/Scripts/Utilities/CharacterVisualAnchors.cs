using System.Collections.Generic;
using UnityEngine;

public class CharacterVisualAnchors : MonoBehaviour {

	[System.Serializable]
	public class CharacterVisualAnchorObject {

		[SerializeField] private GameObject m_gameObject;
		[SerializeField] private Vector3 m_offset;

		public GameObject GameObject => m_gameObject;
		public Vector3 Offset => m_offset;

	}

	[Header("Visual")]
	[SerializeField] private Renderer[] m_bodyRenderers;

	[Header("Settings")]
	[SerializeField] private float m_overheadOffset = 0.25f;
	[SerializeField] private float m_groundOffset = 0.02f;
	[SerializeField] private LayerMask m_groundMask;

	[Header("Target Objects")]
	[SerializeField] private List<CharacterVisualAnchorObject> m_overheadObjects = new();
	[SerializeField] private List<CharacterVisualAnchorObject> m_groundObjects = new();

	private void LateUpdate() {
		UpdateAnchors();
	}

	private bool TryGetBodyBounds(out Bounds bounds) {

		bounds = default;
		bool hasBounds = false;

		foreach (Renderer renderer in m_bodyRenderers) {

			if (renderer == null || !renderer.enabled ||
				!renderer.gameObject.activeInHierarchy)
				continue;

			if (!hasBounds) {
				bounds = renderer.bounds;
				hasBounds = true;
			
			} else {
				bounds.Encapsulate(renderer.bounds);
			}

		}

		return hasBounds;
	}

	private void UpdateAnchors() {

		if (!TryGetBodyBounds(out Bounds bounds))
			return;

		Vector3 center = bounds.center;

		Vector3 overheadPosition = new Vector3(
			center.x,
			bounds.max.y + m_overheadOffset,
			center.z
		);

		foreach (CharacterVisualAnchorObject anchor in m_overheadObjects) {

			if (anchor?.GameObject == null)
				continue;

			anchor.GameObject.transform.position =
				overheadPosition + anchor.Offset;

		}

		Vector3 rayOrigin = new Vector3(
			center.x,
			bounds.max.y + 1f,
			center.z
		);

		if (!Physics.Raycast(
			rayOrigin,
			Vector3.down,
			out RaycastHit hit,
			100f,
			m_groundMask,
			QueryTriggerInteraction.Ignore
		)) {
			return;
		}

		Vector3 groundPosition =
			hit.point + hit.normal * m_groundOffset;

		foreach (CharacterVisualAnchorObject anchor in m_groundObjects) {

			if (anchor?.GameObject == null)
				continue;

			anchor.GameObject.transform.position =
				groundPosition + anchor.Offset;
	
		}
	
	}

#if UNITY_EDITOR
	private void OnDrawGizmosSelected() {

		if (!TryGetBodyBounds(out Bounds bounds))
			return;

		Vector3 center = bounds.center;

		Gizmos.color = Color.green;
		Gizmos.DrawWireCube(bounds.center, bounds.size);

		Gizmos.DrawSphere(center, 0.05f);

		Vector3 overheadPosition = new Vector3(
			center.x,
			bounds.max.y + m_overheadOffset,
			center.z
		);

		Gizmos.color = Color.yellow;
		Gizmos.DrawLine(center, overheadPosition);
		Gizmos.DrawWireSphere(overheadPosition, 0.1f);

		Gizmos.color = Color.cyan;

		foreach (CharacterVisualAnchorObject anchor in m_overheadObjects) {

			if (anchor?.GameObject == null)
				continue;

			Vector3 position = overheadPosition + anchor.Offset;

			Gizmos.DrawLine(overheadPosition, position);
			Gizmos.DrawWireSphere(position, 0.07f);
		}

		Vector3 rayOrigin = new Vector3(
			center.x,
			bounds.max.y + 1f,
			center.z
		);

		bool hasHit = Physics.Raycast(
			rayOrigin,
			Vector3.down,
			out RaycastHit hit,
			100f,
			m_groundMask,
			QueryTriggerInteraction.Ignore
		);

		Gizmos.color = Color.red;

		Gizmos.DrawRay(
			rayOrigin,
			Vector3.down * (hasHit ? hit.distance : 100f)
		);

		if (!hasHit)
			return;

		Vector3 groundPosition =
			hit.point + hit.normal * m_groundOffset;

		Gizmos.color = Color.blue;
		Gizmos.DrawWireSphere(groundPosition, 0.1f);

		Gizmos.DrawRay(
			hit.point,
			hit.normal * 0.5f
		);

		Gizmos.color = Color.magenta;

		foreach (CharacterVisualAnchorObject anchor in m_groundObjects) {

			if (anchor?.GameObject == null)
				continue;

			Vector3 position = groundPosition + anchor.Offset;

			Gizmos.DrawLine(groundPosition, position);
			Gizmos.DrawWireSphere(position, 0.07f);

		}
	
	}
#endif

}