using System;
using System.Collections.Generic;
using UnityEngine;

public enum AbilityVFXPhase {
	Prepare,
	Cast,
	Release,
	Impact
}

public enum AbilityVFXSpawnPoint {
	Caster,
	RightHand,
	HitPoint,
	LeftHand
}

[Serializable]
public sealed class AbilityVFXEntry {
	public AbilityVFXPhase Phase;
	public GameObject Prefab;
	public AbilityVFXSpawnPoint SpawnPoint;
	public bool FollowAnchor;
	public bool KeepPrefabRotation;
}


[CreateAssetMenu(fileName = "AbilityVFXProfile", menuName = "Ability/VFX Profile")]
public class AbilityVFXProfile : ScriptableObject {

	[SerializeField]
	private List<AbilityVFXEntry> m_entries = new();

	public IReadOnlyList<AbilityVFXEntry> Entries => m_entries;

}
