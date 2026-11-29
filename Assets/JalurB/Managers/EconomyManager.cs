using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

// Uang, tip, statistik harian, dan perbandingan pendapatan vs gaji tawaran (GDD slide 9, 10, 15).
public class EconomyManager : MonoBehaviour
{
    public static EconomyManager Instance { get; private set; }

    [Header("Uang")]
    public int uangAwal = 50000;

    [Header("Tawaran kerja (email hari 1, susulan HR hari 4)")]
    public int gajiTawaran = 8000000;
    [Tooltip("Proyeksi bulanan = rata-rata pemasukan harian x angka ini")]
    public int hariKerjaPerBulan = 26;

    [Header("Hasil racik (diubah upgrade)")]
    public float pengaliHarga = 1f;      // upgrade mesin/musik cabang A
    public float pengaliMiss = 0.5f;     // kopi pahit tetap dibayar setengah

    // Tip mengikuti kebiasaan di Indonesia: tidak wajib dan tidak umum di kafe. Kalau ada, bentuknya
    // "kembaliannya ambil aja" (pembulatan ke atas) atau beberapa ribu rupiah, bukan persen seperti di Amerika.
    // Jadi: hanya SEBAGIAN pelanggan yang memberi tip, besarnya Rp 1.000 - Rp 5.000.
    [Header("Tip (kebiasaan Indonesia: tidak wajib, berupa kembalian)")]
    [Tooltip("Peluang pelanggan memberi tip setelah racikan Perfect (0.3 = 3 dari 10 pelanggan)")]
    [Range(0f, 1f)] public float peluangTipPerfect = 0.30f;
    [Tooltip("Peluang tip setelah racikan Good")]
    [Range(0f, 1f)] public float peluangTipGood = 0.08f;
    [Tooltip("Tambahan peluang tip saat Ketenangan di tingkat Tenang (barista ramah, suasana enak)")]
    [Range(0f, 0.5f)] public float bonusPeluangTenang = 0.10f;
    [Tooltip("Pelanggan membayar dengan pecahan ini lalu merelakan kembaliannya (Rp 18.000 dibayar Rp 20.000 -> tip Rp 2.000)")]
    public int kelipatanBayar = 5000;
    [Tooltip("Kalau harga sudah pas pecahan (mis. Rp 25.000), pelanggan meninggalkan receh sebesar ini")]
    public int tipReceh = 2000;
    public int tipMaksimal = 5000;

    // Tip pada penjualan terakhir (0 kalau tidak ada). Dibaca pelanggan untuk berkata "kembaliannya ambil aja".
    public int TipTerakhir { get; private set; }

    public int Uang { get; private set; }

    // Statistik hari ini
    public int PendapatanHariIni { get; private set; }
    public int TipHariIni { get; private set; }
    public int DilayaniHariIni { get; private set; }
    public int PerfectHariIni { get; private set; }
    public int KecewaHariIni { get; private set; }

    public int PemasukanHariIni => PendapatanHariIni + TipHariIni;

    readonly List<int> riwayatHarian = new List<int>();
    readonly Dictionary<MenuItemData, int> hargaKustom = new Dictionary<MenuItemData, int>();

    public int RataRataHarian
    {
        get
        {
            if (riwayatHarian.Count == 0) return 0;
            long total = 0;
            foreach (int x in riwayatHarian) total += x;
            return (int)(total / riwayatHarian.Count);
        }
    }

    public int ProyeksiBulanan => RataRataHarian * hariKerjaPerBulan;

    [Header("Dampak harga ke jumlah pelanggan")]
    [Tooltip("Jeda antarpelanggan bertambah sampai sekian saat harga rata-rata di batas wajar (0.3 = 30% lebih jarang)")]
    public float tambahJedaSampaiWajar = 0.3f;
    [Tooltip("Tambahan jeda untuk tiap kelipatan selisih di atas batas wajar")]
    public float tambahJedaDiAtasWajar = 1.0f;
    public float pengaliJedaMaks = 3f;
    public bool KedaiMengalahkanGaji => ProyeksiBulanan > gajiTawaran;

