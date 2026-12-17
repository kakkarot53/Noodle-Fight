using UnityEngine;

public class AudioManager : MonoBehaviour
{
    [Header("audio sources")]
    [SerializeField]
    AudioSource bgmSource;
    [SerializeField]
    AudioSource sfxSource;

    [Header("BGM Clips")]
    public AudioClip mainBGM;

    [Header("SFX Clips")]
    public AudioClip startSFX;
    public AudioClip finishSFX;
    public AudioClip hitSFX;
    public AudioClip healSFX;
    public AudioClip cdSFX;


    private void Start()
    {
        bgmSource.clip = mainBGM;
        bgmSource.Play();
    }

    public void playSFX(AudioClip sfx)
    {
        sfxSource.PlayOneShot(sfx);
    }
}
