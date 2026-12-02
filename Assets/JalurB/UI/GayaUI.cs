using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

// Gaya UI bersama untuk semua layar Last Commit: satu palet, dua font, panel gelap membulat.
//
//   Palet    : diturunkan dari palet GDD (espresso gelap, krim, emas sebagai aksen).
//   Font     : FontJudul (Space Grotesk Bold) untuk angka dan judul, FontIsi (IBM Plex Sans) untuk kalimat.
//   Panel    : sprite sudut membulat dibuat dari kode (tidak perlu file gambar), dipakai lewat Image.type = Sliced.
//
// Kenapa dulu kotak dialog dan rekap terlihat oranye:
// garis tepi ("Tepi") dibuat sebagai ANAK panel, jadi digambar DI ATAS panel dan menutup seluruh isinya
// dengan emas 55%. Perbaiki(kanvas) mengganti garis itu dengan Outline di panelnya sendiri.
public static class GayaUI
{
    // ---------- Palet ----------
    public static readonly Color PANEL = new Color(0.075f, 0.058f, 0.050f, 0.86f);   // espresso gelap, sedikit tembus
    public static readonly Color PANEL_PEKAT = new Color(0.090f, 0.070f, 0.060f, 0.97f);
    public static readonly Color PANEL_TERANG = new Color(0.165f, 0.130f, 0.110f, 0.95f);
    public static readonly Color EMAS = new Color32(0xE8, 0xA3, 0x3D, 0xFF);
    public static readonly Color KRIM = new Color32(0xF5, 0xEB, 0xDD, 0xFF);
    public static readonly Color PASIR = new Color32(0xC9, 0xB8, 0xA4, 0xFF);
    public static readonly Color PUDAR = new Color32(0x8C, 0x7D, 0x70, 0xFF);
    public static readonly Color HIJAU = new Color32(0x7F, 0xB0, 0x69, 0xFF);
    public static readonly Color MERAH = new Color32(0xE0, 0x80, 0x6B, 0xFF);
    public static readonly Color GARIS = new Color(0.91f, 0.64f, 0.24f, 0.35f);

    public static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);

    // ---------- Font ----------
    static TMP_FontAsset judul, isi;
    static bool fontDicari;

    public static TMP_FontAsset FontJudul { get { CariFont(); return judul; } }
    public static TMP_FontAsset FontIsi { get { CariFont(); return isi; } }

    static void CariFont()
    {
        if (fontDicari && judul != null && isi != null) return;
        fontDicari = true;

        // 1. Font yang sudah terpasang di teks UI (hasil menu Konsistensi Font dan Warna).
        var kanvas = GameObject.Find("Kanvas_UI");
        if (kanvas != null)
            foreach (var t in kanvas.GetComponentsInChildren<TMP_Text>(true)) Kenali(t.font);

        // 2. Font yang sedang dimuat (termasuk aset proyek saat di Editor).
        if (judul == null || isi == null)
            foreach (var f in Resources.FindObjectsOfTypeAll<TMP_FontAsset>()) Kenali(f);

#if UNITY_EDITOR
        if (judul == null) judul = Muat("SpaceGrotesk");
        if (isi == null) isi = Muat("IBMPlex");
#endif
        var bawaan = TMP_Settings.defaultFontAsset;
        if (judul == null) judul = isi != null ? isi : bawaan;
        if (isi == null) isi = judul != null ? judul : bawaan;
    }

    static void Kenali(TMP_FontAsset f)
    {
        if (f == null) return;
        if (judul == null && f.name.Contains("SpaceGrotesk")) judul = f;
        if (isi == null && f.name.Contains("IBMPlex")) isi = f;
    }

#if UNITY_EDITOR
    static TMP_FontAsset Muat(string nama)
    {
        foreach (var g in AssetDatabase.FindAssets(nama + " t:TMP_FontAsset"))
        {
            var f = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(g));
            if (f != null) return f;
        }
        return null;
    }
