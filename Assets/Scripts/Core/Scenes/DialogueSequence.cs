using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Dialogue/Sequence", fileName = "DialogueSequence")]
public sealed class DialogueSequence : ScriptableObject {

	[Serializable]
	public struct Line {
		[SerializeField] private string m_speaker;
		[SerializeField, TextArea(2, 6)] private string m_text;

		public string Speaker => m_speaker;
		public string Text => m_text;
	}

	[SerializeField] private Line[] m_lines = Array.Empty<Line>();

	public int Count => m_lines.Length;

	public Line GetLine(int index) {
		return m_lines[index];
	}

}
