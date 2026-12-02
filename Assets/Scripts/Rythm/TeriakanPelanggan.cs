using UnityEngine;
using TMPro;

public class TeriakanPelanggan : MonoBehaviour
{
    public RhythmController rhythm;
    public TMP_Text teks;
    public RectTransform area;          // biasanya GangguanCanvas
    public Vector2 jeda = new Vector2(1.2f, 2.4f);
    public float lama = 1.1f;

    public string[] kalimat =
    {
        "KOPINYA MANA?!",
        "LAMA BANGET!",
        "CEPETAN DONG!",
        "AKU BURU-BURU!",
        "HALO?! ADA ORANG?!"
    };

    float timer, sisa;
    RectTransform rt;

    void Awake()
    {
        if (teks == null) teks = GetComponent<TMP_Text>();
        rt = teks.rectTransform;
        teks.text = "";
        timer = Random.Range(jeda.x, jeda.y);
    }

    void Update()
    {
        bool aktif = DisruptionManager.Instance != null &&
                     DisruptionManager.Instance.Ada(TipeGangguan.PelangganRewel) &&
                     rhythm != null && rhythm.IsRunning;

        if (sisa > 0f)
        {
            sisa -= Time.deltaTime;
            float umur = lama - sisa;
            float pop = Mathf.Lerp(1.5f, 1f, Mathf.Clamp01(umur / 0.15f));
            rt.localScale = Vector3.one * pop;

            Color c = teks.color;
            c.a = Mathf.Clamp01(sisa / 0.3f);
            teks.color = c;

            if (sisa <= 0f) teks.text = "";
            return;
        }

        if (!aktif) return;

        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            timer = Random.Range(jeda.x, jeda.y);
            Muncul();
        }
    }

    void Muncul()
    {
        if (SfxPlayer.Instance != null) SfxPlayer.Play(SfxPlayer.Instance.rewel);
        if (kalimat == null || kalimat.Length == 0) return;

        teks.text = kalimat[Random.Range(0, kalimat.Length)];
        Color c = teks.color;
        c.a = 1f;
        teks.color = c;

        Vector2 setengah = area != null ? area.rect.size * 0.5f : new Vector2(800f, 400f);
        rt.anchoredPosition = new Vector2(
            Random.Range(-setengah.x * 0.6f, setengah.x * 0.6f),
            Random.Range(-setengah.y * 0.5f, setengah.y * 0.5f));
        rt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-8f, 8f));

        sisa = lama;
    }
}