using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// Sekali pakai: memindahkan rhythm game Jalur A dari GameFinal.unity ke Kedai.unity (scene yang ada di Build).
//   1. Delapan objek akar rhythm (lihat AKAR) dipindah utuh dari GameFinal ke Kedai.
//   2. Referensi ke objek yang ada di kedua scene (pemain, kamera, label HUD) diarahkan ke versi Kedai.
//   3. MesinKopiInteraksi dipasang di Kedai/ObjekInteraktif/MesinKopi.
//   4. UjiJalurB (pengganti rhythm sementara) dilepas dari scene, sesuai KONTRAK_JALUR_A.md.
//   5. RythmCamera dijadikan kamera Overlay di tumpukan kamera pemain (aman diulang).
// GameFinal.unity tidak disimpan, jadi berkasnya tetap utuh sebagai cadangan.
public static class GabungRhythm
{
    const string KEDAI = "Assets/Scenes/Kedai.unity";
    const string FINAL = "Assets/Scenes/GameFinal.unity";
    static readonly string[] AKAR =
        { "RythmController", "RythmStage", "RythmCanvas", "Spawner", "Conductor", "Judge", "ScoreManager", "Interaksi" };

    [MenuItem(MenuLastCommit.SISTEM + "7. Gabung Rhythm dari GameFinal ke Kedai", false, 7)]
    static void Gabung()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var kedai = EditorSceneManager.OpenScene(KEDAI, OpenSceneMode.Single);
        if (Akar(kedai, "RythmController") != null)
        {
            string hasil = RapikanKamera(kedai);
            EditorSceneManager.MarkSceneDirty(kedai);
            EditorSceneManager.SaveScene(kedai);
            EditorUtility.DisplayDialog("Gabung Rhythm", "Kedai.unity sudah punya rhythm.\n" + hasil, "OK");
            return;
        }

        var final = EditorSceneManager.OpenScene(FINAL, OpenSceneMode.Additive);
        var akar = AKAR.Select(n => Akar(final, n)).ToArray();
        var hilang = AKAR.Where((n, i) => akar[i] == null).ToArray();
        var rc = akar[0] != null ? akar[0].GetComponent<RhythmController>() : null;
        var inter = akar[7] != null ? akar[7].GetComponent<Interactor>() : null;
        var mesin = Cari(kedai, "Kedai/ObjekInteraktif/MesinKopi");
        if (hilang.Length > 0 || rc == null || inter == null || mesin == null || rc.player == null)
        {
            EditorSceneManager.CloseScene(final, true);
            EditorUtility.DisplayDialog("Gabung Rhythm dibatalkan",
                "Ada yang tidak ditemukan, tidak ada yang diubah.\n" +
                (hilang.Length > 0 ? "Objek GameFinal: " + string.Join(", ", hilang) + "\n" : "") +
                (mesin == null ? "Kedai/ObjekInteraktif/MesinKopi di Kedai.unity\n" : "") +
                (rc != null && rc.player == null ? "RhythmController.player kosong\n" : ""), "OK");
            return;
        }

        // Referensi ke objek yang ada di kedua scene diarahkan ke versi Kedai (dicari lewat jalur nama yang sama).
        var pemain = Cari(kedai, Jalur(rc.player.transform));
        if (pemain == null)
        {
            EditorSceneManager.CloseScene(final, true);
            EditorUtility.DisplayDialog("Gabung Rhythm dibatalkan", "Pemain '" + Jalur(rc.player.transform) + "' tidak ada di Kedai.unity.", "OK");
            return;
        }
        rc.player = pemain;
        if (rc.orderLabel != null)
        {
            var t = Cari(kedai, Jalur(rc.orderLabel.transform));
            rc.orderLabel = t != null ? t.GetComponent<TMP_Text>() : null;   // opsional di RhythmController
        }
        if (inter.cam != null)
        {
            var t = Cari(kedai, Jalur(inter.cam.transform));
            inter.cam = t != null ? t.GetComponent<Camera>() : null;          // null = Interactor memakai Camera.main
        }

        foreach (var g in akar) SceneManager.MoveGameObjectToScene(g, kedai);

        var mk = mesin.GetComponent<MesinKopiInteraksi>();
        if (mk == null) mk = mesin.AddComponent<MesinKopiInteraksi>();
        mk.rhythm = rc;

        int uji = 0;
        foreach (var r in kedai.GetRootGameObjects())
            foreach (var u in r.GetComponentsInChildren<UjiJalurB>(true)) { Object.DestroyImmediate(u); uji++; }

        EditorSceneManager.CloseScene(final, true);   // GameFinal.unity tidak disimpan
        string kamera = RapikanKamera(kedai);
        EditorSceneManager.MarkSceneDirty(kedai);
        EditorSceneManager.SaveScene(kedai);

        EditorUtility.DisplayDialog("Gabung Rhythm selesai",
            "Dipindah ke Kedai.unity: " + string.Join(", ", AKAR) + "\n" +
            "MesinKopiInteraksi dipasang di MesinKopi.\n" +
            "UjiJalurB dilepas: " + uji + "\n" +
            "Label pesanan: " + (rc.orderLabel != null ? "tersambung" : "kosong (opsional)") + "\n" + kamera + "\n\n" +
            "Kedai.unity sudah disimpan. Tekan Play untuk mencoba.", "OK");
    }

    // URP: dua kamera Base dengan depth sama dirender dalam urutan acak, jadi lintasan not bisa tertimpa
    // kamera pemain. Kamera rhythm dijadikan Overlay di tumpukan kamera pemain supaya selalu di atas.
    static string RapikanKamera(Scene s)
    {
        var stage = Akar(s, "RythmStage");
        var kameraRhythm = stage != null ? stage.GetComponentInChildren<Camera>(true) : null;
        var p = Cari(s, "PemainSementara/Kamera");
        var kameraPemain = p != null ? p.GetComponent<Camera>() : null;
        if (kameraRhythm == null || kameraPemain == null) return "Kamera rhythm: TIDAK ditemukan, cek manual";

        var dataRhythm = kameraRhythm.GetUniversalAdditionalCameraData();
        dataRhythm.renderType = CameraRenderType.Overlay;
        var dataPemain = kameraPemain.GetUniversalAdditionalCameraData();
        if (!dataPemain.cameraStack.Contains(kameraRhythm)) dataPemain.cameraStack.Add(kameraRhythm);
        EditorUtility.SetDirty(dataRhythm);
        EditorUtility.SetDirty(dataPemain);
        return "Kamera rhythm: Overlay di atas kamera pemain";
    }

    static GameObject Akar(Scene s, string nama) => s.GetRootGameObjects().FirstOrDefault(g => g.name == nama);

    static string Jalur(Transform t) => t.parent == null ? t.name : Jalur(t.parent) + "/" + t.name;

    static GameObject Cari(Scene s, string jalur)
    {
        var bagian = jalur.Split('/');
        var g = Akar(s, bagian[0]);
        if (g == null) return null;
        var t = bagian.Length > 1 ? g.transform.Find(string.Join("/", bagian.Skip(1))) : g.transform;
        return t != null ? t.gameObject : null;
    }
}
