using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Papan menu untuk mengatur harga (GDD slide 13, should have). Pasang di objek PapanMenu.
// Pagi hari: E di papan -> panel harga terbuka. Tombol - / + (atau panah kiri/kanan) mengubah harga Rp 1.000,
// panah atas/bawah memilih menu.
// Tiap menu menampilkan harga rekomendasi dan batas wajar, plus dampak harga ke jumlah pelanggan.
// Di atas batas wajar: Ketenangan -5 saat dinaikkan, pelanggan jauh lebih jarang datang, dan komplain.
// Panelnya dibuat lewat kode di Kanvas_UI, jadi tidak perlu prefab.
public class PapanHarga : MonoBehaviour, IInteraktif
{
    public static bool Terbuka { get; private set; }

    public int langkahHarga = 1000;
    public int hargaMinimum = 1000;

    static Color PANEL => GayaUI.PANEL_TERANG;
    static Color KRIM => GayaUI.KRIM;
    static Color EMAS => GayaUI.EMAS;
    static Color PASIR => GayaUI.PASIR;
    static Color MERAH => GayaUI.MERAH;
    static Color HIJAU => GayaUI.HIJAU;

    GameObject layar;
    RectTransform daftar;
    TMP_Text teksDampak;
    readonly List<GameObject> barisAktif = new List<GameObject>();
    int frameBuka = -1, frameTutup = -1;
    int barisPilih;   // baris yang dipilih dengan tombol panah

    public string Petunjuk => Terbuka ? "[E] Tutup papan harga" : "[E] Atur harga menu";

    public bool BisaDipakai =>
        DayManager.Instance != null && DayManager.Instance.Fase == FaseHari.Pagi &&
        (Terbuka || (!MenuUpgradeUI.Terbuka && !MenuJedaUI.Terbuka &&
                     DialogueManager.Instance != null && !DialogueManager.Instance.IsActive));

    public void Interaksi()
    {
        if (!BisaDipakai) return;
        if (!Terbuka && Time.frameCount == frameTutup) return;   // E yang barusan menutup papan jangan membukanya lagi
        if (Terbuka) Tutup();
        else Buka();
    }

    static PapanHarga aktif;

    // Dibaca PenandaTugas dan HUDUI: ada menu hari ini yang harganya belum pernah dilihat di papan.
    public static bool AdaMenuBelumDicek
    {
        get
        {
            if (aktif == null || OrderManager.Instance == null) return false;
            foreach (var m in OrderManager.Instance.MenuTersedia())
                if (!sudahDicek.Contains(m)) return true;
            return false;
        }
    }

    public static Transform Objek => aktif != null ? aktif.transform : null;

    [Header("Dialog seputar harga (teks bisa diubah di Inspector)")]
    [TextArea(2, 3)]
    public string[] kalimatPenjelasan =
    {
        "Ini papan harga. Angka hijau kecil di tiap menu itu harga rekomendasi.",
        "Kalau kemahalan, pelanggan bakal jarang datang dan protes. Kalau kemurahan, aku yang rugi."
    };
    [TextArea(2, 3)]
    public string kalimatBelumDicek = "Harga {menu} belum kupasang di papan. Cek papan menu dulu sebelum buka.";
    [TextArea(2, 3)]
    public string kalimatMahal = "Harga {menu} di atas wajar. Pelanggan bakal jarang datang dan protes soal harga.";
    public string pilihanTetapBuka = "Tetap buka kedai";
    public string pilihanAturUlang = "Atur ulang harga dulu";

    static readonly InfoPembicara Batin = new InfoPembicara { nama = "Aku", peran = "dalam hati" };
    static readonly HashSet<MenuItemData> sudahDicek = new HashSet<MenuItemData>();
    static bool sudahDijelaskan;
    static int hariSetujuMahal = -1;

