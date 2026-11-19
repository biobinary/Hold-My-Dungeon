using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(
	fileName = "StatusEffectVFXRepository",
	menuName = "Combat/Status Effects/VFX Repository")]
public sealed class StatusEffectVFXRepository : ScriptableObject {

	[Serializable]
	private struct Entry {
		public StatusEffectDefinition Definition;
		public GameObject Prefab;
	}

	[SerializeField] private List<Entry> m_entries = new();

	public bool TryGetPrefab(
		StatusEffectDefinition definition,
		out GameObject prefab) {

		prefab = null;

		if (definition == null)
			return false;

		foreach (Entry entry in m_entries) {
			if (entry.Definition != definition || entry.Prefab == null)
				continue;

			prefab = entry.Prefab;
			return true;
		}

		return false;

	}

}
