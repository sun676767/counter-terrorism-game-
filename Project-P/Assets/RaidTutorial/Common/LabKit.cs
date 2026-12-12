using TMPro;
using UnityEngine;

// 샌드박스용 지형지물 생성 도우미. 게임 본편과 같은 재질(RaidArt.Surface)과 팔레트를 쓴다.
public static class LabKit
{
    public static readonly Color Ground = Hex("#596c6c"), Concrete = Hex("#aebcb1"), Blue = Hex("#325758"),
        Dark = Hex("#243c43"), Iron = Hex("#567071"), Orange = Hex("#e09550"), Cream = Hex("#e1dbbc"),
        Teal = new(.40f, .88f, .77f), Amber = new(.99f, .65f, .34f);

    public static Color Hex(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }

    /// 충돌체가 있는 상자. position 은 바닥 중앙(밑면 중심) 기준.
    public static GameObject Block(string name, Transform parent, Vector3 floorCenter, Vector3 size, Color color, float yaw = 0)
    {
        var block = RaidGame.Shape(name, PrimitiveType.Cube, parent, floorCenter + Vector3.up * size.y * .5f, size, color);
        block.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        return block;
    }

    /// 충돌체가 없는 장식용 도형.
    public static GameObject Decal(string name, PrimitiveType type, Transform parent, Vector3 position, Vector3 size, Color color)
    {
        var shape = RaidGame.Shape(name, type, parent, position, size, color);
        var c = shape.GetComponent<Collider>();
        c.enabled = false; // Destroy 는 프레임 끝에 일어나므로 먼저 꺼서 이번 프레임 판정에서도 빠지게
        Object.Destroy(c);
        return shape;
    }

    public static void Floor(Transform parent, float size, Vector3 center = default)
    {
        Block("Lab floor", parent, center + Vector3.down * .5f, new Vector3(size, .5f, size), Ground);
    }

    /// 월드 공간 글자 (RaidStation.Sign 과 같은 방식)
    public static TextMeshPro Sign(Transform parent, TMP_FontAsset font, string text, Vector3 position, Quaternion rotation, float size, Color color)
    {
        var label = new GameObject(text).AddComponent<TextMeshPro>();
        label.transform.SetParent(parent, false);
        label.transform.SetLocalPositionAndRotation(position, rotation);
        label.font = font; label.text = text; label.fontSize = size * 10; label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap; label.rectTransform.sizeDelta = new Vector2(9, 2);
        return label;
    }

    /// 바닥에 5 m 간격 눈금자를 깐다. 거리 표시가 맞는지 눈으로 검증하는 용도.
    public static void Ruler(Transform parent, TMP_FontAsset font, Vector3 origin, int marks, float spacing = 5)
    {
        for (int i = 1; i <= marks; i++)
        {
            Vector3 p = origin + Vector3.forward * (i * spacing);
            Decal("Ruler mark", PrimitiveType.Cube, parent, p + Vector3.up * .006f, new Vector3(6, .012f, .08f), Orange);
            Sign(parent, font, $"{i * spacing:0} m", p + new Vector3(-3.6f, .02f, 0), Quaternion.Euler(90, 0, 0), .35f, Cream);
        }
    }
}
