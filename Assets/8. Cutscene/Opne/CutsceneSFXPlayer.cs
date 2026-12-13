using UnityEngine;

public class CutsceneSFXPlayer : MonoBehaviour
{
    [SerializeField] private AudioSource sfxSource;

    // Animation Event에서 호출할 함수 (AudioClip을 인자로 받음)
    public void PlaySFX(AudioClip clip)
    {
        if (clip != null && sfxSource != null)
        {
            sfxSource.PlayOneShot(clip);
        }
    }
}