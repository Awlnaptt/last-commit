using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Layar judul (menu utama) sebelum intro sinematik: Mulai, Cara Bermain, Keluar.
// Hanya tampil saat intro akan diputar (awal permainan). Setelah "Main Lagi" langsung ke hari 1.
// Selama menu terbuka IntroSinematik.Berjalan sudah true, jadi pemain, monolog pagi, dan menu jeda ikut menunggu.
// Dipasang otomatis oleh PasangOtomatis di JalurB_Managers. Semua teks bisa diubah di Inspector.
public class MenuUtama : MonoBehaviour
{
    public static bool Terbuka { get; private set; }

    public string judul = "LAST COMMIT";
    public string subjudul = "Lima hari. Satu keputusan.";
    [TextArea(1, 2)] public string kredit = "Tugas Akhir Grafika Komputer  ·  Najwa Putri Aulia & Rizki Ramadhan";
    [TextArea(6, 12)]
    public string caraBermain =
        "[W A S D]  berjalan\n" +
        "[Mouse] / [Panah]  melihat sekeliling\n" +
        "[E]  interaksi: pintu, papan menu, laptop, mesin kopi, pelanggan tetap\n" +
        "[D] [F] [J]  meracik kopi, tekan saat not sampai di garis\n" +
        "[Spasi]  lanjutkan dialog\n" +
        "[Tab]  upgrade kedai          [Esc]  menu jeda\n\n" +
        "Lima hari menjalankan kedai. Di akhir hari kelima, putuskan:\n" +
        "tetap di kedai, atau menerima tawaran kerja di dunia IT.";

    GameObject kanvas, panelBantuan;
    CanvasGroup grup, hud;
    float hudAlpha = 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void BersihkanStatis() => Terbuka = false;

    void Start()
    {
        // IntroSinematik menandai Berjalan sejak Awake; tanpa intro (mis. setelah "Main Lagi") menu tidak perlu.
        if (!IntroSinematik.Berjalan) { enabled = false; return; }
        Bangun();
        Terbuka = true;

        // HUD disembunyikan selama menu; dikembalikan sebelum intro (intro menyimpan dan memulihkan alpha HUD sendiri).
        var k = GameObject.Find("Kanvas_UI");
        var h = k != null ? k.transform.Find("HUD") : null;
        if (h != null) { hud = GayaUI.Ambil<CanvasGroup>(h.gameObject); hudAlpha = hud.alpha; hud.alpha = 0f; }
    }

    void OnDestroy()
    {
        Terbuka = false;
        if (kanvas != null) Destroy(kanvas);
    }

    void Update()
    {
        if (!Terbuka) return;
        if (Cursor.lockState != CursorLockMode.None) DayManager.KunciKursor(false);   // DayManager mengunci kursor saat hari dimulai

        if (panelBantuan.activeSelf) { if (Ditekan(true)) panelBantuan.SetActive(false); }
        else if (Ditekan(false)) Mulai();
    }

    void Mulai()
    {
        if (!Terbuka) return;
        Terbuka = false;   // intro mulai di bawah menu yang memudar
        grup.blocksRaycasts = false;
        if (hud != null) hud.alpha = hudAlpha;
        DayManager.KunciKursor(true);
        StartCoroutine(Pudar());
    }

