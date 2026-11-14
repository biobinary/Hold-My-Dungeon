using System;
using UnityEngine;

[Serializable]
public class AbilityAnimationData {

	[SerializeField] private string prepareState;
	[SerializeField] private string castState;

	public string PrepareState => prepareState;
	public string CastState => castState;

}