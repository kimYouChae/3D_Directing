using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Text))]
public sealed class MonitorPromptText : MonoBehaviour
{
    private void Awake()
    {
        GetComponent<Text>().font = Font.CreateDynamicFontFromOSFont(
            new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Noto Sans KR", "Arial" }, 64);
    }
}
