using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(MonitorLightBurstController))]
public sealed class MonitorLightBurstInspector : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        var effect = (MonitorLightBurstController)target;
        using (new EditorGUI.DisabledScope(EditorUtility.IsPersistent(effect)))
        {
            if (GUILayout.Button("Play / Replay Light Burst"))
            {
                effect.Play();
                if (!Application.isPlaying)
                {
                    EditorApplication.update -= TickPreview;
                    EditorApplication.update += TickPreview;
                }
            }
            if (effect.waitForReady && GUILayout.Button("Reveal when ready")) effect.MarkReady();
        }
    }

    void TickPreview()
    {
        if (!target || !((MonitorLightBurstController)target).enabled || Application.isPlaying)
            EditorApplication.update -= TickPreview;
        else EditorApplication.QueuePlayerLoopUpdate();
    }
    void OnDisable() => EditorApplication.update -= TickPreview;
}
