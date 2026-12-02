using System;
using System.Collections.Generic;
using UnityEngine;

// Dekor yang bertambah mengikuti hari. Tambahan setelah hari 1 DIPILIH pemain, dibayar dengan uang kedai.
//
// Anak objek ini bernama "Hari1".."Hari5". Hari1 = perlengkapan dasar (gratis, selalu ada).
// Tiap pagi, setelah monolog pagi selesai, paket tertua yang sudah tersedia dan belum dibeli ditawarkan:
//   - Sisa uang setelah membeli harus >= cadangan modal bahan (lihat "Anggaran"), kalau tidak paket tidak ditawarkan.
//   - Pemain memilih [1] Beli atau [2] Nanti saja. Beli -> uang berkurang, grup HariN menyala. Paket renovasi
//     juga menyalakan objek Tahap2 (poster, tanaman besar, kursi bar, lampu gantung meja).
//   - Nanti saja -> ditawarkan lagi besok pagi; uangnya bisa dipakai untuk upgrade di menu Tab.
// Dulu paket dibeli otomatis; itu membuat pemain jarang memakai menu upgrade, jadi sekarang pemain yang memutuskan.
//
// Harga dan isi tiap paket bisa diubah di Inspector. Alasan posisi tiap benda: Assets/JalurB/DEKOR_TATA_LETAK.md
public class DekorBertahap : MonoBehaviour
{
    [Serializable]
    public class Paket
    {
        public int hari;
        public int biaya;
        [Tooltip("Daftar barang, ditulis seperti kalimat. Dipakai di monolog.")]
        public string barang;
        [Tooltip("Paket renovasi: ikut menyalakan objek Tahap2")]
        public bool renovasiTahap2;
    }

    public Paket[] paket =
    {
        new Paket { hari = 2, biaya = 60000,  barang = "lampu dinding, gantungan jaket, dan tanaman kecil untuk counter" },
        new Paket { hari = 3, biaya = 90000,  barang = "etalase kue, rak toples kopi, sekarung biji kopi, dan tempat payung" },
        new Paket { hari = 4, biaya = 250000, barang = "poster, tanaman besar, kursi bar, lampu gantung di tiap meja, papan neon, dan bangku jendela", renovasiTahap2 = true },
        new Paket { hari = 5, biaya = 25000,  barang = "vas bunga untuk meja yang nanti diduduki Ibu" },
    };

    // Anggaran: belanja dekor tidak boleh menghabiskan uang kedai. Selalu disisakan modal bahan baku
    // (kopi, susu, gula aren) untuk besok. Biaya bahan minuman kafe sekitar 15-25% dari harga jual,
    // jadi cadangan = 25% dari rata-rata pemasukan harian, minimal Rp 50.000 (= modal awal kedai).
    [Header("Anggaran")]
    [Tooltip("Cadangan modal paling kecil yang selalu disisakan setelah belanja dekor")]
    public int cadanganMinimal = 50000;
    [Tooltip("Cadangan = persen ini x rata-rata pemasukan harian (biaya bahan baku untuk satu hari)")]
    [Range(0f, 1f)] public float persenModalBahan = 0.25f;

    int Cadangan(EconomyManager eco) =>
        Mathf.Max(cadanganMinimal, Mathf.RoundToInt(eco.RataRataHarian * persenModalBahan / 1000f) * 1000);

    static readonly InfoPembicara Batin = new InfoPembicara { nama = "Aku", peran = "dalam hati" };
    readonly HashSet<int> terbeli = new HashSet<int>();
    bool sudahDaftar;

    void Start()
    {
        Terapkan();
        Daftar();
        // Upgrade "Dekorasi dan Rak Buku" tidak punya efek maupun visual; perannya digantikan paket dekor di sini.
        if (UpgradeManager.Instance != null)
            UpgradeManager.Instance.semuaUpgrade.RemoveAll(u => u != null && u.name == "Upgrade_Dekorasi");
    }

