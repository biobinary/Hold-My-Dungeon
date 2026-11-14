using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public struct ProjectileConfiguration {

    [Header("Flight Settings")]
    public float Speed;
    public float MaxLifetime;

    [Header("Damage Settings")]
    [SerializeField, Min(1)] public int BaseDamage;
    public DamageType DamageType;

    [Header("Status Effects")]
    public List<StatusEffectDefinition> StatusEffects;

}
