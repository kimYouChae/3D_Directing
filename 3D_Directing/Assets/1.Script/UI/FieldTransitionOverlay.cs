using UnityEngine;
using UnityEngine.UI;

public sealed class FieldTransitionOverlay : MonoBehaviour
{
    private GameObject loading;
    private CanvasGroup dayTitle;
    private Text dayText;

    public static FieldTransitionOverlay Create(Transform owner)
    {
        var root = new GameObject("Field Transition", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        root.transform.SetParent(owner, false);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;

        var ui = root.AddComponent<FieldTransitionOverlay>();
        Font font = Font.CreateDynamicFontFromOSFont(new[] {"Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Noto Sans KR", "Arial"}, 48);
        var panel = Rect("Loading Panel", root.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        panel.gameObject.AddComponent<Image>().color = new Color(.045f,.067f,.09f);
        ui.loading = panel.gameObject;
        var center = new Vector2(.5f,.5f);
        var label = Rect("Loading Text", panel, center, center, new Vector2(-160,-36), new Vector2(160,36));
        Label(label, font, 38, TextAnchor.MiddleCenter).text = "로딩...";

        var title = Rect("Day Title", root.transform, Vector2.zero, Vector2.zero, new Vector2(104,94), new Vector2(440,185));
        ui.dayTitle = title.gameObject.AddComponent<CanvasGroup>();
        ui.dayTitle.blocksRaycasts = false;
        var line = Rect("Accent", title, Vector2.up, Vector2.up, new Vector2(0,-3),new Vector2(70,0));
        line.gameObject.AddComponent<Image>().color = new Color(.42f,.95f,.86f);
        ui.dayText = Label(Rect("Day", title, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0,-5)), font, 46, TextAnchor.MiddleLeft);
        var shadow = ui.dayText.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0,0,0,.75f);
        ui.Hide();
        return ui;
    }

    private static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max, Vector2 lower, Vector2 upper)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent,false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = lower;
        rect.offsetMax = upper;
        return rect;
    }

    private static Text Label(RectTransform rect, Font font, int size, TextAnchor alignment)
    {
        var text = rect.gameObject.AddComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.alignment = alignment;
        text.raycastTarget = false;
        return text;
    }

    public void ShowLoading()
    {
        gameObject.SetActive(true);
        loading.SetActive(true);
        dayTitle.gameObject.SetActive(false);
    }

    public void BeginIntro(Day day)
    {
        loading.SetActive(false);
        dayTitle.gameObject.SetActive(true);
        dayTitle.alpha = 0f;
        dayText.text = $"<b>{(int)day + 1}</b><size=34>일차</size>";
    }

    public void SetIntroTime(double time)
    {
        // Greeting starts at frame 70 on the 60 fps Intro timeline.
        float elapsed = (float)time - 70f / 60f;
        dayTitle.alpha = Mathf.Clamp01(Mathf.Min(elapsed / .25f, (2.05f - elapsed) / .3f));
    }

    public void Hide() => gameObject.SetActive(false);
}
