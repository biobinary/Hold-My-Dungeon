using UnityEngine;

public readonly struct WorldTarget {
    
    public bool HasHit { get; }
    public Vector3 Position { get; }
    public Transform Object { get; }
    public Collider Collider { get; }
    
    public WorldTarget(RaycastHit hit) {
        Collider = hit.collider;
        HasHit = hit.collider != null;
        Position = HasHit ? hit.point : Vector3.zero;
		Object = HasHit ? hit.transform : null;
    }

    public WorldTarget(
        Collider collider, 
        Vector3 position, 
        Transform targetObject) {
        
        Collider = collider;
        HasHit = collider != null;
        Position = HasHit ? position : Vector3.zero;
        Object = HasHit ? targetObject : null;
    
    }

}
