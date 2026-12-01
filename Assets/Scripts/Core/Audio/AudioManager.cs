using System.Collections;
using UnityEngine;
using Sisus.Init;

[Service(LoadScene = "PreloadScene")]
public class AudioManager : MonoBehaviour {

	[Header("Config")]
	[SerializeField] private SoundLibrary m_library;
	[SerializeField] private int m_poolSize = 10;
	[SerializeField] private float m_musicFadeDuration = 1.5f;

	private AudioSource[] m_pool;
	private int m_poolIndex;

	private AudioSource m_musicA, m_musicB;
	private bool m_usingA = true;
	private AudioClip m_currentMusicClip;

	private bool m_musicEnabled = true;
	private bool m_sfxEnabled = true;

	private float m_musicVolume = 0.3f;
	private float m_sfxVolume = 1.0f;

	public bool IsMusicEnabled => m_musicEnabled;
	public bool IsSFXEnabled => m_sfxEnabled;
	public float MusicVolume => m_musicVolume;
	public float SFXVolume => m_sfxVolume;

	void Awake() {
		BuildPool();
		BuildMusicSources();
	}

	void BuildPool() {

		m_pool = new AudioSource[m_poolSize];

		for (int i = 0; i < m_poolSize; i++) {

			var go = new GameObject($"SFX_{i}");
			go.transform.SetParent(transform);

			m_pool[i] = go.AddComponent<AudioSource>();
			m_pool[i].playOnAwake = false;

		}

	}

	AudioSource GetSource() {
		var src = m_pool[m_poolIndex];
		m_poolIndex = (m_poolIndex + 1) % m_pool.Length;
		return src;
	}

	public void Play(string id, bool forcedPlay = false) {

		if (!m_sfxEnabled && !forcedPlay)
			return;

		if (m_library == null) {
			Debug.LogWarning("[Audio] Sound library is not assigned");
			return;
		}

		var entry = m_library.Get(id);
		if (!IsValidEntry(entry)) {
			Debug.LogWarning($"[Audio] '{id}' not found");
			return;
		}

		var src = GetSource();
		Configure(src, entry, null);

		src.Play();

	}

	public void PlayAt(string id, Vector3 position) {

		if (!m_sfxEnabled)
			return;

		if (m_library == null) {
			Debug.LogWarning("[Audio] Sound library is not assigned");
			return;
		}

		var entry = m_library.Get(id);
		if (!IsValidEntry(entry)) {
			Debug.LogWarning($"[Audio] '{id}' not found");
			return;
		}

		var src = GetSource();
		src.transform.position = position;

		Configure(src, entry, position);

		src.Play();

	}

	public void PlayAttached(string id, Transform target) {

		if (!m_sfxEnabled)
			return;

		if (m_library == null) {
			Debug.LogWarning("[Audio] Sound library is not assigned");
			return;
		}

		var entry = m_library.Get(id);
		if (!IsValidEntry(entry))
			return;

		var src = GetSource();
		src.transform.SetParent(target);
		src.transform.localPosition = Vector3.zero;

		Configure(src, entry, target.position);

		src.Play();

		StartCoroutine(DetachWhenDone(src, target));

	}

	IEnumerator DetachWhenDone(AudioSource src, Transform original) {
		yield return new WaitForSeconds(src.clip.length / Mathf.Abs(src.pitch) + 0.1f);
		src.transform.SetParent(transform);
	}

	bool IsValidEntry(SoundLibrary.SoundEntry entry) {
		return entry != null && entry.clips != null && entry.clips.Length > 0;
	}

	void Configure(AudioSource src, SoundLibrary.SoundEntry entry, Vector3? position) {

		src.clip = entry.clips[Random.Range(0, entry.clips.Length)];
		src.volume = entry.volume * m_sfxVolume;
		src.pitch = Random.Range(entry.pitchMin, entry.pitchMax);

		if (entry.spatial && position.HasValue) {
			src.spatialBlend = 0.7f;
			src.rolloffMode = AudioRolloffMode.Logarithmic;
			src.maxDistance = entry.maxDistance;
			src.minDistance = 6f;

		} else {
			src.spatialBlend = 0f;

		}

	}

	void BuildMusicSources() {
		m_musicA = CreateMusicSource("MusicA");
		m_musicB = CreateMusicSource("MusicB");
	}

	AudioSource CreateMusicSource(string name) {

		var go = new GameObject(name);
		go.transform.SetParent(transform);

		var src = go.AddComponent<AudioSource>();
		src.loop = true;
		src.volume = 0f;
		src.playOnAwake = false;

		return src;

	}