    void OnEnable() => Daftar();

    void OnDisable()
    {
        if (DayManager.Instance != null) DayManager.Instance.OnMonologPagiSelesai -= Belanja;
        sudahDaftar = false;
    }

    void Daftar()
    {
        if (sudahDaftar || DayManager.Instance == null) return;
        DayManager.Instance.OnMonologPagiSelesai += Belanja;
        sudahDaftar = true;
    }

    // Dipanggil DayManager tiap pagi setelah monolog pagi selesai: tawarkan satu paket, pemain yang memutuskan.
    void Belanja(int hari)
    {
        var eco = EconomyManager.Instance;
        int cadangan = Cadangan(eco);

        Paket tawar = null, baruTerlalu = null;
        foreach (var p in paket)
        {
            if (p.hari > hari || terbeli.Contains(p.hari)) continue;
            if (eco.Uang - p.biaya >= cadangan) { if (tawar == null || p.hari < tawar.hari) tawar = p; }
            else if (p.hari == hari) baruTerlalu = p;
        }

        var baris = new List<BarisDialog>();
        void Kata(string isi) => baris.Add(new BarisDialog { pembicara = Batin.nama, isi = isi });
        var data = ScriptableObject.CreateInstance<DialogueData>();

        if (tawar == null)
        {
            // Hanya diingatkan di hari paketnya muncul, supaya tidak mengulang keluhan yang sama tiap pagi.
            if (baruTerlalu == null) { Destroy(data); return; }
            Kata($"Aku ingin membeli {baruTerlalu.barang} seharga {EconomyManager.Rupiah(baruTerlalu.biaya)}. " +
                 $"Tapi uang kedai baru {EconomyManager.Rupiah(eco.Uang)}, dan {EconomyManager.Rupiah(cadangan)} harus kusisakan untuk kopi dan susu besok. Nanti saja.");
            data.baris = baris.ToArray();
            DialogueManager.Instance.Mulai(data, _ => Destroy(data), Batin);
            return;
        }

        int sisa = eco.Uang - tawar.biaya;
        Kata(tawar.renovasiTahap2
            ? $"Uang kedai {EconomyManager.Rupiah(eco.Uang)}. Kedai bisa kurenovasi: {tawar.barang}. Biayanya {EconomyManager.Rupiah(tawar.biaya)}."
            : $"Uang kedai {EconomyManager.Rupiah(eco.Uang)}. Aku bisa membeli {tawar.barang} seharga {EconomyManager.Rupiah(tawar.biaya)}.");
        data.baris = baris.ToArray();
        data.pilihan = new[]
        {
            new PilihanDialog { teks = "Beli sekarang (" + EconomyManager.Rupiah(tawar.biaya) + ")",
                                balasan = "Oke, kubeli. Sisa uang kedai " + EconomyManager.Rupiah(sisa) + "." },
            new PilihanDialog { teks = "Nanti saja",
                                balasan = "Uangnya kusimpan dulu. Mungkin lebih baik untuk upgrade kedai [Tab]." },
        };
        var p0 = tawar;
        DialogueManager.Instance.Mulai(data, pilih =>
        {
            if (pilih == 0 && EconomyManager.Instance.CobaBelanja(p0.biaya)) { terbeli.Add(p0.hari); Terapkan(); }
            Destroy(data);
        }, Batin);
    }

    // Nyalakan grup yang sudah dibeli; Hari1 selalu menyala.
    void Terapkan()
    {
        foreach (Transform anak in transform)
        {
            if (!anak.name.StartsWith("Hari")) continue;
            if (int.TryParse(anak.name.Substring(4), out int n)) anak.gameObject.SetActive(n <= 1 || terbeli.Contains(n));
        }
        foreach (var p in paket)
            if (p.renovasiTahap2 && terbeli.Contains(p.hari) && DayManager.Instance != null)
                DayManager.Instance.AktifkanTahap2();
    }
}
