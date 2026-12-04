using UnityEngine;

public class SoundCtrl : MonoBehaviour
{
	public int theSoundID;

	public float existTime;

	private AudioSource audioSource;

	private void Update()
	{
		existTime += Time.unscaledDeltaTime;
		AudioClip clip = audioSource != null ? audioSource.clip : null;
		if (clip == null || (existTime >= clip.length && !AudioListener.pause && !audioSource.isPlaying))
		{
			Die();
		}
	}

	private void Awake()
	{
		audioSource = GetComponent<AudioSource>();
	}

	private void Die()
	{
		GameAPP.sound.Remove(this);
		Object.Destroy(base.gameObject);
	}

	private void OnDestroy()
	{
		GameAPP.sound.Remove(this);
	}
}
