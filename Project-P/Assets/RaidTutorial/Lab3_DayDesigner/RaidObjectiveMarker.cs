using UnityEngine;

// LAB 3 · 목표 표식 (인질 또는 폭탄 위치). 소탕(Sweep) 임무에서는 쓰이지 않는다.
public sealed class RaidObjectiveMarker : MonoBehaviour
{
    void OnDrawGizmos()
    {
        Vector3 c = transform.position + Vector3.up * .5f;
        Gizmos.color = new Color(.39f, .95f, .83f);
        Vector3[] tips = { Vector3.up * .5f, Vector3.down * .5f, Vector3.left * .3f, Vector3.right * .3f, Vector3.forward * .3f, Vector3.back * .3f };
        for (int i = 2; i < 6; i++)
        {
            Gizmos.DrawLine(c + tips[0], c + tips[i]);
            Gizmos.DrawLine(c + tips[1], c + tips[i]);
        }
        Gizmos.DrawWireSphere(transform.position, 2.35f * .5f);
    }
}
