using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Penanda "!" di layar untuk benda yang perlu dicek pemain:
//   - Laptop lama : ada email yang belum dibaca (tawaran kerja hari 1, email susulan HR hari 4)
//   - Papan menu  : ada menu yang harganya belum dicek (hari 1, atau menu baru di hari 3)
// Penanda mengikuti posisi benda di layar. Kalau benda di luar layar atau di belakang pemain,
// penanda menempel di tepi layar dengan panah yang menunjuk ke arah benda itu.
// Hanya tampil di fase Pagi dan hilang selama dialog, intro, atau layar lain terbuka.
// Dipasang otomatis oleh PasangOtomatis di JalurB_Managers.
public class PenandaTugas : MonoBehaviour
{
    [Tooltip("Jarak penanda dari tepi layar (piksel pada resolusi 1080p)")]
    public float jarakTepi = 100f;
    [Tooltip("Tinggi penanda di atas benda (meter)")]
    public float tinggiDiAtasBenda = 0.3f;

    class Penanda
    {
        public string label;
        public Func<bool> perlu;
        public Func<Transform> target;

        public RectTransform akar, isi, panah, lingkaran, pil;
        public CanvasGroup grup;
        public Transform targetTerakhir;
        public Vector3 titikLokal;   // puncak benda, dalam koordinat lokal target
    }

    readonly List<Penanda> daftar = new List<Penanda>();
    RectTransform wadah;
    Canvas kanvas;

    void Start()
    {
        var k = GameObject.Find("Kanvas_UI");
        var hud = k != null ? k.transform.Find("HUD") : null;
        if (hud == null) { enabled = false; return; }
        kanvas = k.GetComponent<Canvas>();

        wadah = GayaUI.Kotak("PenandaTugas", hud, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        GayaUI.Penuh(wadah);
        wadah.SetAsFirstSibling();   // di belakang kartu HUD lain

        Tambah("Email baru", () => LaptopLama.Aktif != null && LaptopLama.Aktif.AdaEmailBaru,
               () => LaptopLama.Aktif != null ? LaptopLama.Aktif.transform : null);
        Tambah("Cek harga menu", () => PapanHarga.AdaMenuBelumDicek, () => PapanHarga.Objek);
    }

    void Tambah(string label, Func<bool> perlu, Func<Transform> target)
    {
        var p = new Penanda { label = label, perlu = perlu, target = target };

        p.akar = GayaUI.Kotak("Penanda_" + label, wadah, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60f, 60f));
        p.grup = p.akar.gameObject.AddComponent<CanvasGroup>();
        p.grup.alpha = 0f;
        p.grup.blocksRaycasts = false;
        p.grup.interactable = false;

        // Panah: persegi kecil diputar 45 derajat, digeser ke arah benda saat penanda di tepi layar.
        p.panah = GayaUI.KotakPanel("Panah", p.akar, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22f, 22f), GayaUI.EMAS, 3).rectTransform;

