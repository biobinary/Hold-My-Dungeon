using UnityEngine;

[CreateAssetMenu(
    fileName = "Burning", 
    menuName = "Combat/Status Effects/Burning")]
public class BurningStatusEffect : StatusEffectDefinition {

	[Header("Burning Settings")]
    [SerializeField] private int m_damagePerTurn = 2;

	public override void OnTurnStart(StatusEffectInstance effect) {

		if (effect.Owner == null)
			return;

		UnitHealth health = effect.Owner.UnitHealth;
		if (health == null) 
			return;

		int damage = m_damagePerTurn;
		health.TakeDamage(damage);

	}

}
