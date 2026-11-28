using System;
using System.Collections.Generic;

public class ObservableState<T> {

	private T m_value;

	public event Action<T, T> OnValueChanged;

	public T Value => m_value;

	public ObservableState(T initialValue = default) {
		m_value = initialValue;
	}

	protected void SetValue(T value) {

		if (EqualityComparer<T>.Default.Equals(m_value, value))
			return;

		T previousValue = m_value;

		m_value = value;

		OnValueChanged?.Invoke(previousValue, m_value);

	}

}