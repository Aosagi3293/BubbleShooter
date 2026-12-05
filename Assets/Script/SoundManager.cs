using UnityEngine;

public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance {get; private set;}

    private AudioSource audioSource;
    private AudioSource gameOverAudioSource;

    public AudioClip shootSound;
    public AudioClip stickingSound;
    public AudioClip popSound;
    public AudioClip gameOverSound;

    [SerializeField, Range(0f, 1f)] private float shootVolume = 1f;
    [SerializeField, Range(0f, 1f)] private float stickingVolume = 0.1f;
    [SerializeField, Range(0f, 1f)] private float popVolume = 1f;

    private void Awake()
    {
        if(Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        audioSource = GetComponent<AudioSource>();

        // ゲームオーバー音を通常SEと分け、再スタート時に個別停止できるようにする。
        gameOverAudioSource = gameObject.AddComponent<AudioSource>();
        gameOverAudioSource.playOnAwake = false;
        gameOverAudioSource.loop = false;
        gameOverAudioSource.spatialBlend = 0f;
    }

    // バブルの発射音
    public void ShootSound()
    {
        if (audioSource != null && shootSound != null)
        {
            audioSource.PlayOneShot(shootSound, shootVolume);
        }
    }

    // バブルの接地音
    public void StickingSound()
    {
        if (audioSource != null && stickingSound != null)
        {
            audioSource.PlayOneShot(stickingSound, stickingVolume);
        }
    }

    // バブルの消失音
    public void PopSound()
    {
        if (audioSource != null && popSound != null)
        {
            audioSource.PlayOneShot(popSound, popVolume);
        }
    }

    // ゲームオーバー音
    public void GameOverSound()
    {
        if (gameOverAudioSource == null || gameOverSound == null) return;

        gameOverAudioSource.Stop();
        gameOverAudioSource.clip = gameOverSound;
        gameOverAudioSource.Play();
    }

    // リスタート時にゲームオーバー音を途中で止める。
    public void StopGameOverSound()
    {
        if (gameOverAudioSource != null)
        {
            gameOverAudioSource.Stop();
            gameOverAudioSource.clip = null;
        }
    }

}
