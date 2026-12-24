#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

// Move along the local ground plane even with Scene view locked to 2D.
public sealed class KeepPlacement : EditorWindow
{
    float step=.3f;
    [MenuItem("Tools/Castle Defense/Forest Keep/Move and turn")]
    static void Open()
    {
        var panel=GetWindow<KeepPlacement>("Декор");
        panel.minSize=new Vector2(306,274);
        panel.Show();
    }
    void OnSelectionChange(){Repaint();}
    static Transform Prop()
    {
        Transform t=Selection.activeTransform;
        if(!t || !t.gameObject.scene.IsValid())return null;
        var layout=t.GetComponentInParent<ForestKeep>();
        if(!layout)return null;
        while(t && t.parent && t.parent.parent!=layout.transform)t=t.parent;
        if(!t || !t.parent || !t.GetComponent<SpriteRenderer>())return null;
        switch(t.parent.name)
        {
            case "Trees":case "Hedge":case "Front":case "Yard":case "Verge":case "Stones":return t;
            default:return null;
        }
    }
    void OnGUI()
    {
        var p=Prop();
        if(EditorApplication.isPlayingOrWillChangePlaymode||!p)
        {
            EditorGUILayout.HelpBox("Выйди из Play Mode и выбери дерево, камень, цветы, бочку или секцию забора внутри Forest Keep · Painted.",MessageType.Info);
            return;
        }
        EditorGUILayout.LabelField(p.name,EditorStyles.boldLabel);
        step=EditorGUILayout.Slider("Шаг",step,.03f,1.5f);
        EditorGUILayout.BeginHorizontal();
        if(GUILayout.Button("←"))Move(p,Vector3.left);
        if(GUILayout.Button("Дальше ↑"))Move(p,Vector3.up);
        if(GUILayout.Button("Ближе ↓"))Move(p,Vector3.down);
        if(GUILayout.Button("→"))Move(p,Vector3.right);
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Поворот вокруг ствола или основания");
        EditorGUILayout.BeginHorizontal();
        foreach(int a in new[]{-15,-5,5,15})
            if(GUILayout.Button(a+"°"))
            {
                Undo.RecordObject(p,"Turn prop");
                p.localRotation=Quaternion.AngleAxis(a,Vector3.forward)*p.localRotation;
            }
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.Space();
        if(GUILayout.Button("Развернуть по горизонтали"))
        {
            var sprite=p.GetComponent<SpriteRenderer>();
            Undo.RecordObject(sprite,"Mirror prop");
            sprite.flipX=!sprite.flipX;
        }
        EditorGUI.BeginChangeCheck();
        float size=EditorGUILayout.Slider("Масштаб",p.localScale.x,.15f,3);
        if(EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(p,"Resize prop");
            p.localScale*=size/Mathf.Max(.001f,p.localScale.x);
        }
        if(GUILayout.Button("Создать копию рядом"))
        {
            var copy=Object.Instantiate(p.gameObject,p.parent,false);
            copy.transform.localPosition+=Vector3.right*step;
            Undo.RegisterCreatedObjectUndo(copy,"Copy prop");
            Selection.activeGameObject=copy;
        }
        EditorGUILayout.HelpBox("Ctrl+Z отменяет действие. Ctrl+S в окне сцены сохраняет расстановку.",MessageType.None);
    }
    void Move(Transform t,Vector3 direction)
    {
        Undo.RecordObject(t,"Move prop");
        t.localPosition+=step*direction;
    }
}
#endif
