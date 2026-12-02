using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public float kecepatanJalan = 2.8f;
    public float kecepatanLari = 5.5f;
    public float sensitivitas = 2f;
    public float batasPitch = 70f;
    public float gravitasi = -18f;

    CharacterController cc;
    Transform kamera;
    float pitch;
    float kecepatanY;

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        var cam = GetComponentInChildren<Camera>(true);
        if (cam != null) kamera = cam.transform;
    }

    void Update()
    {
        bool terhalang = UIStatus.MenghalangiPemain;

        // Menoleh hanya saat kursor terkunci dan tidak ada layar terbuka
        if (!terhalang && Cursor.lockState == CursorLockMode.Locked)
        {
            transform.Rotate(0f, Input.GetAxis("Mouse X") * sensitivitas, 0f);
            pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * sensitivitas, -batasPitch, batasPitch);
            if (kamera != null) kamera.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        Vector3 arah = Vector3.zero;
        if (!terhalang)
        {
            arah = transform.right * Input.GetAxisRaw("Horizontal") +
                   transform.forward * Input.GetAxisRaw("Vertical");
            if (arah.sqrMagnitude > 1f) arah.Normalize();
        }

        if (cc.isGrounded && kecepatanY < 0f) kecepatanY = -2f;
        kecepatanY += gravitasi * Time.deltaTime;

        float v = Input.GetKey(KeyCode.LeftShift) ? kecepatanLari : kecepatanJalan;
        cc.Move((arah * v + Vector3.up * kecepatanY) * Time.deltaTime);
    }
}