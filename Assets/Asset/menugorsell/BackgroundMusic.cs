using UnityEngine;

public class BackgroundMusic : MonoBehaviour
{
    public static BackgroundMusic Instance { get; private set; }

    private const string VolumePrefKey = "COD_MusicVolume";
    private const string MutePrefKey = "COD_MusicMuted";

    private AudioSource audioSource;
    private float volume = 0.6f;
    private bool isMuted = false;

    private bool musicStarted = false;

    public float Volume => volume;
    public bool IsMuted => isMuted;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            audioSource = GetComponent<AudioSource>();
            if (audioSource != null)
            {
                audioSource.playOnAwake = false;
                audioSource.Stop();
            }
            LoadSettings();
            ApplyAudioSettings();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void StartMusicIfNotPlaying()
    {
        musicStarted = true;
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        if (audioSource == null || audioSource.clip == null) return;
        ApplyAudioSettings();
        if (!audioSource.isPlaying)
        {
            audioSource.Play();
        }
    }

    private void LoadSettings()
    {
        volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumePrefKey, 0.6f));
        isMuted = PlayerPrefs.GetInt(MutePrefKey, 0) == 1;
    }

    public void SetVolume(float newVolume)
    {
        volume = Mathf.Clamp01(newVolume);
        PlayerPrefs.SetFloat(VolumePrefKey, volume);
        PlayerPrefs.Save();
        ApplyAudioSettings();
    }

    public void SetMuted(bool muted)
    {
        isMuted = muted;
        PlayerPrefs.SetInt(MutePrefKey, isMuted ? 1 : 0);
        PlayerPrefs.Save();
        ApplyAudioSettings();
    }

    public void ToggleMute()
    {
        SetMuted(!isMuted);
    }

    private void ApplyAudioSettings()
    {
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        if (audioSource == null) return;

        audioSource.loop = true;
        audioSource.volume = volume;
        audioSource.mute = isMuted;
        if (musicStarted && audioSource.clip != null && !audioSource.isPlaying)
        {
            audioSource.Play();
        }
    }
}
