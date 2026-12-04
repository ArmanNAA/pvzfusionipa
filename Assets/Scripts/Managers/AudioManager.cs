using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
	private static AudioManager instance;

	private AudioSource audioSource;
	private readonly List<AudioSource> activeSources = new List<AudioSource>();

	public static AudioManager Instance
	{
		get
		{
			if (instance == null)
			{
				instance = Object.FindObjectOfType<AudioManager>();
				if (instance == null)
				{
					instance = new GameObject
					{
						name = "AudioManager"
					}.AddComponent<AudioManager>();
				}
			}
			return instance;
		}
	}

	private void Awake()
	{
		if (!TryGetComponent<AudioSource>(out audioSource))
		{
			audioSource = base.gameObject.AddComponent<AudioSource>();
		}
	}

	public void PlaySound(AudioClip clip, float volume = 1f, float pitch = 1f)
	{
		if (clip == null || !isActiveAndEnabled) return;
		StartCoroutine(PlaySoundCoroutine(clip, volume, pitch));
	}

	private IEnumerator PlaySoundCoroutine(AudioClip clip, float volume, float pitch)
	{
		AudioSource source = base.gameObject.AddComponent<AudioSource>();
		activeSources.Add(source);
		source.playOnAwake = false;
		source.clip = clip;
		source.volume = volume * GameAPP.gameSoundVolume;
		source.pitch = pitch;
		source.Play();
		yield return null;
		while (source != null && (source.isPlaying || AudioListener.pause))
		{
			yield return null;
		}
		activeSources.Remove(source);
		if (source != null) Object.Destroy(source);
	}

	private void OnDisable()
	{
		StopAllCoroutines();
		foreach (AudioSource source in activeSources)
		{
			if (source == null) continue;
			source.Stop();
			Object.Destroy(source);
		}
		activeSources.Clear();
	}
}