    IEnumerator Pudar()
    {
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.5f)
        {
            grup.alpha = 1f - t;
            yield return null;
        }
        Destroy(kanvas);
    }

    void Keluar()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ---------- tampilan ----------

    void Bangun()
    {
        kanvas = new GameObject("Kanvas_MenuUtama", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
        var c = kanvas.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 1100;   // di atas intro (1000)
        var sk = kanvas.GetComponent<CanvasScaler>();
        sk.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sk.referenceResolution = new Vector2(1920f, 1080f);
        sk.matchWidthOrHeight = 0.5f;
        grup = kanvas.GetComponent<CanvasGroup>();
        var akar = kanvas.transform;

        // Latar gelap tembus sedikit: kedai masih samar terlihat di belakang.
        var latar = GayaUI.Kotak("Latar", akar, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        GayaUI.Penuh(latar);
        var img = latar.gameObject.AddComponent<Image>();
        img.color = new Color(0.05f, 0.04f, 0.035f, 0.9f);

        var tengah = new Vector2(0.5f, 0.5f);
        GayaUI.Teks("Judul", akar, judul, 128f, GayaUI.KRIM, true, TextAlignmentOptions.Center,
                    tengah, new Vector2(0f, 230f), new Vector2(1600f, 160f)).characterSpacing = 8f;
        GayaUI.KotakPanel("Garis", akar, tengah, new Vector2(0f, 140f), new Vector2(240f, 4f), GayaUI.EMAS, 2);
        GayaUI.Teks("Subjudul", akar, subjudul, 36f, GayaUI.PASIR, false, TextAlignmentOptions.Center,
                    tengah, new Vector2(0f, 95f), new Vector2(1200f, 60f));

        var mulai = Tombol("TombolMulai", akar, "Mulai", GayaUI.EMAS, GayaUI.PANEL_PEKAT, new Vector2(0f, -40f));
        mulai.onClick.AddListener(Mulai);
        Tombol("TombolCara", akar, "Cara Bermain", GayaUI.PANEL_TERANG, GayaUI.KRIM, new Vector2(0f, -130f))
            .onClick.AddListener(() => panelBantuan.SetActive(true));
        Tombol("TombolKeluar", akar, "Keluar", GayaUI.PANEL_TERANG, GayaUI.KRIM, new Vector2(0f, -220f))
            .onClick.AddListener(Keluar);

        GayaUI.Teks("Petunjuk", akar, GayaUI.Tombol("[Enter] mulai"), 22f, GayaUI.PUDAR, false, TextAlignmentOptions.Center,
                    tengah, new Vector2(0f, -300f), new Vector2(600f, 40f));
        GayaUI.Teks("Kredit", akar, kredit, 22f, GayaUI.PUDAR, false, TextAlignmentOptions.Center,
                    new Vector2(0.5f, 0f), new Vector2(0f, 50f), new Vector2(1600f, 40f));

        // Panel cara bermain
        var p = GayaUI.KotakPanel("CaraBermain", akar, tengah, Vector2.zero, new Vector2(1000f, 620f), GayaUI.PANEL_PEKAT, 18);
        p.raycastTarget = true;   // menahan klik ke tombol di belakangnya
        var o = p.gameObject.AddComponent<Outline>();
        o.effectColor = GayaUI.GARIS;
        o.effectDistance = new Vector2(2f, -2f);
        panelBantuan = p.gameObject;
        GayaUI.Teks("Judul", p.transform, "CARA BERMAIN", 44f, GayaUI.EMAS, true, TextAlignmentOptions.Center,
                    new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(900f, 60f));
        var isi = GayaUI.Teks("Isi", p.transform, GayaUI.Tombol(caraBermain), 26f, GayaUI.KRIM, false, TextAlignmentOptions.TopLeft,
                              new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(860f, 380f));
        isi.rectTransform.pivot = new Vector2(0.5f, 1f);
        isi.lineSpacing = 12f;
        Tombol("TombolKembali", p.transform, "Kembali", GayaUI.EMAS, GayaUI.PANEL_PEKAT, new Vector2(0f, -240f))
            .onClick.AddListener(() => panelBantuan.SetActive(false));
        panelBantuan.SetActive(false);
    }

    static Button Tombol(string nama, Transform induk, string label, Color latar, Color warnaLabel, Vector2 posisi)
    {
        var ukuran = new Vector2(380f, 70f);
        var img = GayaUI.KotakPanel(nama, induk, new Vector2(0.5f, 0.5f), posisi, ukuran, latar, 12);
        img.raycastTarget = true;
        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        GayaUI.Teks("Label", img.transform, label, 30f, warnaLabel, true, TextAlignmentOptions.Center,
                    new Vector2(0.5f, 0.5f), Vector2.zero, ukuran);
        GayaUI.RapikanTombol(b);
        return b;
    }

    // tutup = Esc/Enter/Spasi (menutup panel bantuan); selain itu Enter/Spasi = Mulai
    static bool Ditekan(bool tutup)
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k == null) return false;
        bool enter = k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame;
        return enter || (tutup && k.escapeKey.wasPressedThisFrame);
#else
        bool enter = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space);
        return enter || (tutup && Input.GetKeyDown(KeyCode.Escape));
#endif
    }
}
