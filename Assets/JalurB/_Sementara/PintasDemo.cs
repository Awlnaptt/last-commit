using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Pintasan demo: K saat pagi = buka kedai (tanpa jalan ke pintu), K saat shift = akhiri shift (lompat ke rekap).
// Supaya presentasi cepat sampai hari 3-5.
// Hanya aktif di Editor dan Development Build; di build biasa tombol K tidak melakukan apa-apa.
// Dipasang otomatis oleh PasangOtomatis. Sebelumnya fitur ini ada di UjiJalurB (sudah dilepas dari scene).
public class PintasDemo : MonoBehaviour
{
    void Update()
    {
        if (!(Application.isEditor || Debug.isDebugBuild)) return;
        if (DayManager.Instance == null) return;
        if (UIStatus.MenghalangiPemain || (OrderManager.Instance != null && OrderManager.Instance.SedangMeracik)) return;
#if ENABLE_INPUT_SYSTEM
        bool k = Keyboard.current != null && Keyboard.current.kKey.wasPressedThisFrame;
#else
        bool k = Input.GetKeyDown(KeyCode.K);
#endif
        if (!k) return;
        if (DayManager.Instance.Fase == FaseHari.Pagi) DayManager.Instance.BukaKedai();   // tetap lewat cek papan harga
        else if (DayManager.Instance.Fase == FaseHari.Shift) DayManager.Instance.AkhiriShiftSekarang();
    }
}
