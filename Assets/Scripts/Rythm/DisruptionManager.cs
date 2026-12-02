using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public enum TipeGangguan { Tidak, ListrikPadam, Petir, PelangganRewel }

public class DisruptionManager : MonoBehaviour
{
    public static DisruptionManager Instance { get; private set; }

    [Header("Referensi")]
    public RhythmController rhythm;
    public Conductor conductor;
    public Image blackoutPanel;
    public Image kilatPanel;
    public TMP_Text peringatanText;
    public Light[] lampu;                 // kosong = semua lampu non-directional
    public AudioSource gunturSource;      // opsional
    public AudioClip gunturClip;          // opsional

    [Header("Aturan")]
    public float jendelaMulai = 0.3f;
    public float jendelaAkhir = 0.8f;
    public Vector2 durasi = new Vector2(15f, 30f);
    public float lamaPeringatan = 2.5f;
    public bool padamSebelumnya;

    [Header("Efek")]
    [Range(0f, 1f)] public float gelapPadam = 0.82f;
    [Range(0f, 1f)] public float lampuSaatPadam = 0.15f;
    public float pengaliPerfectRewel = 0.75f;
    public float pengaliGoodRewel = 0.9f;

    [Header("Uji (matikan sebelum build)")]
    public bool izinkanUji = true;
    public KeyCode tombolPadam = KeyCode.F8;
    public KeyCode tombolPetir = KeyCode.F9;
    public KeyCode tombolRewel = KeyCode.F10;

    class Jadwal
    {
        public TipeGangguan tipe;
        public float mulai, akhir;
        public bool diperingatkan, aktif, selesai;
    }

    readonly List<Jadwal> jadwal = new List<Jadwal>();
    float[] intensitasAsli;
    float timerKilat, kilatAlpha, duckSisa, peringatanSisa;
    readonly float[] ujiSisa = new float[4];
    bool ducked;

    public float PengaliPerfect => Ada(TipeGangguan.PelangganRewel) ? pengaliPerfectRewel : 1f;
    public float PengaliGood => Ada(TipeGangguan.PelangganRewel) ? pengaliGoodRewel : 1f;

    public bool Ada(TipeGangguan t)
    {
        if (ujiSisa[(int)t] > 0f) return true;
        foreach (var j in jadwal)
            if (j.aktif && j.tipe == t) return true;
        return false;
    }

    void Awake() { Instance = this; }

    void Start()
    {
        if (lampu == null || lampu.Length == 0)
        {
            var semua = FindObjectsByType<Light>(FindObjectsSortMode.None);
            var daftar = new List<Light>();
            foreach (var l in semua)
                if (l.type != LightType.Directional) daftar.Add(l);
            lampu = daftar.ToArray();
        }
        intensitasAsli = new float[lampu.Length];
        for (int i = 0; i < lampu.Length; i++) intensitasAsli[i] = lampu[i].intensity;

        var dm = DayManager.Instance;
        if (dm != null)
        {
            dm.OnShiftMulai += Rencanakan;
            dm.OnShiftSelesai += Bersihkan;
            dm.OnHariDiulang += Bersihkan;
        }
    }

    void OnDestroy()
    {
        var dm = DayManager.Instance;
        if (dm == null) return;
        dm.OnShiftMulai -= Rencanakan;
        dm.OnShiftSelesai -= Bersihkan;
        dm.OnHariDiulang -= Bersihkan;
    }

    void Rencanakan(int hari)
    {
        jadwal.Clear();
        var dm = DayManager.Instance;
        int hariIni = dm.HariIni;

        int n = hariIni <= 1 ? 0 : hariIni == 2 ? 1 : hariIni == 3 ? Random.Range(1, 3) : 2;
        float total = dm.durasiShift;
        float a = jendelaMulai * total, b = jendelaAkhir * total;
        float seg = (b - a) / Mathf.Max(1, n);

        for (int i = 0; i < n; i++)
        {
            float d = Random.Range(durasi.x, durasi.y);
            float mulai = hariIni >= 5
                ? Random.Range(a, Mathf.Max(a, b - d))
                : a + i * seg + Random.Range(0f, Mathf.Max(0f, seg - d));

            jadwal.Add(new Jadwal
            {
                tipe = (TipeGangguan)Random.Range(1, 4),
                mulai = mulai,
                akhir = mulai + d
            });
        }
    }

    void Bersihkan(int hari)
    {
        jadwal.Clear();
    }

