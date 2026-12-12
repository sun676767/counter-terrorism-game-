using UnityEngine;

public sealed class RaidOwnedMesh : MonoBehaviour
{
    public Mesh mesh;
    void OnDestroy() { if (mesh) Destroy(mesh); }
}
