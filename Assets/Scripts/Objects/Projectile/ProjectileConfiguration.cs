using UnityEngine;

[System.Serializable]
public struct ProjectileConfiguration {

    [Header("Flight Settings")]
    public float Speed;
    public float MaxLifetime;
    public LayerMask CollisionLayers;

}