        p.isi = GayaUI.Kotak("Isi", p.akar, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60f, 60f));
        p.lingkaran = GayaUI.KotakPanel("Lingkaran", p.isi, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(52f, 52f), GayaUI.EMAS, 26).rectTransform;
        var tepi = p.lingkaran.gameObject.AddComponent<Outline>();
        tepi.effectColor = new Color(0f, 0f, 0f, 0.45f);
        tepi.effectDistance = new Vector2(2f, -2f);
        GayaUI.Teks("Tanda", p.lingkaran, "!", 34f, GayaUI.PANEL_PEKAT, true, TextAlignmentOptions.Center,
                    new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), new Vector2(52f, 52f));

        var pil = GayaUI.KotakPanel("Label", p.isi, new Vector2(0.5f, 1f), new Vector2(0f, -66f), new Vector2(180f, 34f), GayaUI.PANEL, 12);
        var t = GayaUI.Teks("Teks", pil.transform, label, 19f, GayaUI.KRIM, true, TextAlignmentOptions.Center,
                            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(180f, 34f));
        t.textWrappingMode = TextWrappingModes.NoWrap;
        p.pil = (RectTransform)pil.transform;
        p.pil.sizeDelta = new Vector2(t.preferredWidth + 28f, 34f);

        daftar.Add(p);
    }

    void LateUpdate()
    {
        var cam = Camera.main;
        var hari = DayManager.Instance;
        bool boleh = cam != null && hari != null && hari.Fase == FaseHari.Pagi && !UIStatus.MenghalangiPemain;

        float skala = Screen.height / 1080f;
        var tengah = new Vector2(Screen.width, Screen.height) * 0.5f;
        float tepi = jarakTepi * skala;

        foreach (var p in daftar)
        {
            Transform tgt = boleh && p.perlu() ? p.target() : null;
            float alphaTujuan = 0f;

            if (tgt != null)
            {
                if (tgt != p.targetTerakhir) { p.targetTerakhir = tgt; p.titikLokal = tgt.InverseTransformPoint(Puncak(tgt)); }
                Vector3 dunia = tgt.TransformPoint(p.titikLokal);
                Vector3 layar = cam.WorldToScreenPoint(dunia);

                Vector2 arah = (Vector2)layar - tengah;
                bool diBelakang = layar.z < 0f;
                if (diBelakang) arah = -arah;
                if (arah.sqrMagnitude < 1f) arah = Vector2.down;

                float batasX = tengah.x - tepi, batasY = tengah.y - tepi;
                bool diLuar = diBelakang || Mathf.Abs(arah.x) > batasX || Mathf.Abs(arah.y) > batasY;
                if (diLuar)
                {
                    float k = Mathf.Min(batasX / Mathf.Max(0.001f, Mathf.Abs(arah.x)), batasY / Mathf.Max(0.001f, Mathf.Abs(arah.y)));
                    arah *= k;
                }
                Vector2 titikLayar = tengah + arah;

                // Ke koordinat kanvas
                var cam2 = kanvas != null && kanvas.renderMode != RenderMode.ScreenSpaceOverlay ? kanvas.worldCamera : null;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(wadah, titikLayar, cam2, out Vector2 lokal);

                float t = Time.unscaledTime;
                p.akar.anchoredPosition = lokal;
                p.isi.anchoredPosition = diLuar ? Vector2.zero : new Vector2(0f, Mathf.Sin(t * 3f) * 6f);
                p.lingkaran.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(t * 5f));

                p.panah.gameObject.SetActive(diLuar);
                // Label di bawah lingkaran; di tepi bawah layar dipindah ke atas supaya tidak terpotong.
                bool labelDiAtas = diLuar && arah.normalized.y < -0.5f;
                p.pil.anchoredPosition = new Vector2(0f, labelDiAtas ? 34f : -66f);
                if (diLuar)
                {
                    Vector2 n = arah.normalized;
                    p.panah.anchoredPosition = n * 38f;
                    p.panah.localRotation = Quaternion.Euler(0f, 0f, 45f);
                }

                // Redup kalau benda sedang dibidik (dekat crosshair), supaya petunjuk [E] tetap terbaca.
                float dariTengah = diLuar ? 9999f : arah.magnitude / skala;
                alphaTujuan = dariTengah < 110f ? 0.35f : 1f;
            }

            p.grup.alpha = Mathf.MoveTowards(p.grup.alpha, alphaTujuan, Time.unscaledDeltaTime * 4f);
        }
    }

    // Titik di atas bagian paling tinggi benda (pakai renderer anak-anaknya).
    Vector3 Puncak(Transform t)
    {
        var rs = t.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return t.position + Vector3.up * tinggiDiAtasBenda;
        Bounds b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return new Vector3(b.center.x, b.max.y + tinggiDiAtasBenda, b.center.z);
    }
}
