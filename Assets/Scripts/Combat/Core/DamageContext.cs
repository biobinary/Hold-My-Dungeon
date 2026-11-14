public enum DamageType {
	None = 0,
	Physical = 1,
    Fire = 2,
    Ice = 3
}

public class DamageContext {
    
    public Unit Source {  get; }
    public Unit Target { get; }

    public DamageType Type { get; }
    public bool IsProjectile { get; }

    public float Damage { get; set; }

    public DamageContext(
        Unit source,
        Unit target,
		DamageType type,
		float baseDamage,
		bool isProjectile) {
        
        Source = source;
        Target = target;

        Type = type;
        IsProjectile = isProjectile;

        Damage = baseDamage;

    }

}
