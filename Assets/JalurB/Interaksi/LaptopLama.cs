using System.Collections.Generic;
using UnityEngine;

// Laptop lama di sudut (GDD slide 17, 19).
// Judulnya "5 hari, 1 keputusan", jadi tawaran kerja sudah ada sejak hari pertama:
//   Hari >= hariEmailTawaran   : email tawaran (posisi, gaji {gaji}, jawab dalam lima hari).
//   Hari >= hariEmailPengingat : email susulan dari HR yang menagih jawaban besok,
//                                lalu tokoh membandingkannya dengan proyeksi kedai ({proyeksi}).
// Selama ada email yang belum dibaca, laptop diberi penanda "!" di layar (PenandaTugas)
// dan kartu info pagi di HUD mengingatkan pemain.
public class LaptopLama : MonoBehaviour, IInteraktif
{
    public static LaptopLama Aktif { get; private set; }

    [Tooltip("Hari email tawaran masuk. 1 = sudah ada sejak awal permainan.")]
    public int hariEmailTawaran = 1;
    [Tooltip("Hari email susulan dari HR yang menagih jawaban.")]
    public int hariEmailPengingat = 4;

    [Tooltip("Dipakai hanya kalau belum ada email sama sekali (hariEmailTawaran > 1).")]
    public DialogueData monologSebelum;
    public DialogueData emailTawaran;

    [Header("Email susulan HR (teks bisa diubah di Inspector)")]
    [TextArea(2, 4)]
    public string[] isiPengingat =
    {
        "Halo, kami masih menunggu jawabanmu untuk posisi Software Engineer.",
        "Mohon konfirmasi paling lambat besok. Kalau setuju, kamu bisa mulai Senin dengan gaji {gaji} per bulan."
    };
    [TextArea(2, 4)]
    public string[] batinPengingat =
    {
        "Besok. Kalau dihitung, kedai ini baru menghasilkan sekitar {proyeksi} sebulan."
    };

    public bool EmailSudahDibaca { get; private set; }
    public bool PengingatSudahDibaca { get; private set; }

    static readonly InfoPembicara Email = new InfoPembicara { nama = "Email", peran = "kotak masuk" };
    static readonly InfoPembicara Batin = new InfoPembicara { nama = "Aku", peran = "dalam hati" };

    int Hari => DayManager.Instance != null ? DayManager.Instance.HariIni : 1;
    bool AdaTawaran => Hari >= hariEmailTawaran && emailTawaran != null;
    bool AdaPengingat => Hari >= hariEmailPengingat && isiPengingat != null && isiPengingat.Length > 0;

    // Dibaca PenandaTugas dan HUDUI.
    public bool AdaEmailBaru => (AdaTawaran && !EmailSudahDibaca) || (AdaPengingat && !PengingatSudahDibaca);

    public string Petunjuk
    {
        get
        {
            if (AdaTawaran && !EmailSudahDibaca) return "[E] Baca email tawaran kerja";
            if (AdaPengingat && !PengingatSudahDibaca) return "[E] Email baru dari HR";
            return AdaTawaran ? "[E] Buka email" : "[E] Laptop lama";
        }
    }

    public bool BisaDipakai =>
        DayManager.Instance != null &&
        DayManager.Instance.Fase != FaseHari.Selesai &&
        DialogueManager.Instance != null &&
        !DialogueManager.Instance.IsActive &&
        !UIStatus.MenghalangiPemain;

    void Awake() => Aktif = this;

    void OnDestroy()
    {
        if (Aktif == this) Aktif = null;
    }

    public void Interaksi()
    {
        if (!BisaDipakai) return;

        if (!AdaTawaran)
        {
            if (monologSebelum != null) DialogueManager.Instance.Mulai(monologSebelum, null, Batin);
            return;
        }

        // Email tawaran ditampilkan kalau belum dibaca, atau kalau belum ada email susulan.
        // Email susulan ditampilkan mulai harinya (dibaca ulang kalau pemain membuka laptop lagi).
        var baris = new List<BarisDialog>();
        bool bacaTawaran = !EmailSudahDibaca || !AdaPengingat;
        if (bacaTawaran && emailTawaran.baris != null) baris.AddRange(emailTawaran.baris);
        if (AdaPengingat)
        {
            foreach (var s in isiPengingat) baris.Add(new BarisDialog { pembicara = Email.nama, isi = s });
            if (batinPengingat != null)
                foreach (var s in batinPengingat) baris.Add(new BarisDialog { pembicara = Batin.nama, isi = s });
        }
        if (baris.Count == 0) return;

        var data = ScriptableObject.CreateInstance<DialogueData>();
        data.baris = baris.ToArray();
        data.pilihan = new PilihanDialog[0];

        bool pengingatIkut = AdaPengingat;
        DialogueManager.Instance.Mulai(data, _ =>
        {
            EmailSudahDibaca = true;
            if (pengingatIkut) PengingatSudahDibaca = true;
            Destroy(data);
        }, Email);
    }
}