    // Dipanggil DayManager sebelum kedai dibuka. Mengembalikan true kalau sedang menampilkan dialog
    // (kedai belum dibuka). lanjut dipanggil kalau pemain memilih tetap buka meski harga mahal.
    public static bool Periksa(System.Action lanjut)
    {
        if (aktif == null || DialogueManager.Instance == null) return false;
        var eco = EconomyManager.Instance;
        var menu = OrderManager.Instance.MenuTersedia();

        // 1. Ada menu yang harganya belum pernah dilihat di papan (hari 1, atau menu baru hari 3).
        var belum = new List<string>();
        foreach (var m in menu) if (!sudahDicek.Contains(m)) belum.Add(m.namaTampil);
        if (belum.Count > 0)
        {
            DialogueManager.Instance.Mulai(aktif.Satu(aktif.kalimatBelumDicek.Replace("{menu}", Gabung(belum))), null, Batin);
            return true;
        }

        // 2. Ada menu di atas batas wajar: minta konfirmasi sekali per hari.
        int hari = DayManager.Instance.HariIni;
        var mahal = new List<string>();
        foreach (var m in menu) if (eco.TerlaluMahal(m)) mahal.Add(m.namaTampil);
        if (mahal.Count > 0 && hariSetujuMahal != hari)
        {
            var d = aktif.Satu(aktif.kalimatMahal.Replace("{menu}", Gabung(mahal)));
            d.pilihan = new[]
            {
                new PilihanDialog { teks = aktif.pilihanTetapBuka },
                new PilihanDialog { teks = aktif.pilihanAturUlang }
            };
            DialogueManager.Instance.Mulai(d, pilih =>
            {
                if (pilih == 0) { hariSetujuMahal = hari; lanjut?.Invoke(); }
            }, Batin);
            return true;
        }
        return false;
    }

    DialogueData Satu(params string[] isi)
    {
        var d = ScriptableObject.CreateInstance<DialogueData>();
        d.baris = new BarisDialog[isi.Length];
        for (int i = 0; i < isi.Length; i++) d.baris[i] = new BarisDialog { pembicara = "Aku", isi = isi[i] };
        d.pilihan = new PilihanDialog[0];
        return d;
    }

    static string Gabung(List<string> nama)
    {
        if (nama.Count == 1) return nama[0];
        return string.Join(", ", nama.GetRange(0, nama.Count - 1)) + " dan " + nama[nama.Count - 1];
    }

    // Dipanggil MenuJedaUI saat Esc ditekan ketika papan terbuka.
    public static void TutupYangTerbuka()
    {
        if (aktif != null && Terbuka) aktif.Tutup();
    }

    void Awake()
    {
        aktif = this;
        // Variabel static tidak ter-reset saat scene dimuat ulang ("Main Lagi"), jadi dibersihkan di sini.
        sudahDicek.Clear();
        sudahDijelaskan = false;
        hariSetujuMahal = -1;
    }

    void OnDestroy()
    {
        Terbuka = false;
        if (aktif == this) aktif = null;
    }

    void Update()
    {
        if (Terbuka && DayManager.Instance.Fase != FaseHari.Pagi) { Tutup(); return; }
        if (!Terbuka) return;

        // E menutup papan (Interactor tidak meneruskan E selama layar terbuka). Bukan di frame yang sama dengan
        // E yang membukanya, supaya papan tidak langsung tertutup lagi.
        if (Tekan(4) && Time.frameCount != frameBuka) { Tutup(); return; }

        // Keyboard: atas/bawah pilih menu, kiri/kanan ubah harga.
        var menu = OrderManager.Instance.MenuTersedia();
        if (menu.Count == 0) return;
        int pilihLama = barisPilih;
        if (Tekan(0)) barisPilih = (barisPilih + menu.Count - 1) % menu.Count;
        if (Tekan(1)) barisPilih = (barisPilih + 1) % menu.Count;
        if (Tekan(2)) { UbahHarga(menu[Mathf.Clamp(barisPilih, 0, menu.Count - 1)], -langkahHarga); return; }
        if (Tekan(3)) { UbahHarga(menu[Mathf.Clamp(barisPilih, 0, menu.Count - 1)], +langkahHarga); return; }
        if (pilihLama != barisPilih) Segarkan();
    }

    // 0 atas, 1 bawah, 2 kiri / minus, 3 kanan / plus, 4 E
    static bool Tekan(int arah)
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k == null) return false;
        switch (arah)
        {
            case 0: return k.upArrowKey.wasPressedThisFrame;
            case 1: return k.downArrowKey.wasPressedThisFrame;
            case 2: return k.leftArrowKey.wasPressedThisFrame || k.minusKey.wasPressedThisFrame || k.numpadMinusKey.wasPressedThisFrame;
            case 4: return k.eKey.wasPressedThisFrame;
            default: return k.rightArrowKey.wasPressedThisFrame || k.equalsKey.wasPressedThisFrame || k.numpadPlusKey.wasPressedThisFrame;
        }
#else
        switch (arah)
        {
            case 0: return Input.GetKeyDown(KeyCode.UpArrow);
            case 1: return Input.GetKeyDown(KeyCode.DownArrow);
            case 2: return Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.Minus) || Input.GetKeyDown(KeyCode.KeypadMinus);
            case 4: return Input.GetKeyDown(KeyCode.E);
            default: return Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.Equals) || Input.GetKeyDown(KeyCode.KeypadPlus);
        }
