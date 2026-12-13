using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
public class ArabaKontrol : MonoBehaviour
{
    [Header("Surus")]
    public float azamiHiz = 30f;        // m/s (~108 km/s)
    public float azamiGeriHiz = 8f;
    public float hizlanma = 12f;
    public float fren = 28f;
    public float surtunme = 5f;

    [Header("Direksiyon")]
    public float azamiAci = 32f;        // dusuk hizda
    public float yuksekHizAcisi = 9f;   // azami hizda
    public float direksiyonHizi = 120f; // derece/sn

    [Header("Tekerlek")]
    public float tekerYaricapi = 0.43f;
    public float dingilMesafesi = 2.87f;

    Rigidbody rb;
    Transform[] tekerler;
    Quaternion[] baslangic;
    bool[] onTeker;
    float gaz, yon, aci, donus;
    bool elFreni;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.mass = 1200f;
        rb.centerOfMass = new Vector3(0f, 0.3f, 0f);
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

        var kutu = GetComponent<BoxCollider>();
        kutu.center = new Vector3(0f, 0.6f, 0f);
        kutu.size = new Vector3(2.2f, 1.2f, 4.6f);
        kutu.material = new PhysicsMaterial
        {
            dynamicFriction = 0f,
            staticFriction = 0f,
            frictionCombine = PhysicsMaterialCombine.Minimum
        };

        var liste = new System.Collections.Generic.List<Transform>();
        foreach (var t in GetComponentsInChildren<Transform>())
            if (t.name.StartsWith("Teker_")) liste.Add(t);
        tekerler = liste.ToArray();
        if (tekerler.Length != 4)
            Debug.LogWarning("4 tekerlek bekleniyordu, bulunan: " + tekerler.Length);

        baslangic = new Quaternion[tekerler.Length];
        onTeker = new bool[tekerler.Length];
        for (int i = 0; i < tekerler.Length; i++)
        {
            // Arabaya gore durus: modelin eksenleri ne olursa olsun dogru doner
            baslangic[i] = Quaternion.Inverse(transform.rotation) * tekerler[i].rotation;
            onTeker[i] = tekerler[i].name.StartsWith("Teker_On");
        }
    }

    void Update()
    {
        var k = Keyboard.current;
        if (k == null) return;

        gaz = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1f : 0f)
            - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1f : 0f);
        yon = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1f : 0f)
            - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1f : 0f);
        elFreni = k.spaceKey.isPressed;

        float hiz = Vector3.Dot(rb.linearVelocity, transform.forward);
        float sinir = Mathf.Lerp(azamiAci, yuksekHizAcisi, Mathf.Abs(hiz) / azamiHiz);
        aci = Mathf.MoveTowards(aci, yon * sinir, direksiyonHizi * Time.deltaTime);

        // Donus (derece) = alinan yol / cevre * 360
        donus = Mathf.Repeat(donus + hiz * Time.deltaTime / (2f * Mathf.PI * tekerYaricapi) * 360f, 360f);

        for (int i = 0; i < tekerler.Length; i++)
        {
            float direksiyon = onTeker[i] ? aci : 0f;
            tekerler[i].rotation = transform.rotation
                * Quaternion.Euler(0f, direksiyon, 0f)
                * Quaternion.Euler(donus, 0f, 0f)
                * baslangic[i];
        }
    }

    void FixedUpdate()
    {
        bool yerde = Physics.Raycast(transform.position + transform.up * 0.5f, -transform.up, 0.8f);
        if (!yerde) return;

        float hiz = Vector3.Dot(rb.linearVelocity, transform.forward);

        if (elFreni) hiz = Mathf.MoveTowards(hiz, 0f, fren * Time.fixedDeltaTime);
        else if (gaz == 0f) hiz = Mathf.MoveTowards(hiz, 0f, surtunme * Time.fixedDeltaTime);
        else
        {
            bool tersYon = hiz * gaz < -0.1f;
            float hedef = gaz > 0f ? azamiHiz : -azamiGeriHiz;
            hiz = Mathf.MoveTowards(hiz, tersYon ? 0f : hedef,
                                    (tersYon ? fren : hizlanma) * Time.fixedDeltaTime);
        }

        Vector3 v = transform.forward * hiz;
        v.y = rb.linearVelocity.y;
        rb.linearVelocity = v;

        // Bisiklet modeli: acisal hiz = hiz * tan(aci) / dingil mesafesi
        float donusHizi = hiz * Mathf.Tan(aci * Mathf.Deg2Rad) / dingilMesafesi;
        rb.angularVelocity = Vector3.up * donusHizi;
    }
}
