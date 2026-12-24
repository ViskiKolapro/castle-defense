using TMPro;
using UnityEngine;

// Use the same text rendering and font as the visible labels and original counters.
[DisallowMultipleComponent]
[RequireComponent(typeof(CanvasRenderer))]
public sealed class KeepDigits : MonoBehaviour
{
    TMP_Text label;
    public void Init(Color color,bool alignLeft)
    {
        label=CastleUITheme.Label((RectTransform)transform,"Digits","0",33f,color,
            alignLeft?TextAlignmentOptions.Left:TextAlignmentOptions.Right);
        label.fontStyle=FontStyles.Bold;
        label.textWrappingMode=TextWrappingModes.NoWrap;
        label.fontSizeMin=14f;
        label.margin=Vector4.zero;
        label.raycastTarget=false;
    }
    public string Value {set {if(label.text!=value)label.text=value;}}
    public bool HasNumber
    {
        get
        {
            if(!label||!label.isActiveAndEnabled||string.IsNullOrEmpty(label.text))return false;
            label.ForceMeshUpdate();
            return label.textInfo.characterCount>0 && label.GetComponent<CanvasRenderer>().GetInheritedAlpha()>.01f &&
                   label.GetComponent<CanvasRenderer>().cull==false && label.textInfo.meshInfo.Length>0 &&
                   label.textInfo.meshInfo[0].vertexCount>0;
        }
    }
}
