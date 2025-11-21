using UnityEngine;

public class SFXManager : MonoBehaviour
{
    public static SFXManager instance;

    public AudioSource audioSource;       // AudioSource untuk SFX
    public AudioClip fireSFX;
    public AudioClip waterSFX;
    public AudioClip airSFX;
    public AudioClip earthSFX;
    public AudioClip lightningSFX;

    void Awake()
    {
        if (instance == null)
            instance = this;
        else
            Destroy(gameObject);
    }

    public void PlayFire() { PlaySFX(fireSFX); }
    public void PlayWater() { PlaySFX(waterSFX); }
    public void PlayAir() { PlaySFX(airSFX); }
    public void PlayEarth() { PlaySFX(earthSFX); }
    public void PlayLightning() { PlaySFX(lightningSFX); }

    void PlaySFX(AudioClip clip)
    {
        if (clip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clip);
        }
    }
}
