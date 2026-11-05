using UnityEngine;

public readonly struct WorldTarget {
    
    public bool HasHit { get; }
    public Vector3 Position { get; }
    public Transform Object { get; }
    
    public WorldTarget(RaycastHit hit) {
        HasHit = hit.collider != null;
        Position = HasHit ? hit.point : Vector3.zero;
		Object = HasHit ? hit.transform : null;
    }

}