    public event Action<int> OnUangBerubah;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        Uang = uangAwal;
    }

    public void ResetHarian()
    {
        PendapatanHariIni = 0;
        TipHariIni = 0;
        DilayaniHariIni = 0;
        PerfectHariIni = 0;
        KecewaHariIni = 0;
    }

    // Dipanggil DayManager saat shift ditutup.
    public void TutupHari()
    {
        riwayatHarian.Add(PemasukanHariIni);
    }

    // 0 = harga rekomendasi (atau lebih murah), 1 = tepat di batas wajar, >1 = di atas wajar.
    public float TingkatMahal(MenuItemData menu)
    {
        float rentang = Mathf.Max(1f, menu.hargaWajarMaks - menu.hargaDasar);
        return Mathf.Max(0f, (HargaMenu(menu) - menu.hargaDasar) / rentang);
    }

    public bool TerlaluMahal(MenuItemData menu) => HargaMenu(menu) > menu.hargaWajarMaks;

    // Pengali jeda kedatangan pelanggan dari rata-rata tingkat mahal menu yang dijual hari ini.
    // 1 = normal, 1.3 = 30% lebih jarang, dst.
    public float PengaliJedaHarga
    {
        get
        {
            var menu = OrderManager.Instance != null ? OrderManager.Instance.MenuTersedia() : null;
            if (menu == null || menu.Count == 0) return 1f;

            float total = 0f;
            foreach (var m in menu) total += TingkatMahal(m);
            float t = total / menu.Count;

            float pengali = 1f + tambahJedaSampaiWajar * Mathf.Min(t, 1f)
                               + tambahJedaDiAtasWajar * Mathf.Max(0f, t - 1f);
            return Mathf.Min(pengali, pengaliJedaMaks);
        }
    }

    public void KembalikanHarga(MenuItemData menu) => hargaKustom.Remove(menu);

    public int HargaMenu(MenuItemData menu) =>
        hargaKustom.TryGetValue(menu, out int h) ? h : menu.hargaDasar;

    // Papan menu (should have). Menaikkan harga di atas wajar: Ketenangan -5.
    public void AturHarga(MenuItemData menu, int hargaBaru)
    {
        int lama = HargaMenu(menu);
        if (hargaBaru > lama && hargaBaru > menu.hargaWajarMaks)
            KetenanganTracker.Instance.Ubah(-5, "harga " + menu.namaTampil + " di atas wajar");
        hargaKustom[menu] = Mathf.Max(0, hargaBaru);
    }

    // Dipanggil OrderManager setelah racikan selesai. Mengembalikan uang yang masuk.
    public int CatatPenjualan(MenuItemData menu, HasilRacik hasil)
    {
        float harga = HargaMenu(menu) * pengaliHarga;
        int bayar;
        int tip = 0;

        // Pelanggan membayar harga menu (dibulatkan ke Rp 500). Perfect = kopi terbaik, bukan harga lebih mahal.
        switch (hasil)
        {
            case HasilRacik.Perfect:
                bayar = Bulat500(harga);
                tip = MungkinTip(bayar, peluangTipPerfect);
                PerfectHariIni++;
                break;

            case HasilRacik.Good:
                bayar = Bulat500(harga);
                tip = MungkinTip(bayar, peluangTipGood);
                break;

            default: // Miss
                bayar = Mathf.RoundToInt(harga * pengaliMiss);
                KecewaHariIni++;
                KetenanganTracker.Instance.Ubah(-5, "kopi pahit");
                break;
        }

        TipTerakhir = tip;
        PendapatanHariIni += bayar;
        TipHariIni += tip;
        DilayaniHariIni++;
        UbahUang(bayar + tip);
        return bayar + tip;
    }

    static int Bulat500(float x) => Mathf.Max(0, Mathf.RoundToInt(x / 500f) * 500);

    // Tip ala Indonesia: tidak selalu ada. Kalau ada, besarnya kembalian dari pecahan Rp 5.000 berikutnya,
    // atau receh Rp 2.000 kalau harganya sudah pas.
    int MungkinTip(int bayar, float peluang)
    {
        if (KetenanganTracker.Instance != null && KetenanganTracker.Instance.Tingkat == TingkatKetenangan.Tenang)
            peluang += bonusPeluangTenang;
        if (Random.value >= Mathf.Clamp01(peluang)) return 0;

        int k = Mathf.Max(1000, kelipatanBayar);
        int kembalian = (k - bayar % k) % k;
        int tip = kembalian >= 1000 ? kembalian : tipReceh;
        return Mathf.Clamp(tip, 0, tipMaksimal);
    }

    // Pelanggan pergi karena menunggu terlalu lama.
    public void CatatPelangganPergi()
    {
        KecewaHariIni++;
        KetenanganTracker.Instance.Ubah(-3, "pelanggan menunggu terlalu lama");
    }

    // Dipakai "Ulangi Hari": kembalikan saldo ke nilai sebelum shift.
    public void AturUang(int nilai)
    {
        UbahUang(nilai - Uang);
    }

    public bool CobaBelanja(int jumlah)
    {
        if (jumlah < 0 || jumlah > Uang) return false;
        UbahUang(-jumlah);
        return true;
    }

    void UbahUang(int delta)
    {
        Uang += delta;
        OnUangBerubah?.Invoke(Uang);
    }

    // 1250000 -> "Rp 1.250.000"
    public static string Rupiah(int x) =>
        "Rp " + x.ToString("N0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', '.');
}
