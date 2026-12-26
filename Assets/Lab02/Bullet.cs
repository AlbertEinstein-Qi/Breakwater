using UnityEngine;

public class Bullet : MonoBehaviour
{
    float remaining = 3;
    void Update()
    {
        float step = 12 * Time.deltaTime;
        if (Physics.SphereCast(transform.position, .12f, transform.forward, out RaycastHit hit,
            step, SimpleFSM.Walls | (1 << 9)))
        {
            var p = hit.collider.GetComponent<LabPlayer>();
            if (p) p.Hit();
            Destroy(gameObject);
            return;
        }
        transform.position += transform.forward * step;
        remaining -= Time.deltaTime;
        if (remaining <= 0) Destroy(gameObject);
    }
}