#endif

    // ---------- Sprite panel membulat ----------
    static readonly Dictionary<int, Sprite> spriteBulat = new Dictionary<int, Sprite>();

    // Persegi putih bersudut bulat (jari-jari r piksel), bisa diregangkan tanpa merusak sudut (9-slice).
    public static Sprite Bulat(int r = 14)
    {
        if (spriteBulat.TryGetValue(r, out var s) && s != null) return s;
        int n = r * 2 + 4;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
        { name = "GayaUI_Bulat" + r, hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                // jarak ke sudut terdekat; di luar lengkung = transparan, tepi dihaluskan 1 piksel
                float cx = Mathf.Clamp(x + 0.5f, r, n - r), cy = Mathf.Clamp(y + 0.5f, r, n - r);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                byte a = (byte)(Mathf.Clamp01(r - d + 0.5f) * 255f);
                px[y * n + x] = new Color32(255, 255, 255, a);
            }
        tex.SetPixels32(px);
        tex.Apply();
        s = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                          new Vector4(r + 1, r + 1, r + 1, r + 1));
        s.name = tex.name;
        s.hideFlags = HideFlags.DontSave;
        spriteBulat[r] = s;
        return s;
    }

    // Jadikan Image panel membulat dengan warna tertentu.
    public static Image Panel(Image img, Color warna, int r = 14)
    {
        if (img == null) return null;
        img.sprite = Bulat(r);
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 1f;
        img.color = warna;
        return img;
    }

    // GetComponent atau tambahkan kalau belum ada. (Jangan pakai ?? pada komponen Unity:
    // di Editor, komponen yang tidak ada bukan null C# biasa sehingga ?? tidak jalan.)
    public static T Ambil<T>(GameObject go) where T : Component
    {
        var c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }

    // ---------- Membuat elemen ----------
    public static RectTransform Kotak(string nama, Transform induk, Vector2 jangkar, Vector2 posisi, Vector2 ukuran)
    {
        var go = new GameObject(nama, typeof(RectTransform));
        go.transform.SetParent(induk, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = jangkar;
        rt.anchoredPosition = posisi;
        rt.sizeDelta = ukuran;
        return rt;
    }

    public static Image KotakPanel(string nama, Transform induk, Vector2 jangkar, Vector2 posisi, Vector2 ukuran,
                                   Color warna, int r = 14)
    {
        var rt = Kotak(nama, induk, jangkar, posisi, ukuran);
        var img = rt.gameObject.AddComponent<Image>();
        img.raycastTarget = false;
        return Panel(img, warna, r);
    }

    // Isi penuh induknya (dengan jarak tepi).
    public static void Penuh(RectTransform rt, float kiri = 0, float bawah = 0, float kanan = 0, float atas = 0)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(kiri, bawah);
        rt.offsetMax = new Vector2(-kanan, -atas);
    }

    public static TMP_Text Teks(string nama, Transform induk, string isiTeks, float ukuran, Color warna, bool tebal,
                                TextAlignmentOptions rata, Vector2 jangkar, Vector2 posisi, Vector2 kotak)
    {
        var rt = Kotak(nama, induk, jangkar, posisi, kotak);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        Gaya(t, ukuran, warna, tebal);
        t.alignment = rata;
        t.text = isiTeks;
        return t;
    }

    // Font + ukuran + warna. Tebal = font judul (Space Grotesk), biasa = font isi (IBM Plex).
    public static void Gaya(TMP_Text t, float ukuran, Color warna, bool tebal)
    {
        if (t == null) return;
        var f = tebal ? FontJudul : FontIsi;
        if (f != null) t.font = f;
        t.fontSize = ukuran;
        t.color = warna;
        t.fontStyle = FontStyles.Normal;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.overflowMode = TextOverflowModes.Overflow;
    }

    // Petunjuk tombol: "[E] Seduh Latte" jadi tombol E berwarna emas + teks krim.
    public static string Tombol(string teks)
    {
        if (string.IsNullOrEmpty(teks)) return teks;
        return System.Text.RegularExpressions.Regex.Replace(teks, @"\[([^\]]+)\]",
            m => $"<color={Hex(EMAS)}><b>[{m.Groups[1].Value}]</b></color>");
    }

    // ---------- Perbaikan umum semua layar ----------

    // Dipanggil sekali saat Play (PasangOtomatis). Aman dipanggil berkali-kali.
    public static void Perbaiki(GameObject kanvas)
    {
        if (kanvas == null) return;
        foreach (var t in kanvas.GetComponentsInChildren<Transform>(true))
        {
            if (t.name != "Tepi" || t.parent == null || !t.gameObject.activeSelf) continue;   // nonaktif = sudah ditata
            var panel = t.parent.GetComponent<Image>();
            var warna = t.GetComponent<Image>() != null ? t.GetComponent<Image>().color : GARIS;
            t.gameObject.SetActive(false);   // dulu menutup panel: digambar di atas isi panel
            if (panel == null) continue;
            Panel(panel, PANEL_PEKAT, 16);
            var o = panel.GetComponent<Outline>();
            if (o == null) o = panel.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(warna.r, warna.g, warna.b, 0.45f);
            o.effectDistance = new Vector2(2f, -2f);
        }

        // Semua teks memakai dua font yang sama (judul untuk teks besar/tebal, isi untuk sisanya).
        foreach (var t in kanvas.GetComponentsInChildren<TMP_Text>(true))
        {
            if (t.font != null && (t.font == FontJudul || t.font == FontIsi)) continue;   // sudah salah satu dari dua font
            bool besar = t.fontSize >= 44f || (t.fontStyle & FontStyles.Bold) != 0;
            var f = besar ? FontJudul : FontIsi;
            if (f != null && t.font != f) t.font = f;
        }

        // Tombol: sudut membulat dan warna sorot yang jelas.
        foreach (var b in kanvas.GetComponentsInChildren<Button>(true)) RapikanTombol(b);
    }

    public static void RapikanTombol(Button b)
    {
        var img = b.targetGraphic as Image;
        if (img != null)
        {
            var c = img.color;
            Panel(img, new Color(c.r, c.g, c.b, Mathf.Max(c.a, 0.95f)), 12);
        }
        var w = b.colors;
        w.normalColor = Color.white;
        w.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
        w.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        w.selectedColor = Color.white;
        w.colorMultiplier = 1.2f;
        w.fadeDuration = 0.08f;
        b.colors = w;
        var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;   // tidak "tersangkut" terpilih
        foreach (var t in b.GetComponentsInChildren<TMP_Text>(true))
        {
            var f = FontJudul;
            if (f != null) t.font = f;
            t.raycastTarget = false;
        }
    }

    // ---------- Kotak dialog ----------
    // Lebih ramping (1320 x 210), gelap semi-transparan, nama berwarna emas, garis aksen di kiri.
    // Mengembalikan jarak geser teks saat potret tampil.
    public static float TataDialog(Transform panel, Image potret, TMP_Text nama, TMP_Text isiTeks, TMP_Text lanjut)
    {
        var rp = (RectTransform)panel;
        rp.anchorMin = rp.anchorMax = rp.pivot = new Vector2(0.5f, 0f);
        rp.anchoredPosition = new Vector2(0f, 140f);   // di atas kartu Ketenangan (y 32..124)
        rp.sizeDelta = new Vector2(1320f, 210f);
        Panel(Ambil<Image>(panel.gameObject), PANEL, 18);
        var tepi = panel.Find("Tepi");
        if (tepi != null) tepi.gameObject.SetActive(false);
        var o = panel.GetComponent<Outline>();
        if (o != null) o.enabled = false;

        if (panel.Find("Aksen") == null)
        {
            var aksen = KotakPanel("Aksen", panel, new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(6f, 150f), EMAS, 3);
            aksen.rectTransform.SetAsFirstSibling();
        }

        if (nama != null)
        {
            Gaya(nama, 30f, EMAS, true);
            nama.alignment = TextAlignmentOptions.TopLeft;
            var r = nama.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = new Vector2(40f, -26f); r.sizeDelta = new Vector2(900f, 42f);
        }
        if (isiTeks != null)
        {
            Gaya(isiTeks, 30f, KRIM, false);
            isiTeks.alignment = TextAlignmentOptions.TopLeft;
            isiTeks.lineSpacing = 6f;
            var r = isiTeks.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = new Vector2(40f, -76f); r.sizeDelta = new Vector2(1240f, 110f);
        }
        if (lanjut != null)
        {
            Gaya(lanjut, 20f, PUDAR, true);
            lanjut.alignment = TextAlignmentOptions.BottomRight;
            var r = lanjut.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(1f, 0f);
            r.anchoredPosition = new Vector2(-28f, 18f); r.sizeDelta = new Vector2(300f, 30f);
        }
        if (potret != null)
        {
            var r = potret.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 0.5f);
            r.anchoredPosition = new Vector2(30f, 0f); r.sizeDelta = new Vector2(150f, 150f);
        }
        return 180f;
    }

    // ---------- Layar Tutup Toko ----------
    // Label kiri, nilai kanan, satu baris per statistik (nilai tidak lagi terpotong ke baris baru).
    public static void TataRekap(Transform panel)
    {
        if (panel == null || panel.Find("GarisJudul") != null) return;
        var rp = (RectTransform)panel;
        rp.sizeDelta = new Vector2(1000f, 700f);
        Panel(Ambil<Image>(panel.gameObject), PANEL_PEKAT, 20);

        Atur(panel, "Judul", 60f, EMAS, true, TextAlignmentOptions.Top, new Vector2(0.5f, 1f), new Vector2(0f, -54f), new Vector2(900f, 80f));
        Atur(panel, "Subjudul", 28f, PASIR, false, TextAlignmentOptions.Top, new Vector2(0.5f, 1f), new Vector2(0f, -138f), new Vector2(900f, 40f));
        KotakPanel("GarisJudul", panel, new Vector2(0.5f, 1f), new Vector2(0f, -196f), new Vector2(840f, 2f), GARIS, 1);

        string[] nama = { "Pelanggandilayani", "PesananPerfect", "Pendapatan", "Ketenanganakhir" };
        for (int i = 0; i < nama.Length; i++)
        {
            float y = -232f - i * 78f;
            if (i % 2 == 0)
                KotakPanel("Latar_" + nama[i], panel, new Vector2(0.5f, 1f), new Vector2(0f, y + 6f), new Vector2(880f, 72f),
                           new Color(1f, 1f, 1f, 0.035f), 10).rectTransform.SetSiblingIndex(1);
            Atur(panel, "Label_" + nama[i], 30f, KRIM, false, TextAlignmentOptions.MidlineLeft,
                 new Vector2(0f, 1f), new Vector2(80f, y), new Vector2(420f, 60f));
            Atur(panel, "Nilai_" + nama[i], 32f, EMAS, true, TextAlignmentOptions.MidlineRight,
                 new Vector2(1f, 1f), new Vector2(-80f, y), new Vector2(520f, 60f));
        }

        var lanjut = panel.Find("TombolLanjut") as RectTransform;
        if (lanjut != null)
        {
            lanjut.anchoredPosition = new Vector2(0f, 64f);
            lanjut.sizeDelta = new Vector2(480f, 84f);
            var b = lanjut.GetComponent<Button>();
            if (b != null) RapikanTombol(b);
            var label = lanjut.GetComponentInChildren<TMP_Text>(true);
            if (label != null) { Gaya(label, 32f, PANEL_PEKAT, true); label.alignment = TextAlignmentOptions.Center; }
        }
    }

    static void Atur(Transform induk, string nama, float ukuran, Color warna, bool tebal, TextAlignmentOptions rata,
                     Vector2 jangkar, Vector2 posisi, Vector2 kotak)
    {
        var t = induk.Find(nama)?.GetComponent<TMP_Text>();
        if (t == null) return;
        Gaya(t, ukuran, warna, tebal);
        t.alignment = rata;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        var r = t.rectTransform;
        r.anchorMin = r.anchorMax = r.pivot = jangkar;
        r.anchoredPosition = posisi;
        r.sizeDelta = kotak;
    }
}
