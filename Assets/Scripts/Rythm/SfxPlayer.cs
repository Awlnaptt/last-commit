using UnityEngine;

public class SfxPlayer : MonoBehaviour
{
    public static SfxPlayer Instance { get; private set; }

    public AudioSource source;
    [Range(0f, 1f)] public float volume = 0.8f;

    [Header("Rhythm")]
    public AudioClip perfect;
    public AudioClip good;
    public AudioClip miss;

    [Header("Gangguan")]
    public AudioClip guntur;
    public AudioClip listrikPadam;
    public AudioClip listrikNyala;
    public AudioClip peringatan;
    public AudioClip rewel;

    void Awake()
    {
        Instance = this;
        if (source == null) source = GetComponent<AudioSource>();
    }

    public static void Play(AudioClip c, float v = 1f)
    {
        if (Instance == null || c == null || Instance.source == null) return;
        Instance.source.PlayOneShot(c, Instance.volume * v);
    }

    public void Hit(string result)
    {
        Play(result == "Perfect" ? perfect : result == "Good" ? good : miss);
    }
}