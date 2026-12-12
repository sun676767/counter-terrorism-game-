using UnityEngine;

// LAB 3 · 엄폐물 데이터(RaidCoverSpec)를 실제 오브젝트로 짓는다.
// 충돌은 루트의 BoxCollider(또는 드럼통의 CapsuleCollider) 하나뿐이고, 나머지는 장식이다.
// 게임(RaidDayModule.Furnish)과 디자이너 미리보기(RaidDayDesigner)가 같은 함수를 쓴다.
public static class RaidCoverBuilder
{
    public static GameObject Build(Transform parent, RaidCoverSpec spec)
    {
        var root = new GameObject($"Cover ({spec.kind})");
        root.transform.SetParent(parent, false);
        root.transform.SetLocalPositionAndRotation(spec.position, Quaternion.Euler(0, spec.yaw, 0));
        Vector3 s = spec.size;
        switch (spec.kind)
        {
            case RaidCoverKind.Crate:
                Solid(root, s);
                Piece(root, "Crate body", new Vector3(0, s.y * .5f, 0), s, LabKit.Iron);
                Piece(root, "Strap", new Vector3(0, s.y * .5f, 0), new Vector3(s.x * 1.02f, s.y * .12f, s.z * 1.02f), LabKit.Orange);
                Piece(root, "Lid", new Vector3(0, s.y - .02f, 0), new Vector3(s.x * .9f, .05f, s.z * .9f), LabKit.Dark);
                break;
            case RaidCoverKind.Barrier:
                Solid(root, s);
                Piece(root, "Barrier body", new Vector3(0, s.y * .5f, 0), s, LabKit.Concrete);
                Piece(root, "Hazard stripe", new Vector3(0, s.y * .82f, 0), new Vector3(s.x * 1.01f, s.y * .1f, s.z * 1.01f), LabKit.Orange);
                Piece(root, "Skirt", new Vector3(0, .06f, 0), new Vector3(s.x * 1.03f, .12f, s.z * 1.06f), LabKit.Blue);
                break;
            case RaidCoverKind.Wall:
                Solid(root, s);
                Piece(root, "Partition", new Vector3(0, s.y * .5f, 0), s, LabKit.Concrete);
                Piece(root, "Base board", new Vector3(0, .2f, 0), new Vector3(s.x * 1.01f, .4f, s.z * 1.08f), LabKit.Blue);
                Piece(root, "Cap", new Vector3(0, s.y - .03f, 0), new Vector3(s.x * 1.02f, .06f, s.z * 1.15f), LabKit.Dark);
                break;
            case RaidCoverKind.Console:
                Solid(root, s);
                Piece(root, "Console body", new Vector3(0, s.y * .5f, 0), s, LabKit.Blue);
                Piece(root, "Console top", new Vector3(0, s.y + .02f, 0), new Vector3(s.x * 1.06f, .08f, s.z * 1.05f), LabKit.Iron);
                for (int j = -1; j <= 1; j++)
                    Piece(root, "Vent", new Vector3(j * s.x * .3f, s.y * .5f, -s.z * .51f), new Vector3(.07f, s.y * .88f, .035f), LabKit.Iron);
                break;
            case RaidCoverKind.Drum:
                var capsule = root.AddComponent<CapsuleCollider>();
                capsule.radius = Mathf.Min(s.x, s.z) * .5f; capsule.height = s.y; capsule.center = Vector3.up * s.y * .5f;
                var holder = new GameObject("Drum art").transform;
                holder.SetParent(root.transform, false);
                holder.localScale = new Vector3(s.x / .9f, s.y / 1.1f, s.z / .9f);
                RaidArt.Model("ServiceDrum", holder);
                break;
        }
        return root;
    }

    static void Solid(GameObject root, Vector3 size)
    {
        var box = root.AddComponent<BoxCollider>();
        box.center = Vector3.up * size.y * .5f; box.size = size;
    }

    static void Piece(GameObject root, string name, Vector3 localPosition, Vector3 size, Color color)
    {
        var piece = RaidGame.Shape(name, PrimitiveType.Cube, root.transform, localPosition, size, color);
        var c = piece.GetComponent<Collider>();
        c.enabled = false; // 장식 조각은 판정에서 즉시 빠진다 (충돌은 루트의 상자 하나)
        Object.Destroy(c);
    }
}
