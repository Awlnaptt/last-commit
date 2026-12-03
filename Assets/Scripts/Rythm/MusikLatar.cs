using UnityEngine;

// Musik latar di luar rhythm. Dua lagu, pindah halus (crossfade) sesuai suasana:
//   musikMalam -> menu utama, intro, rekap malam (fase Malam), ending (fase Selesai)
//   musikKedai -> pagi (persiapan) dan shift (sela antar pesanan)
// Saat rhythm berjalan, musik latar disenyapkan karena lagu rhythm (Conductor) yang berbunyi,
// lalu kembali pelan-pelan setelah rhythm selesai.
//
// PASANG: buat objek kosong "MusikLatar" di scene Kedai, tambahkan script ini,
// isi dua klip, lalu seret RhythmController. AudioSource dibuat otomatis lewat kode.
public class MusikLatar : MonoBehaviour
{
    [Header("Lagu")]
    public AudioClip musikKedai;      // overcast-cafe
    public AudioClip musikMalam;      // alex-morgan lofi rainy night

    [Header("Volume")]
    [Range(0f, 1f)] public float volumeKedai = 0.45f;
    [Range(0f, 1f)] public float volumeMalam = 0.5f;
    [Tooltip("Detik untuk pindah dari satu lagu ke lagu lain")]
    public float lamaCrossfade = 2.5f;
    [Tooltip("Detik untuk menyenyapkan musik saat rhythm mulai (dan memulihkannya setelah selesai)")]
    public float lamaSenyapRhythm = 0.6f;

    [Header("Referensi")]
    public RhythmController rhythm;   // kosong = dicari otomatis
    public Conductor conductor;       // kosong = dicari otomatis

    readonly AudioSource[] src = new AudioSource[2];
    readonly float[] fade = new float[2];
    int cur;
    AudioClip klipAktif;
    float gain = 1f;

    void Awake()
    {
        for (int i = 0; i < 2; i++)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.loop = true;
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.volume = 0f;
            src[i] = s;
        }
    }

    void Start()
    {
        if (rhythm == null) rhythm = FindFirstObjectByType<RhythmController>();
        if (conductor == null) conductor = FindFirstObjectByType<Conductor>();

        // RhythmController mematikan SEMUA script di objek Player saat rhythm mulai.
        // Kalau script ini ada di Player (atau anaknya), musik latar ikut membeku dan bercampur.
        if (rhythm != null && rhythm.player != null &&
            (transform == rhythm.player.transform || transform.IsChildOf(rhythm.player.transform)))
        {
            Debug.LogError("[MusikLatar] Script ini ada di Player atau anak Player. " +
                           "Pindahkan ke objek kosong sendiri di root scene.", this);
        }

        if (conductor != null && conductor.music != null &&
            (conductor.music.clip == musikKedai || conductor.music.clip == musikMalam))
        {
            Debug.LogWarning("[MusikLatar] AudioSource Conductor berisi lagu latar. " +
                             "Isi dengan lagu rhythm (palmwine-party 104).", this);
        }
    }

    // Kalau script ini dimatikan dari luar (mis. saat rhythm), musik latar ikut diam.
    void OnDisable()
    {
        gain = 0f;
        for (int i = 0; i < 2; i++)
            if (src[i] != null) src[i].volume = 0f;
    }

    AudioClip Pilih()
    {
        AudioClip c;
        var dm = DayManager.Instance;

        if (MenuUtama.Terbuka || IntroSinematik.Berjalan || dm == null)
            c = musikMalam;
        else
            c = (dm.Fase == FaseHari.Malam || dm.Fase == FaseHari.Selesai) ? musikMalam : musikKedai;

        // Kalau salah satu klip belum diisi, pakai yang ada.
        if (c == null) c = musikKedai != null ? musikKedai : musikMalam;
        return c;
    }

    float VolumeKlip(AudioClip c) => c == musikMalam ? volumeMalam : volumeKedai;

    void Ganti(AudioClip klip)
    {
        int lain = 1 - cur;

        // Lagu yang sama masih memudar di sumber satunya: ambil alih tanpa mengulang dari awal.
        if (src[lain].clip == klip && src[lain].isPlaying)
        {
            cur = lain;
            klipAktif = klip;
            return;
        }

        cur = lain;
        src[cur].clip = klip;
        src[cur].volume = 0f;
        src[cur].Play();
        fade[cur] = 0f;
        klipAktif = klip;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;

        AudioClip target = Pilih();
        if (target != null && target != klipAktif) Ganti(target);

        bool rhythmJalan =
            (rhythm != null && rhythm.IsRunning) ||
            (conductor != null && conductor.music != null && conductor.music.isPlaying);
        gain = Mathf.MoveTowards(gain, rhythmJalan ? 0f : 1f, dt / Mathf.Max(0.01f, lamaSenyapRhythm));

        float langkah = dt / Mathf.Max(0.01f, lamaCrossfade);
        int lama = 1 - cur;

        fade[cur] = Mathf.MoveTowards(fade[cur], 1f, langkah);
        fade[lama] = Mathf.MoveTowards(fade[lama], 0f, langkah);

        src[cur].volume = fade[cur] * VolumeKlip(src[cur].clip) * gain;
        src[lama].volume = fade[lama] * VolumeKlip(src[lama].clip) * gain;

        if (fade[lama] <= 0f && src[lama].isPlaying) src[lama].Stop();
    }
}