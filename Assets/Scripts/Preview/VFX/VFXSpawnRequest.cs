using UnityEngine;

public readonly struct VFXSpawnRequest {

	public GameObject Prefab { get; }
	public Vector3 Position { get; }
	public Quaternion Rotation { get; }
	public Vector3 Scale { get; }
	public Transform Parent { get; }

	public VFXSpawnRequest(
		GameObject prefab,
		Vector3 position,
		Quaternion rotation,
		Vector3 scale,
		Transform parent = null) {
		
		Prefab = prefab;
		Position = position;
		Rotation = rotation;
		Scale = scale;
		Parent = parent;

	}

}
