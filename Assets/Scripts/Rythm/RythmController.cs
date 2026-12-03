using System.Collections;
using UnityEngine;
using TMPro;

public class RhythmController : MonoBehaviour
{
    public PengaturanMenu[] pengaturanMenu;

    [Header("Pemain")]
    public GameObject player;

    [Header("Rhythm")]
    public GameObject rhythmStage;
    public GameObject rhythmCanvas;
    public NoteSpawner spawner;
    public Conductor conductor;
    public ScoreManager score;
    public TMP_Text orderLabel;       // opsional

    [Header("Jeda sebelum mulai")]
    public float jedaMulai = 1.5f;
    public TMP_Text teksHitungMundur; // opsional, taruh di dalam rhythmCanvas

    [Header("Pola otomatis (jika menu tidak punya pola manual)")]
    public float defaultBpm = 100f;
    public int motifNotes = 4;
    public int repeats = 2;
    public float step = 1f;

    [Header("Pengaruh upgrade ke rhythm")]
    public PengaruhRhythm mesinCepat = new PengaruhRhythm { repeatsTambah = -1 };
    public PengaruhRhythm mesinManual = new PengaruhRhythm { repeatsTambah = 1 };
    public PengaruhRhythm musikCepat = new PengaruhRhythm { bpm = 118f };
    public PengaruhRhythm musikAkustik = new PengaruhRhythm { bpm = 76f };

    [Header("Batas hasil (akurasi %)")]
    public float perfectThreshold = 85f;
    public float goodThreshold = 50f;

    public bool IsRunning { get; private set; }

    AudioClip laguDasar;
    float offsetDasar;
    MonoBehaviour[] playerScripts;
    bool finishing;

    void Start()
    {
        playerScripts = player.GetComponents<MonoBehaviour>();

        // Simpan lagu dasar rhythm (palmwine-party 104) supaya bisa dikembalikan tiap racikan.
        if (conductor.music != null) laguDasar = conductor.music.clip;
        offsetDasar = conductor.firstBeatOffset;

        if (teksHitungMundur != null) teksHitungMundur.text = "";
        SetRhythmVisible(false);
    }

    PengaruhRhythm PilihanMesin()
    {
        if (UpgradeManager.Instance == null) return null;
        string c = UpgradeManager.Instance.PilihanCabang("Mesin");
        return c == "A" ? mesinCepat : c == "B" ? mesinManual : null;
    }

    PengaruhRhythm PilihanMusik()
    {
        if (UpgradeManager.Instance == null) return null;
        string c = UpgradeManager.Instance.PilihanCabang("Musik");
        return c == "A" ? musikCepat : c == "B" ? musikAkustik : null;
    }

    PengaturanMenu CariPengaturan(string nama)
    {
        if (pengaturanMenu == null) return null;
        foreach (var s in pengaturanMenu)
            if (s != null && s.namaMenu == nama) return s;
        return null;
    }

    void SetRhythmVisible(bool on)
    {
        rhythmStage.SetActive(on);
        rhythmCanvas.SetActive(on);
    }

    public void StartRhythm()
    {
        if (IsRunning) return;

        Pesanan p = OrderManager.Instance.MulaiRacik();
        if (p == null) return;

        // Kembalikan ke lagu dasar dulu, lalu terapkan upgrade musik kalau ada
        if (conductor.music != null) conductor.music.clip = laguDasar;
        conductor.firstBeatOffset = offsetDasar;

        PatternData pola = p.menu.polaRitme as PatternData;

        if (pola == null)
        {
            PengaturanMenu s = CariPengaturan(p.menu.namaTampil);

            if (s != null && s.polaManual != null)
            {
                pola = s.polaManual;
            }
            else
            {
                float bpm = (s != null && s.bpm > 0f) ? s.bpm : defaultBpm;
                int motif = s != null ? Mathf.Max(2, s.motifNotes) : motifNotes;
                int rep = s != null ? Mathf.Max(1, s.repeats) : repeats;
                float stp = (s != null && s.step > 0f) ? s.step : step;
                int seed = (s != null && s.polaTetap) ? PatternGenerator.StableSeed(s.namaMenu) : -1;
                float variasi = s != null ? s.variasi : 0.25f;

                PengaruhRhythm mesin = PilihanMesin();
                PengaruhRhythm musik = PilihanMusik();

                if (mesin != null)
                {
                    rep = Mathf.Max(1, rep + mesin.repeatsTambah);
                    stp = Mathf.Max(0.25f, stp * mesin.stepKali);
                }
                if (musik != null)
                {
                    if (musik.bpm > 0f) bpm = musik.bpm;
                    if (musik.lagu != null && conductor.music != null)
                    {
                        conductor.music.clip = musik.lagu;
                        conductor.firstBeatOffset = musik.offset;
                    }
                }

                pola = PatternGenerator.Generate(bpm, motif, rep, stp, 4f, seed, variasi);
            }
        }

        if (pola == null || pola.notes == null || pola.notes.Length == 0 || pola.bpm <= 0f)
        {
            Debug.LogWarning("Pola untuk " + p.menu.namaTampil + " tidak valid, memakai pola cadangan.");
            pola = PatternGenerator.Generate(defaultBpm > 0f ? defaultBpm : 100f, 4, 2, 1f);
        }

        spawner.pattern = pola;
        Debug.Log("Menu: " + p.menu.namaTampil + " | note: " + pola.notes.Length + " | bpm: " + pola.bpm);

        // Mulai rhythm
        IsRunning = true;
        finishing = false;
        foreach (var s in playerScripts) s.enabled = false;
        SetRhythmVisible(true);
        score.ResetAll();
        StartCoroutine(MulaiSetelahJeda());
    }

    IEnumerator MulaiSetelahJeda()
    {
        float sisa = jedaMulai;
        while (sisa > 0f)
        {
            if (teksHitungMundur != null)
                teksHitungMundur.text = Mathf.CeilToInt(sisa).ToString();
            sisa -= Time.deltaTime;
            yield return null;
        }

        if (teksHitungMundur != null) teksHitungMundur.text = "";
        spawner.Begin();
    }

    void Update()
    {
        if (IsRunning && !finishing && score.coffeeReady)
            StartCoroutine(Finish());
    }

    IEnumerator Finish()
    {
        finishing = true;
        yield return new WaitForSeconds(3f);

        conductor.Stop();
        SetRhythmVisible(false);
        foreach (var s in playerScripts) s.enabled = true;

        HasilRacik hasil = HasilRacik.Miss;
        if (score.lastAccuracy >= perfectThreshold) hasil = HasilRacik.Perfect;
        else if (score.lastAccuracy >= goodThreshold) hasil = HasilRacik.Good;

        score.coffeeReady = false;
        OrderManager.Instance.SelesaiRacik(hasil);
        IsRunning = false;
    }
}