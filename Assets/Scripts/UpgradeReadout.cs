using UnityEngine;
using TMPro;
using System.Text.RegularExpressions;
using System.Globalization;
using System.Collections.Generic;

// Only text interpolates. The purchase, button costs and save use actual values.
public sealed class UpgradeReadout:MonoBehaviour {
    static readonly Regex Number=new Regex(@"[0-9]+(?:[.,][0-9]+)?");
    static readonly CultureInfo Culture=CultureInfo.InvariantCulture;
    TMP_Text label;
    string final,last,pattern;
    float age;
    double[] before,after;
    string[] formats;
    bool compact;
    public static void Snapshot(Behaviour card,Dictionary<TMP_Text,string> map){
        map.Clear();
        foreach(var t in card.GetComponentsInChildren<TMP_Text>(false)){
            if(!t||!t.enabled||string.IsNullOrEmpty(t.text)||t.text.Contains("<")||!Number.IsMatch(t.text))continue;
            map[t]=t.text;
        }
    }
    public static void Animate(Dictionary<TMP_Text,string> map){
        foreach(var pair in map){
            var t=pair.Key;if(!t||!t.isActiveAndEnabled||t.text==pair.Value)continue;
            var a=Number.Matches(pair.Value);var b=Number.Matches(t.text);
            if(a.Count==0||a.Count!=b.Count||Number.Replace(pair.Value,"#")!=Number.Replace(t.text,"#"))continue;
            var r=t.GetComponent<UpgradeReadout>()??t.gameObject.AddComponent<UpgradeReadout>();
            r.label=t;r.final=t.text;r.pattern=t.text;r.compact=false;
            r.before=new double[a.Count];r.after=new double[a.Count];r.formats=new string[a.Count];
            bool ok=true;
            for(int j=0;j<a.Count;j++){
                string x=a[j].Value.Replace(',','.'),y=b[j].Value.Replace(',','.');
                if(!double.TryParse(x,NumberStyles.Float,Culture,out r.before[j])||
                   !double.TryParse(y,NumberStyles.Float,Culture,out r.after[j])){ok=false;break;}
                r.formats[j]=x.Contains(".")||y.Contains(".")?"0.##":"0";
            }
            if(ok)r.Begin();
        }
    }
    public static void Gold(TMP_Text t,long oldGold,long gold){
        if(!t||!t.isActiveAndEnabled)return;
        var r=t.GetComponent<UpgradeReadout>()??t.gameObject.AddComponent<UpgradeReadout>();
        double from=r.enabled&&r.compact&&r.before!=null?r.Value(0):oldGold;
        r.label=t;r.final=CastleUITheme.Compact(gold);r.compact=true;
        r.before=new double[]{from};r.after=new double[]{gold};r.Begin();
    }
    void Begin(){age=0;enabled=true;Draw();}
    double Value(int i)=>before[i]+(after[i]-before[i])*Mathf.SmoothStep(0,1,age/.23f);
    void Draw(){
        int i=0;
        last=compact?CastleUITheme.Compact((long)System.Math.Round(Value(0))):Number.Replace(pattern,m=>{
            int j=i++;var v=Value(j).ToString(formats[j],Culture);
            return m.Value.Contains(",")?v.Replace('.',','):v;
        });
        label.text=last;
    }
    void LateUpdate(){
        if(!label||label.text!=last){enabled=false;return;}
        age+=Time.unscaledDeltaTime;
        if(age>=.23f){label.text=final;enabled=false;return;}
        Draw();
    }
    void OnDisable(){if(label&&label.text==last)label.text=final;}
}