	public void PlayMusic(AudioClip clip, bool fade = true, float volume = 0.3f) {

		if (clip == m_currentMusicClip)
			return;

		if (volume >= 0f)
			m_musicVolume = Mathf.Clamp01(volume);

		m_currentMusicClip = clip;

		var next = m_usingA ? m_musicB : m_musicA;
		var current = m_usingA ? m_musicA : m_musicB;

		next.clip = clip;
		next.Play();

		StopAllCoroutines();

		if (!m_musicEnabled) {
			current.Stop();
			current.volume = 0f;
			next.volume = 0f;
			next.Pause();

		} else if (fade)
			StartCoroutine(CrossFade(current, next, m_musicFadeDuration));

		else {
			current.Stop();
			current.volume = 0f;
			next.volume = m_musicVolume;

		}

		m_usingA = !m_usingA;

	}

	public bool ToggleMusic(bool fade = true) {
		SetMusicEnabled(!m_musicEnabled, fade);
		return m_musicEnabled;
	}

	public void SetMusicEnabled(bool enabled, bool fade = true) {

		if (m_musicEnabled == enabled)
			return;

		m_musicEnabled = enabled;

		var current = m_usingA ? m_musicA : m_musicB;

		if (m_musicEnabled) {

			if (current.clip == null)
				return;

			current.UnPause();
			if (!current.isPlaying)
				current.Play();

			if (fade)
				StartCoroutine(FadeIn(current, m_musicFadeDuration));
			else
				current.volume = m_musicVolume;

		} else {
			if (fade)
				StartCoroutine(FadeOutAndPause(current, m_musicFadeDuration));
			else {
				current.volume = 0f;
				current.Pause();
			}
		}

	}

	public bool ToggleSFX() {
		SetSFXEnabled(!m_sfxEnabled);
		return m_sfxEnabled;
	}

	public void SetSFXEnabled(bool enabled, bool stopSFXImmediate = true) {

		m_sfxEnabled = enabled;

		if (!m_sfxEnabled) {

			if (stopSFXImmediate) {

				foreach (var src in m_pool)
					src.Stop();

			}

		}

	}

	public void SetMusicVolume(float volume) {

		m_musicVolume = Mathf.Clamp01(volume);

		if (!m_musicEnabled)
			return;

		var current = m_usingA ? m_musicA : m_musicB;
		if (current.isPlaying)
			current.volume = m_musicVolume;

	}

	public void SetSFXVolume(float volume) {

		m_sfxVolume = Mathf.Clamp01(volume);

		foreach (var src in m_pool)
			if (src.isPlaying)
				src.volume = m_sfxVolume;

	}

	public void ResetMusic(bool fade = true) {

		if (m_currentMusicClip == null) return;

		var clip = m_currentMusicClip;
		m_currentMusicClip = null;

		PlayMusic(clip, fade);

	}

	public void StopMusic(bool fade = true) {

		var current = m_usingA ? m_musicA : m_musicB;
		m_currentMusicClip = null;

		if (fade)
			StartCoroutine(FadeOut(current, m_musicFadeDuration));

		else {
			current.Stop();
			current.volume = 0f;
		}

	}

	IEnumerator CrossFade(AudioSource from, AudioSource to, float duration) {

		float startVol = from.volume;
		float t = 0f;

		while (t < duration) {

			t += Time.unscaledDeltaTime;

			float pct = t / duration;
			from.volume = Mathf.Lerp(startVol, 0f, pct);
			to.volume = Mathf.Lerp(0f, m_musicVolume, pct);

			yield return null;

		}

		from.Stop();
		from.volume = 0f;
		to.volume = m_musicVolume;

	}

	IEnumerator FadeIn(AudioSource src, float duration) {

		float t = 0f;
		src.volume = 0f;

		while (t < duration) {

			t += Time.unscaledDeltaTime;
			src.volume = Mathf.Lerp(0f, m_musicVolume, t / duration);

			yield return null;

		}

		src.volume = m_musicVolume;

	}

	IEnumerator FadeOutAndPause(AudioSource src, float duration) {

		float startVol = src.volume;
		float t = 0f;

		while (t < duration) {

			t += Time.unscaledDeltaTime;
			src.volume = Mathf.Lerp(startVol, 0f, t / duration);

			yield return null;

		}

		src.volume = 0f;
		src.Pause();

	}

	IEnumerator FadeOut(AudioSource src, float duration) {

		float startVol = src.volume;
		float t = 0f;

		while (t < duration) {

			t += Time.unscaledDeltaTime;
			src.volume = Mathf.Lerp(startVol, 0f, t / duration);

			yield return null;

		}

		src.Stop();
		src.volume = 0f;

	}

}
