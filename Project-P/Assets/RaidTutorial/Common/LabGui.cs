using UnityEngine;

// 샌드박스 조작 패널(IMGUI). OnGUI 안에서만 호출한다.
// 화면 높이에 맞춰 확대하므로 4K 모니터에서도 글씨가 읽힌다.
public static class LabGui
{
    static GUIStyle panel, heading, line, small;
    static Texture2D fill;
    static float scale = 1;
    public static Rect ScreenRect { get; private set; }

    static void Styles()
    {
        if (panel != null && fill) return;
        fill = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
        fill.SetPixel(0, 0, new Color(.055f, .102f, .126f, .92f)); fill.Apply();
        panel = new GUIStyle(GUI.skin.box) { padding = new RectOffset(12, 12, 10, 10), alignment = TextAnchor.UpperLeft };
        panel.normal.background = fill;
        heading = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, fontSize = 15 };
        heading.normal.textColor = new Color(.40f, .88f, .77f);
        line = new GUIStyle(GUI.skin.label) { fontSize = 13, richText = true, wordWrap = true };
        line.normal.textColor = new Color(.95f, .94f, .87f);
        small = new GUIStyle(line) { fontSize = 11 };
        small.normal.textColor = new Color(.67f, .77f, .75f);
    }

    public static void Begin(Rect area, string title)
    {
        Styles();
        scale = Mathf.Max(1, Screen.height / 900f);
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        ScreenRect = new Rect(area.x * scale, area.y * scale, area.width * scale, area.height * scale);
        GUILayout.BeginArea(area, panel);
        GUILayout.Label(title, heading);
    }

    public static void End()
    {
        GUILayout.EndArea();
        GUI.matrix = Matrix4x4.identity;
    }

    /// 마우스(Input System 좌표, 원점 좌하단)가 패널 위에 있는가?
    public static bool Contains(Vector2 mouse) => ScreenRect.Contains(new Vector2(mouse.x, Screen.height - mouse.y));

    public static void Text(string text) => GUILayout.Label(text, line);
    public static void Hint(string text) => GUILayout.Label(text, small);
    public static void Space() => GUILayout.Space(6);

    public static bool Toggle(string label, bool value) => GUILayout.Toggle(value, " " + label);

    public static bool Button(string label) => GUILayout.Button(label);

    public static float Slider(string label, float value, float min, float max, string format = "0.00")
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(label, line, GUILayout.Width(130));
        value = GUILayout.HorizontalSlider(value, min, max, GUILayout.ExpandWidth(true));
        GUILayout.Label(value.ToString(format), line, GUILayout.Width(46));
        GUILayout.EndHorizontal();
        return value;
    }

    public static void Meter(string label, float value01, Color color)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(label, line, GUILayout.Width(130));
        Rect r = GUILayoutUtility.GetRect(10, 12, GUILayout.ExpandWidth(true));
        GUI.color = new Color(1, 1, 1, .15f); GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = color; GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(value01), r.height), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUILayout.Label(value01.ToString("0.00"), line, GUILayout.Width(46));
        GUILayout.EndHorizontal();
    }
}
