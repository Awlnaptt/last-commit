using UnityEngine;

[System.Serializable]
public class PengaruhRhythm
{
    public int repeatsTambah = 0;     // + = pola lebih panjang, - = lebih pendek
    public float stepKali = 1f;       // < 1 = note lebih rapat
    public float bpm = 0f;            // 0 = pakai BPM bawaan menu
    public AudioClip lagu;            // kosong = lagu tidak diganti
    public float offset = 0f;         // offset beat pertama untuk lagu ini
}