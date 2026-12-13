using UnityEngine;

public class KameraTakip : MonoBehaviour
{
    public Transform hedef;
    public Vector3 uzaklik = new Vector3(0f, 3f, -8f);
    public float yumusaklik = 6f;

    void LateUpdate()
    {
        if (hedef == null) return;
        Vector3 istenen = hedef.position + Quaternion.Euler(0f, hedef.eulerAngles.y, 0f) * uzaklik;
        transform.position = Vector3.Lerp(transform.position, istenen, 1f - Mathf.Exp(-yumusaklik * Time.deltaTime));
        transform.LookAt(hedef.position + Vector3.up);
    }
}
