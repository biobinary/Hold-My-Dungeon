using System;
using System.Collections.Generic;
using UnityEngine;

public enum DamageType {
	None = 0,
    Fire = 2,
    Ice = 3
}

public readonly struct DamageTransfer {
	
	public Unit Target { get; }
	public int Amount { get; }

	public DamageTransfer(Unit target, int amount) {
		Target = target;
		Amount = amount;
	}

}

public class DamageContext {

	internal event Action DamageWillApply;
	
	public Unit Source { get; }
	public Unit Target { get; }

	public DamageType Type { get; }
	public bool IsProjectile { get; }
	public bool IsTransferred { get; }

	public float Damage { get; set; }

	private readonly List<DamageTransfer> m_transfers = new();

	public IReadOnlyList<DamageTransfer> Transfers => m_transfers;

	public DamageContext(
		Unit source,
		Unit target,
		DamageType type,
		float baseDamage,
		bool isProjectile,
		bool isTransferred = false) {

		Source = source;
		Target = target;

		Damage = baseDamage;
		Type = type;
		IsProjectile = isProjectile;
		IsTransferred = isTransferred;

	}

	internal void CompleteDamageApplication(bool willApply) {
	
		Action onDamageWillApply = DamageWillApply;
		DamageWillApply = null;
		
		if (willApply)
			onDamageWillApply?.Invoke();
	
	}

	public void TransferDamage(Unit receiver, float percentage) {

		if (IsTransferred)
			return;

		if (receiver == null)
			return;

		if (!receiver.IsAlive || receiver.IsKnockdown || !receiver.IsOnGrid)
			return;

		if (receiver == Target)
			return;

		float ratio = Mathf.Clamp01(percentage);

		int availableDamage = Mathf.Max(
			0, Mathf.FloorToInt(Damage)
		);

		int transferAmount = Mathf.FloorToInt(
			availableDamage * ratio
		);

		if (transferAmount <= 0)
			return;

		Damage -= transferAmount;

		m_transfers.Add(
			new DamageTransfer(receiver, transferAmount)
		);
	
	}

}
