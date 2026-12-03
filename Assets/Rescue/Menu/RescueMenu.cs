using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public sealed class RescueMenu : MonoBehaviour
{
    [SerializeField] Texture2D titleArt;
    bool controls, loading;
    GUIStyle label;

    static readonly Color Paper = new Color32(252, 238, 212, 255);
    static readonly Color Ink = new Color32(28, 25, 25, 255);
    static readonly Color Ember = new Color32(255, 180, 70, 255);

    void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void Update()
    {
        var keys = Keyboard.current;
        if (loading || keys == null) return;
        if (controls && keys.escapeKey.wasPressedThisFrame) controls = false;
        else if (!controls && keys.enterKey.wasPressedThisFrame) Play();
    }

    void Play()
    {
        if (loading) return;
        loading = true;
        SceneManager.LoadSceneAsync("RescueMission");
    }

    static void Fill(Rect rect, Color color)
    {
        var previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }

    void Text(Rect rect, string value, int size, Color color, FontStyle weight = FontStyle.Normal)
    {
        label.fontSize = size;
        label.fontStyle = weight;
        label.normal.textColor = color;
        GUI.Label(rect, value, label);
    }

    bool Button(Rect rect, string value, bool primary)
    {
        bool hover = rect.Contains(Event.current.mousePosition);
        Fill(rect, primary ? (hover ? Paper : Ember) : (hover ? new Color32(74,59,46,255) : new Color32(50,43,39,255)));
        Text(new Rect(rect.x+20,rect.y,rect.width-40,rect.height),value,21,primary ? Ink : Paper,FontStyle.Bold);
        return GUI.Button(rect, GUIContent.none, GUIStyle.none);
    }

    void OnGUI()
    {
        label ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, padding = new RectOffset() };
        // Fit the title and navigation as one composition on both wide and narrow windows.
        float scale = Mathf.Min(Screen.width/880f, Screen.height/610f);
        float width = Screen.width/scale, height = Screen.height/scale;
        var previous = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale,scale,1));
        Fill(new Rect(0,0,width,height), Ink);
        float left = (width-832)/2, top = (height-560)/2;
        Rect banner = new Rect(left,top,832,331);
        if (titleArt) GUI.DrawTextureWithTexCoords(banner,titleArt,new Rect(137f/1922,0,1706f/1922,1));
        Fill(new Rect(left, banner.yMax,832,3), Ember);
        float y = banner.yMax+22;
        if (controls)
        {
            Text(new Rect(left,y,832,42),"Controls",31,Paper,FontStyle.Bold);
            Text(new Rect(left,y+48,832,36),"WASD — Move     •     Mouse — Look     •     Left Click — Spray Water",21,Paper);
            Text(new Rect(left,y+86,832,36),"E — Interact     •     W / S — Raise / Lower Ladder     •     R — Restart     •     Esc — Release Cursor",21,Paper);
            if (Button(new Rect(left,y+144,190,52),"Back",false)) controls=false;
        }
        else
        {
            Text(new Rect(left,y,832,54),"Living Room Fire",37,Paper,FontStyle.Bold);
            Text(new Rect(left,y+59,832,38),"Put out the sofa fire. Rescue the kittens. Extinguish the cigarette.",22,Paper);
            if (Button(new Rect(left,y+133,240,58),loading ? "Loading…" : "Start Mission",true)) Play();
            if (!loading && Button(new Rect(left+252,y+133,190,58),"Controls",false)) controls=true;
        }
        GUI.matrix=previous;
    }
}
