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
	Caster = 0,
	RightHand = 1,
	HitPoint = 2,
	LeftHand = 3,
	Sword = 4,
	CasterBody = 5
}

[Serializable]
public sealed class AbilityVFXEntry {
	
	public AbilityVFXPhase Phase;
	public GameObject Prefab;
	public AbilityVFXSpawnPoint SpawnPoint;
	
	public bool FollowAnchor;
	public bool KeepPrefabRotation;

	[Header("Scaling")]
	public bool ScaleToAreaRadius;
	[Min(0f), Tooltip("Prefab radius at its authored scale, in world units.")]
	public float ReferenceRadius;

}


[CreateAssetMenu(fileName = "AbilityVFXProfile", menuName = "Ability/VFX Profile")]
public class AbilityVFXProfile : ScriptableObject {

	[SerializeField]
	private List<AbilityVFXEntry> m_entries = new();

	public IReadOnlyList<AbilityVFXEntry> Entries => m_entries;

}
