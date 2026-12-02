using UnityEditor;
using UnityEngine;

// 빛 스택 마커 칸 Inspector에 켜짐·꺼짐·폭발 미리보기 버튼을 붙인다. 칸 전체 연출을 한꺼번에 재생한다.
[CustomEditor(typeof(LightStackMarkerSlot))]
public class LightStackMarkerSlotEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        LightStackMarkerSlot slot = (LightStackMarkerSlot)target;
        LightMarkerPreviewGUI.Draw(
            slot.gameObject,
            "칸 전체 미리보기",
            () =>
            {
                slot.Snap(false);
                slot.SetOn(true);
            },
            () =>
            {
                slot.Snap(true);
                slot.SetOn(false);
            },
            () =>
            {
                slot.Snap(true);
                slot.Burst();
            });
    }
}

// 연출 컴포넌트 Inspector에 그 연출만 따로 재생하는 미리보기 버튼을 붙인다.
[CustomEditor(typeof(LightMarkerFX), true)]
public class LightMarkerFXEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        LightMarkerFX effect = (LightMarkerFX)target;
        LightMarkerPreviewGUI.Draw(
            effect.gameObject,
            "이 연출만 미리보기",
            () =>
            {
                effect.Snap(false);
                effect.PlayOn();
            },
            () =>
            {
                effect.Snap(true);
                effect.PlayOff();
            },
            () =>
            {
                effect.Snap(true);
                effect.PlayBurst();
            });
    }
}

public static class LightMarkerPreviewGUI
{
    public static void Draw(GameObject root, string title, System.Action playOn, System.Action playOff, System.Action playBurst)
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField(title, EditorStyles.boldLabel);

        if (!Application.isPlaying)
        {
            EditorGUILayout.HelpBox("에디터에서 재생한 뒤 정지하면 원래 상태로 돌아옵니다. 저장하면 자동으로 정지합니다.", MessageType.None);
        }

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("켜짐")) LightMarkerPreview.Play(root, playOn);
            if (GUILayout.Button("꺼짐")) LightMarkerPreview.Play(root, playOff);
            if (GUILayout.Button("폭발")) LightMarkerPreview.Play(root, playBurst);
        }

        using (new EditorGUI.DisabledScope(!LightMarkerPreview.IsRunning))
        {
            if (GUILayout.Button("정지")) LightMarkerPreview.Stop();
        }
    }
}