#endif
    }

    void Buka()
    {
        // Pertama kali membuka papan: penjelasan singkat dulu, baru panelnya.
        if (!sudahDijelaskan && kalimatPenjelasan != null && kalimatPenjelasan.Length > 0)
        {
            sudahDijelaskan = true;
            DialogueManager.Instance.Mulai(Satu(kalimatPenjelasan), _ => Buka(), Batin);
            return;
        }

        if (layar == null) Bangun();
        if (layar == null) return;

        Terbuka = true;
        frameBuka = Time.frameCount;
        layar.SetActive(true);
        DayManager.KunciKursor(false);
        foreach (var m in OrderManager.Instance.MenuTersedia()) sudahDicek.Add(m);
        Segarkan();
    }

    void Tutup()
    {
        frameTutup = Time.frameCount;
        Terbuka = false;
        if (layar != null) layar.SetActive(false);
        DayManager.KunciKursor(true);
    }

    void Segarkan()
    {
        foreach (var b in barisAktif) { b.SetActive(false); Destroy(b); }
        barisAktif.Clear();

        var eco = EconomyManager.Instance;
        var menu = OrderManager.Instance.MenuTersedia();
        barisPilih = Mathf.Clamp(barisPilih, 0, Mathf.Max(0, menu.Count - 1));
        for (int i = 0; i < menu.Count; i++)
            barisAktif.Add(BuatBaris(menu[i], i, eco));

        if (teksDampak != null)
        {
            float p = eco.PengaliJedaHarga;
            int persen = Mathf.RoundToInt((1f - 1f / p) * 100f);
            bool adaMahal = false;
            foreach (var m in menu) if (eco.TerlaluMahal(m)) adaMahal = true;

            if (persen <= 0)
            {
                teksDampak.text = "Pelanggan datang seperti biasa.";
                teksDampak.color = HIJAU;
            }
            else
            {
                teksDampak.text = $"Pelanggan sekitar {persen}% lebih jarang datang." +
                                  (adaMahal ? " Menu di atas batas wajar akan dikomplain." : "");
                teksDampak.color = adaMahal ? MERAH : EMAS;
            }
        }
    }

    void PakaiRekomendasi()
    {
        var eco = EconomyManager.Instance;
        foreach (var m in OrderManager.Instance.MenuTersedia()) eco.KembalikanHarga(m);
        Segarkan();
    }

    // ---------- Pembuatan UI ----------

    void Bangun()
    {
        var kanvas = GameObject.Find("Kanvas_UI");
        if (kanvas == null) { Debug.LogError("[PapanHarga] Kanvas_UI tidak ditemukan."); return; }

        // Latar gelap penuh layar
        layar = new GameObject("PapanHarga", typeof(RectTransform), typeof(Image));
        layar.transform.SetParent(kanvas.transform, false);
        var rl = (RectTransform)layar.transform;
        rl.anchorMin = Vector2.zero; rl.anchorMax = Vector2.one;
        rl.offsetMin = Vector2.zero; rl.offsetMax = Vector2.zero;
        layar.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.62f);

        var panel = GayaUI.KotakPanel("Panel", rl, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1040f, 720f), GayaUI.PANEL_PEKAT, 22).transform;
        var garis = panel.gameObject.AddComponent<Outline>();
        garis.effectColor = GayaUI.GARIS; garis.effectDistance = new Vector2(2f, -2f);

        var judul = GayaUI.Teks("Judul", panel, "PAPAN HARGA", 50f, EMAS, true, TextAlignmentOptions.Top,
                                new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(940f, 64f));
        judul.characterSpacing = 4f;
        GayaUI.Teks("Catatan", panel,
                    $"<color={GayaUI.Hex(HIJAU)}>Hijau</color> = harga rekomendasi. Makin mahal, makin jarang pelanggan datang.",
                    22f, PASIR, false, TextAlignmentOptions.Top, new Vector2(0.5f, 1f), new Vector2(0f, -112f), new Vector2(940f, 34f));

        daftar = GayaUI.Kotak("Daftar", panel, new Vector2(0.5f, 1f), new Vector2(0f, -168f), new Vector2(960f, 330f));

        teksDampak = GayaUI.Teks("Dampak", panel, "", 24f, HIJAU, false, TextAlignmentOptions.Center,
                                 new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(940f, 40f));

        var rekom = Tombol("TombolRekomendasi", panel, "Pakai Rekomendasi", GayaUI.PANEL_TERANG, KRIM,
                           new Vector2(0.5f, 0f), new Vector2(-200f, 56f), new Vector2(370f, 76f));
        rekom.onClick.AddListener(PakaiRekomendasi);
        var o = rekom.gameObject.AddComponent<Outline>();
        o.effectColor = GayaUI.GARIS; o.effectDistance = new Vector2(2f, -2f);

        var tutup = Tombol("TombolTutup", panel, "Selesai", EMAS, GayaUI.PANEL_PEKAT,
                           new Vector2(0.5f, 0f), new Vector2(200f, 56f), new Vector2(370f, 76f));
        tutup.onClick.AddListener(Tutup);

        GayaUI.Teks("Kontrol", panel, GayaUI.Tombol("[Atas/Bawah] pilih menu     [Kiri/Kanan] ubah harga     [E] tutup"),
                    18f, GayaUI.PUDAR, false, TextAlignmentOptions.Center,
                    new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(940f, 28f));

        layar.SetActive(false);
    }

    GameObject BuatBaris(MenuItemData m, int urutan, EconomyManager eco)
    {
        bool dipilih = urutan == barisPilih;
        var img = GayaUI.KotakPanel("Baris_" + m.name, daftar, new Vector2(0.5f, 1f), new Vector2(0f, -urutan * 106f), new Vector2(960f, 94f),
                                    dipilih ? GayaUI.PANEL_TERANG : new Color(1f, 1f, 1f, 0.04f), 14);
        img.raycastTarget = true;
        var baris = img.rectTransform;
        if (dipilih)
        {
            var o = img.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(EMAS.r, EMAS.g, EMAS.b, 0.7f); o.effectDistance = new Vector2(2f, -2f);
        }

        int harga = eco.HargaMenu(m);
        bool mahal = harga > m.hargaWajarMaks;
        Color warnaHarga = mahal ? MERAH : harga <= m.hargaDasar ? HIJAU : EMAS;

        GayaUI.Teks("Nama", baris, m.namaTampil, 30f, KRIM, true, TextAlignmentOptions.MidlineLeft,
                    new Vector2(0f, 0.5f), new Vector2(32f, 0f), new Vector2(260f, 60f));
        GayaUI.Teks("Harga", baris, EconomyManager.Rupiah(harga), 36f, warnaHarga, true, TextAlignmentOptions.Midline,
                    new Vector2(0.5f, 0.5f), new Vector2(-10f, 14f), new Vector2(300f, 46f));
        var wajar = GayaUI.Teks("Wajar", baris,
                    "rekomendasi " + EconomyManager.Rupiah(m.hargaDasar) + "  ·  wajar s.d. " + EconomyManager.Rupiah(m.hargaWajarMaks),
                    18f, mahal ? MERAH : PASIR, false, TextAlignmentOptions.Midline,
                    new Vector2(0.5f, 0.5f), new Vector2(-10f, -22f), new Vector2(460f, 26f));
        wajar.textWrappingMode = TextWrappingModes.NoWrap;

        var kurang = Tombol("Kurang", baris, "-", GayaUI.PANEL_TERANG, KRIM, new Vector2(1f, 0.5f), new Vector2(-118f, 0f), new Vector2(74f, 62f));
        var tambah = Tombol("Tambah", baris, "+", GayaUI.PANEL_TERANG, KRIM, new Vector2(1f, 0.5f), new Vector2(-28f, 0f), new Vector2(74f, 62f));
        foreach (var b in new[] { kurang, tambah })
        {
            var o = b.gameObject.AddComponent<Outline>();
            o.effectColor = GayaUI.GARIS; o.effectDistance = new Vector2(1.5f, -1.5f);
        }

        MenuItemData salinan = m;
        int nomor = urutan;
        kurang.onClick.AddListener(() => { barisPilih = nomor; UbahHarga(salinan, -langkahHarga); });
        tambah.onClick.AddListener(() => { barisPilih = nomor; UbahHarga(salinan, +langkahHarga); });
        return baris.gameObject;
    }

    void UbahHarga(MenuItemData m, int selisih)
    {
        var eco = EconomyManager.Instance;
        eco.AturHarga(m, Mathf.Max(hargaMinimum, eco.HargaMenu(m) + selisih));
        Segarkan();
    }

    Button Tombol(string nama, Transform induk, string label, Color latar, Color warnaLabel,
                  Vector2 jangkar, Vector2 posisi, Vector2 ukuran)
    {
        var img = GayaUI.KotakPanel(nama, induk, jangkar, posisi, ukuran, latar, 12);
        img.raycastTarget = true;
        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        GayaUI.Teks("Label", img.transform, label, label.Length <= 2 ? 36f : 28f, warnaLabel, true, TextAlignmentOptions.Center,
                    new Vector2(0.5f, 0.5f), Vector2.zero, ukuran);
        GayaUI.RapikanTombol(b);
        return b;
    }
}
