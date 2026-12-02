using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// HUD shift (GDD slide 21): uang, sisa waktu, pesanan yang menunggu, meter Ketenangan, titik bidik.
// Meter Ketenangan (keputusan tim, menggantikan GDD slide 13):
// tampil saat melayani biasa, hilang saat meracik (rhythm) supaya lebih tegang.
// Bisa diganti lewat kolom "Mode Meter Ketenangan" di Inspector.
//
// Tata letak (layar acuan 1920 x 1080), semua kartu gelap membulat dari GayaUI:
//   kiri atas   : HARI n · fase, waktu besar, bar sisa waktu shift
//   kanan atas  : saldo / pemasukan hari ini (+ proyeksi vs gaji mulai hari 4)
//   kiri bawah  : Ketenangan (angka, tingkat, bar)
//   kanan bawah : antrean pesanan sebagai kartu, masing-masing dengan bar kesabaran
//   tengah      : titik bidik (membesar dan emas saat mengarah ke objek) + petunjuk tombol
//
// UNTUK JALUR A (Interactor): tulis petunjuk interaksi lewat HUDUI.SetPetunjuk("[E] Seduh").
public enum ModeMeterKetenangan
{
    Sembunyi,              // sesuai GDD awal: hanya di rekap malam
    SelaluTampil,
    SembunyiSaatMeracik    // tampil, kecuali saat rhythm berjalan
}

public class HUDUI : MonoBehaviour
{
    public static HUDUI Instance { get; private set; }

    [Tooltip("Kosongkan untuk cari otomatis Kanvas_UI/HUD")]
    public GameObject layar;

    [Tooltip("Kapan meter Ketenangan tampil di HUD")]
    public ModeMeterKetenangan modeMeterKetenangan = ModeMeterKetenangan.SembunyiSaatMeracik;
    public Color warnaTenang = new Color32(0x7F, 0xB0, 0x69, 0xFF);
    public Color warnaNormal = new Color32(0xE8, 0xA3, 0x3D, 0xFF);
    public Color warnaGelisah = new Color32(0xE0, 0x80, 0x6B, 0xFF);

    [Tooltip("Mulai hari ke berapa proyeksi pendapatan vs gaji tawaran tampil (email susulan HR masuk hari 4; " +
             "sebelum itu rata-rata pemasukan belum cukup data)")]
    public int tampilProyeksiMulaiHari = 4;

    [Tooltip("Jumlah kartu pesanan maksimal yang ditampilkan")]
    public int maksKartuPesanan = 4;

    // --- elemen ---
    TMP_Text labelHari, teksWaktu, labelUang, teksUang, teksProyeksi, angkaKetenangan, tingkatKetenangan, teksPetunjuk;
    RectTransform isiWaktu, isiKetenangan, kartuProyeksi, wadahPesanan, pil;
    Image warnaKetenangan, bidik;
    GameObject kartuWaktuBar, kartuKetenangan;
    readonly List<KartuPesanan> kartu = new List<KartuPesanan>();
    GameObject kartuInfo;
    TMP_Text teksInfo;
    string petunjuk = "";

    class KartuPesanan
    {
        public GameObject go;
        public TMP_Text nama, keterangan;
        public RectTransform bar;
        public Image warnaBar;
        public Outline garis;
    }

    void Awake()
    {
        Instance = this;

        if (layar == null)
        {
            var kanvas = GameObject.Find("Kanvas_UI");
            var t = kanvas != null ? kanvas.transform.Find("HUD") : null;
            if (t != null) layar = t.gameObject;
        }
        if (layar == null) { Debug.LogError("[HUD] Kanvas_UI/HUD tidak ditemukan."); enabled = false; return; }

        Bangun();
        SetPetunjuk("");
    }

    static bool AdaUpgradeTerjangkau()
    {
        var um = UpgradeManager.Instance;
        if (um == null || EconomyManager.Instance == null) return false;
        foreach (var u in um.DaftarTersedia()) if (um.BisaBeli(u)) return true;
        return false;
    }

    public static void SetPetunjuk(string teks)
    {
        if (Instance == null) return;
        Instance.petunjuk = teks ?? "";
        if (Instance.teksPetunjuk != null) Instance.teksPetunjuk.text = GayaUI.Tombol(Instance.petunjuk);
    }