    void Peringatan(TipeGangguan t)
    {
        if (SfxPlayer.Instance != null) SfxPlayer.Play(SfxPlayer.Instance.peringatan);
        if (peringatanText == null) return;
        peringatanText.text =
            t == TipeGangguan.ListrikPadam ? "Lampu berkedip... listrik mau padam!" :
            t == TipeGangguan.Petir ? "Terdengar guntur dari jauh..." :
            "Ada pelanggan yang tampak tidak sabar...";
        peringatanSisa = 3f;
    }

    void PicuUji(TipeGangguan t)
    {
        int i = (int)t;
        if (ujiSisa[i] > 0f)
        {
            ujiSisa[i] = 0f;   // tekan lagi = batalkan
            return;
        }
        ujiSisa[i] = 20f;
        Peringatan(t);
    }

    void Update()
    {
        if (izinkanUji)
        {
            if (Input.GetKeyDown(tombolPadam)) PicuUji(TipeGangguan.ListrikPadam);
            if (Input.GetKeyDown(tombolPetir)) PicuUji(TipeGangguan.Petir);
            if (Input.GetKeyDown(tombolRewel)) PicuUji(TipeGangguan.PelangganRewel);
        }
        for (int i = 0; i < ujiSisa.Length; i++)
            if (ujiSisa[i] > 0f) ujiSisa[i] -= Time.deltaTime;

        var dm = DayManager.Instance;
        if (dm != null && dm.Fase == FaseHari.Shift)
        {
            float t = dm.ProgresShift * dm.durasiShift;
            foreach (var j in jadwal)
            {
                if (j.selesai) continue;
                if (!j.diperingatkan && t >= j.mulai - lamaPeringatan)
                {
                    j.diperingatkan = true;
                    Peringatan(j.tipe);
                }
                if (!j.aktif && t >= j.mulai && t < j.akhir) j.aktif = true;
                if (j.aktif && t >= j.akhir) { j.aktif = false; j.selesai = true; }
            }
        }

        TerapkanEfek();

        if (peringatanSisa > 0f)
        {
            peringatanSisa -= Time.deltaTime;
            if (peringatanSisa <= 0f && peringatanText != null) peringatanText.text = "";
        }
    }

    void TerapkanEfek()
    {
        bool padam = Ada(TipeGangguan.ListrikPadam);
        if (padam != padamSebelumnya)
        {
            if (SfxPlayer.Instance != null)
                SfxPlayer.Play(padam ? SfxPlayer.Instance.listrikPadam : SfxPlayer.Instance.listrikNyala);
            padamSebelumnya = padam;
        }
        bool petir = Ada(TipeGangguan.Petir);
        bool lagiRhythm = rhythm != null && rhythm.IsRunning;

        // Lampu kedai
        float target = padam ? lampuSaatPadam : 1f;
        for (int i = 0; i < lampu.Length; i++)
            if (lampu[i] != null)
                lampu[i].intensity = Mathf.Lerp(lampu[i].intensity, intensitasAsli[i] * target, Time.deltaTime * 6f);

        // Layar gelap (hanya saat rhythm)
        if (blackoutPanel != null)
        {
            float a = Mathf.Lerp(blackoutPanel.color.a, padam && lagiRhythm ? gelapPadam : 0f, Time.deltaTime * 6f);
            SetAlpha(blackoutPanel, a);
        }

        // Petir
        if (petir)
        {
            timerKilat -= Time.deltaTime;
            if (timerKilat <= 0f)
            {
                timerKilat = Random.Range(2f, 4f);
                kilatAlpha = 0.9f;
                duckSisa = 0.6f;
                if (SfxPlayer.Instance != null) SfxPlayer.Play(SfxPlayer.Instance.guntur);
            }
        }
        kilatAlpha = Mathf.MoveTowards(kilatAlpha, 0f, Time.deltaTime * 3f);
        if (kilatPanel != null) SetAlpha(kilatPanel, kilatAlpha);

        // Musik mengecil sesaat saat guntur
        if (conductor != null && conductor.music != null)
        {
            if (duckSisa > 0f)
            {
                duckSisa -= Time.deltaTime;
                conductor.music.volume = 0.3f;
                ducked = true;
            }
            else if (ducked)
            {
                conductor.music.volume = 1f;
                ducked = false;
            }
        }
    }

    static void SetAlpha(Image img, float a)
    {
        Color c = img.color;
        c.a = a;
        img.color = c;
    }
}