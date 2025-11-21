using System.Collections.Generic;
using UnityEngine;

public class MusicManager : MonoBehaviour
{
    public static MusicManager instance;
    public AudioSource audioSource; 

    [Header("Audio Source (will play BGM)")]
    public AudioSource source;

    [Header("Level music clips (index 0 = level 1)")]
    public List<AudioClip> levelMusic = new List<AudioClip>();

    void Awake()
    {
        // Singleton pattern
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);

            // Ensure there is an AudioSource
            if (source == null)
            {
                source = gameObject.AddComponent<AudioSource>();
                source.loop = true;
                source.playOnAwake = false;
            }
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Play the clip assigned to given level (1-based level index).
    /// This will immediately switch the music (no crossfade).
    /// </summary>
    public void PlayLevelMusic(int level)
    {
        if (levelMusic == null || levelMusic.Count == 0 || source == null)
            return;

        int idx = Mathf.Clamp(level - 1, 0, levelMusic.Count - 1);
        AudioClip clip = levelMusic[idx];

        if (clip == null)
            return;

        // If already playing the requested clip, do nothing
        if (source.clip == clip && source.isPlaying)
            return;

        source.clip = clip;
        source.Play();
    }

    /// <summary>
    /// Stop BGM (optional)
    /// </summary>
    public void StopMusic()
    {
        if (source != null) source.Stop();
    }

    public void PauseMusic()
    {
        if (audioSource != null && audioSource.isPlaying)
            audioSource.Pause();
    }

    public void UnpauseMusic()
    {
        if (audioSource != null && !audioSource.isPlaying)
            audioSource.UnPause();
    }

}