    // ================= Membangun tata letak =================

    void Bangun()
    {
        var a = layar.transform;
        // Elemen lama dari BuatUI disembunyikan (tidak dihapus, supaya prefab tetap utuh).
        foreach (var nama in new[] { "TeksHari", "TeksUang", "MeterKetenangan", "LabelKetenangan", "TeksPesanan" })
        {
            var lama = a.Find(nama);
            if (lama != null) lama.gameObject.SetActive(false);
        }

        // Kiri atas: hari, fase, waktu
        var kw = GayaUI.KotakPanel("KartuWaktu", a, new Vector2(0f, 1f), new Vector2(32f, -28f), new Vector2(330f, 100f), GayaUI.PANEL, 16).transform;
        labelHari = GayaUI.Teks("LabelHari", kw, "HARI 1  ·  PAGI", 20f, GayaUI.PASIR, true, TextAlignmentOptions.TopLeft,
                                new Vector2(0f, 1f), new Vector2(24f, -16f), new Vector2(290f, 26f));
        labelHari.characterSpacing = 6f;
        teksWaktu = GayaUI.Teks("TeksWaktu", kw, "Pagi", 40f, GayaUI.KRIM, true, TextAlignmentOptions.TopLeft,
                                new Vector2(0f, 1f), new Vector2(24f, -40f), new Vector2(290f, 48f));
        var barW = GayaUI.KotakPanel("BarWaktu", kw, new Vector2(0f, 0f), new Vector2(24f, 14f), new Vector2(282f, 6f),
                                     new Color(1f, 1f, 1f, 0.12f), 3);
        kartuWaktuBar = barW.gameObject;
        isiWaktu = IsiBar(barW.transform, GayaUI.EMAS, out _);

        // Kanan atas: uang
        var ku = GayaUI.KotakPanel("KartuUang", a, new Vector2(1f, 1f), new Vector2(-32f, -28f), new Vector2(360f, 100f), GayaUI.PANEL, 16).transform;
        labelUang = GayaUI.Teks("LabelUang", ku, "SALDO", 20f, GayaUI.PASIR, true, TextAlignmentOptions.TopRight,
                                new Vector2(1f, 1f), new Vector2(-24f, -16f), new Vector2(320f, 26f));
        labelUang.characterSpacing = 6f;
        teksUang = GayaUI.Teks("TeksUangBaru", ku, "Rp 0", 40f, GayaUI.EMAS, true, TextAlignmentOptions.TopRight,
                               new Vector2(1f, 1f), new Vector2(-24f, -40f), new Vector2(320f, 48f));

        kartuProyeksi = GayaUI.KotakPanel("KartuProyeksi", a, new Vector2(1f, 1f), new Vector2(-32f, -138f), new Vector2(360f, 44f), GayaUI.PANEL, 12).rectTransform;
        teksProyeksi = GayaUI.Teks("TeksProyeksi", kartuProyeksi, "", 19f, GayaUI.KRIM, false, TextAlignmentOptions.Center,
                                   new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(340f, 40f));
        teksProyeksi.textWrappingMode = TextWrappingModes.NoWrap;   // satu baris; kartunya yang melebar
        kartuProyeksi.gameObject.SetActive(false);

        // Kiri bawah: Ketenangan
        var kk = GayaUI.KotakPanel("KartuKetenangan", a, new Vector2(0f, 0f), new Vector2(32f, 32f), new Vector2(380f, 92f), GayaUI.PANEL, 16).transform;
        kartuKetenangan = kk.gameObject;
        var lk = GayaUI.Teks("LabelKetenanganBaru", kk, "KETENANGAN", 20f, GayaUI.PASIR, true, TextAlignmentOptions.TopLeft,
                             new Vector2(0f, 1f), new Vector2(24f, -16f), new Vector2(200f, 26f));
        lk.characterSpacing = 6f;
        tingkatKetenangan = GayaUI.Teks("Tingkat", kk, "Normal", 20f, GayaUI.KRIM, false, TextAlignmentOptions.TopRight,
                                        new Vector2(1f, 1f), new Vector2(-84f, -16f), new Vector2(140f, 26f));
        angkaKetenangan = GayaUI.Teks("Angka", kk, "50", 30f, GayaUI.KRIM, true, TextAlignmentOptions.TopRight,
                                      new Vector2(1f, 1f), new Vector2(-24f, -10f), new Vector2(60f, 36f));
        var barK = GayaUI.KotakPanel("BarKetenangan", kk, new Vector2(0f, 0f), new Vector2(24f, 18f), new Vector2(332f, 12f),
                                     new Color(1f, 1f, 1f, 0.12f), 6);
        isiKetenangan = IsiBar(barK.transform, warnaNormal, out warnaKetenangan);

        // Kanan bawah: antrean pesanan (kartu disusun dari bawah ke atas)
        wadahPesanan = GayaUI.Kotak("Antrean", a, new Vector2(1f, 0f), new Vector2(-32f, 32f), new Vector2(340f, 400f));
        var info = GayaUI.KotakPanel("KartuInfo", wadahPesanan, new Vector2(1f, 0f), Vector2.zero, new Vector2(340f, 52f), GayaUI.PANEL, 14);
        kartuInfo = info.gameObject;
        teksInfo = GayaUI.Teks("TeksInfo", info.transform, "", 22f, GayaUI.KRIM, false, TextAlignmentOptions.MidlineRight,
                               new Vector2(1f, 0.5f), new Vector2(-22f, 0f), new Vector2(600f, 44f));
        teksInfo.textWrappingMode = TextWrappingModes.NoWrap;

        // Tengah: titik bidik + petunjuk tombol dalam "pil"
        bidik = GayaUI.KotakPanel("TitikBidik", a, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(8f, 8f),
                                  new Color(1f, 1f, 1f, 0.75f), 4);
        var o = bidik.gameObject.AddComponent<Outline>();
        o.effectColor = new Color(0f, 0f, 0f, 0.5f);
        o.effectDistance = new Vector2(1f, -1f);

        pil = GayaUI.KotakPanel("PilPetunjuk", a, new Vector2(0.5f, 0.5f), new Vector2(0f, -86f), new Vector2(300f, 52f), GayaUI.PANEL, 26).rectTransform;
        pil.pivot = new Vector2(0.5f, 0.5f);
        var asal = a.Find("TeksPetunjuk")?.GetComponent<TMP_Text>();
        if (asal != null)
        {
            teksPetunjuk = asal;
            asal.transform.SetParent(pil, false);
            GayaUI.Gaya(asal, 26f, GayaUI.KRIM, false);
            asal.alignment = TextAlignmentOptions.Center;
            asal.textWrappingMode = TextWrappingModes.NoWrap;
            asal.richText = true;
            var r = asal.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = Vector2.zero;
            r.sizeDelta = new Vector2(900f, 44f);
        }
        else teksPetunjuk = GayaUI.Teks("TeksPetunjuk", pil, "", 26f, GayaUI.KRIM, false, TextAlignmentOptions.Center,
                                        new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 44f));
    }

    // Isi bar: anak yang lebarnya diatur lewat anchorMax.x (0..1).
    static RectTransform IsiBar(Transform bar, Color warna, out Image img)
    {
        img = GayaUI.KotakPanel("Isi", bar, Vector2.zero, Vector2.zero, Vector2.zero, warna, 3);
        var r = img.rectTransform;
        r.anchorMin = Vector2.zero; r.anchorMax = new Vector2(0.5f, 1f);
        r.pivot = new Vector2(0f, 0.5f);
        r.offsetMin = r.offsetMax = Vector2.zero;
        return r;
    }

    KartuPesanan BuatKartu(int i)
    {
        var img = GayaUI.KotakPanel("Pesanan" + i, wadahPesanan, new Vector2(1f, 0f), Vector2.zero, new Vector2(300f, 64f), GayaUI.PANEL, 14);
        var k = new KartuPesanan { go = img.gameObject };
        k.garis = img.gameObject.AddComponent<Outline>();
        k.garis.effectColor = new Color(GayaUI.EMAS.r, GayaUI.EMAS.g, GayaUI.EMAS.b, 0.8f);
        k.garis.effectDistance = new Vector2(2f, -2f);
        k.nama = GayaUI.Teks("Nama", img.transform, "", 26f, GayaUI.KRIM, true, TextAlignmentOptions.MidlineLeft,
                             new Vector2(0f, 0.5f), new Vector2(20f, 5f), new Vector2(190f, 34f));
        k.keterangan = GayaUI.Teks("Ket", img.transform, "", 17f, GayaUI.PASIR, true, TextAlignmentOptions.MidlineRight,
                                   new Vector2(1f, 0.5f), new Vector2(-18f, 5f), new Vector2(100f, 30f));
        k.keterangan.characterSpacing = 4f;
        var bar = GayaUI.KotakPanel("BarSabar", img.transform, new Vector2(0f, 0f), new Vector2(20f, 10f), new Vector2(260f, 5f),
                                    new Color(1f, 1f, 1f, 0.12f), 2);
        k.bar = IsiBar(bar.transform, GayaUI.HIJAU, out k.warnaBar);
        kartu.Add(k);
        return k;
    }

    // ================= Pembaruan tiap frame =================

    void Update()
    {
        var hari = DayManager.Instance;
        var eco = EconomyManager.Instance;
        if (hari == null || eco == null) return;

        bool shift = hari.Fase == FaseHari.Shift;
        layar.SetActive(hari.Fase != FaseHari.Selesai);

        // Kiri atas
        string fase = shift ? "SHIFT" : hari.Fase == FaseHari.Pagi ? "PAGI" : "MALAM";
        labelHari.text = $"HARI {hari.HariIni}  ·  {fase}";
        if (shift)
        {
            int t = Mathf.CeilToInt(hari.SisaWaktu);
            teksWaktu.text = $"{t / 60}:{t % 60:00}";
            teksWaktu.color = hari.SisaWaktu <= 30f ? GayaUI.MERAH : GayaUI.KRIM;
            isiWaktu.anchorMax = new Vector2(1f - hari.ProgresShift, 1f);
        }
        else teksWaktu.text = hari.Fase == FaseHari.Pagi ? "Persiapan" : "Tutup";
        if (kartuWaktuBar.activeSelf != shift) kartuWaktuBar.SetActive(shift);

        // Kanan atas
        labelUang.text = shift ? "PEMASUKAN HARI INI" : "SALDO KEDAI";
        teksUang.text = EconomyManager.Rupiah(shift ? eco.PemasukanHariIni : eco.Uang);

        bool proyeksi = hari.HariIni >= tampilProyeksiMulaiHari;
        if (kartuProyeksi.gameObject.activeSelf != proyeksi) kartuProyeksi.gameObject.SetActive(proyeksi);
        if (proyeksi)
        {
            bool unggul = eco.KedaiMengalahkanGaji;
            teksProyeksi.text = $"Kedai <b>{EconomyManager.Rupiah(eco.ProyeksiBulanan)}</b>/bln  vs  gaji <b>{EconomyManager.Rupiah(eco.gajiTawaran)}</b>";
            teksProyeksi.color = unggul ? warnaTenang : warnaGelisah;
            kartuProyeksi.sizeDelta = new Vector2(Mathf.Max(360f, teksProyeksi.preferredWidth + 36f), 44f);
        }

        PerbaruiKetenangan();
        PerbaruiPesanan(hari, shift);
        PerbaruiBidik();
    }

    void PerbaruiKetenangan()
    {
        bool tampil = MeterTampil();
        if (kartuKetenangan.activeSelf != tampil) kartuKetenangan.SetActive(tampil);
        var k = KetenanganTracker.Instance;
        if (!tampil || k == null) return;

        Color w = k.Tingkat == TingkatKetenangan.Tenang ? warnaTenang :
                  k.Tingkat == TingkatKetenangan.Normal ? warnaNormal : warnaGelisah;
        isiKetenangan.anchorMax = new Vector2(Mathf.Clamp01(k.Nilai / 100f), 1f);
        warnaKetenangan.color = w;
        angkaKetenangan.text = k.Nilai.ToString();
        tingkatKetenangan.text = k.Tingkat.ToString();
        tingkatKetenangan.color = w;
    }

    void PerbaruiPesanan(DayManager hari, bool shift)
    {
        var order = OrderManager.Instance;
        int n = shift && order != null ? Mathf.Min(order.Antrean.Count, maksKartuPesanan) : 0;

        while (kartu.Count < n) BuatKartu(kartu.Count);
        for (int i = 0; i < kartu.Count; i++)
        {
            var k = kartu[i];
            bool aktif = i < n;
            if (k.go.activeSelf != aktif) k.go.SetActive(aktif);
            if (!aktif) continue;

            // Pesanan pertama (yang sedang dilayani) paling bawah dan diberi garis emas.
            var p = order.Antrean[i];
            var r = (RectTransform)k.go.transform;
            r.anchoredPosition = new Vector2(0f, i * 74f);
            k.nama.text = p.menu.namaTampil;
            k.keterangan.text = i == 0 ? (order.SedangMeracik ? "MERACIK" : "SEKARANG") : "#" + (i + 1);
            k.keterangan.color = i == 0 ? GayaUI.EMAS : GayaUI.PUDAR;
            k.garis.enabled = i == 0;

            float sabar = p.sabarMaks > 0f ? Mathf.Clamp01(p.sabar / p.sabarMaks) : 1f;
            k.bar.anchorMax = new Vector2(sabar, 1f);
            k.warnaBar.color = sabar > 0.5f ? GayaUI.HIJAU : sabar > 0.25f ? GayaUI.EMAS : GayaUI.MERAH;
        }

        // Kartu info: petunjuk pagi atau "belum ada pesanan"
        string info = "";
        if (hari.Fase == FaseHari.Pagi)
        {
            // Tugas yang belum dikerjakan didahulukan (penanda "!" juga muncul di benda itu).
            if (LaptopLama.Aktif != null && LaptopLama.Aktif.AdaEmailBaru)
                info = $"<color={GayaUI.Hex(GayaUI.EMAS)}>!</color>  Ada email baru di laptop lama";
            else if (PapanHarga.AdaMenuBelumDicek)
                info = $"<color={GayaUI.Hex(GayaUI.EMAS)}>!</color>  Cek harga di papan menu sebelum buka";
            else if (AdaUpgradeTerjangkau())
                info = $"<color={GayaUI.Hex(GayaUI.EMAS)}>!</color>  " + GayaUI.Tombol("Uang cukup untuk upgrade  [Tab]     [E] di pintu: buka kedai");
            else
                info = GayaUI.Tombol("[Tab] Upgrade     [E] di pintu: buka kedai");
        }
        else if (shift && n == 0) info = "Belum ada pesanan";
        bool adaInfo = info.Length > 0;
        if (kartuInfo.activeSelf != adaInfo) kartuInfo.SetActive(adaInfo);
        if (adaInfo)
        {
            teksInfo.text = info;
            teksInfo.color = shift ? GayaUI.PUDAR : GayaUI.KRIM;
            float lebar = Mathf.Min(620f, teksInfo.preferredWidth + 44f);
            ((RectTransform)kartuInfo.transform).sizeDelta = new Vector2(lebar, 52f);
        }
    }

    void PerbaruiBidik()
    {
        // Titik bidik hanya saat pemain bebas bergerak; disembunyikan saat dialog, menu, atau intro.
        bool bebas = !UIStatus.MenghalangiPemain && Cursor.lockState == CursorLockMode.Locked;
        bool adaTarget = petunjuk.Length > 0;
        if (bidik.gameObject.activeSelf != bebas) bidik.gameObject.SetActive(bebas);
        if (bebas)
        {
            float ukuran = adaTarget ? 14f : 8f;
            bidik.rectTransform.sizeDelta = Vector2.Lerp(bidik.rectTransform.sizeDelta, new Vector2(ukuran, ukuran), 0.3f);
            bidik.color = adaTarget ? GayaUI.EMAS : new Color(1f, 1f, 1f, 0.75f);
        }

        bool pilTampil = adaTarget && !(DialogueManager.Instance != null && DialogueManager.Instance.IsActive) && !UIStatus.AdaLayarTerbuka;
        if (pil.gameObject.activeSelf != pilTampil) pil.gameObject.SetActive(pilTampil);
        if (pilTampil) pil.sizeDelta = new Vector2(Mathf.Min(900f, teksPetunjuk.preferredWidth + 52f), 52f);
    }

    bool MeterTampil()
    {
        switch (modeMeterKetenangan)
        {
            case ModeMeterKetenangan.SelaluTampil: return true;
            case ModeMeterKetenangan.SembunyiSaatMeracik:
                // SedangMeracik bernilai true dari MulaiRacik() sampai SelesaiRacik()/BatalRacik().
                return OrderManager.Instance == null || !OrderManager.Instance.SedangMeracik;
            default: return false;
        }
    }
}
