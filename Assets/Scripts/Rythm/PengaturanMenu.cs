using UnityEngine;

[System.Serializable]
public class PengaturanMenu
{
    public string namaMenu;           // sama persis dengan "Nama Tampil" di aset menu
    public PatternData polaManual;    // opsional, kalau diisi dipakai ini
    public float bpm = 100f;          // isi sama dengan BPM lagu
    public int motifNotes = 4;
    public int repeats = 2;
    public float step = 1f;
    public bool polaTetap = true;
    [Range(0f, 1f)] public float variasi = 0.25f;
}