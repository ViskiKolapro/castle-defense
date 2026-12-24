using System;
using UnityEngine;

[Flags]
public enum CombatHitFlags
{
    None = 0,
    Block = 1,
    Dodge = 2,
    Miss = 4,
    Critical = 8
}

// One tiny world-space indicator per event type and character.
// The whole hierarchy is attached to the character, including both shield
// fragments. A moving enemy never leaves its indicator standing behind it.
public sealed class CombatFeedback : MonoBehaviour
{
    public const float MissChance = 0.01f;
    const float Lifetime = 1f;
    const float ShieldBreakAt = 0.17f;

    sealed class Signal
    {
        public Transform root;
        public SpriteRenderer main, left, right;
        public float elapsed;
        public int lane;
        public bool active;
    }

    static readonly System.Collections.Generic.Stack<Signal>[] free={
        new System.Collections.Generic.Stack<Signal>(),new System.Collections.Generic.Stack<Signal>(),
        new System.Collections.Generic.Stack<Signal>(),new System.Collections.Generic.Stack<Signal>()};
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ClearPool(){foreach(var pool in free)pool.Clear();}
    // An enemy hides all indicators on death. Detach before Unity destroys
    // that enemy, unregistering the previous status layout first.
    internal void ReleaseIndicators()
    {
        for(int i=0;i<signals.Length;i++)
        {
            var s=signals[i];
            if(s==null||!s.root||free[i].Count>=48)continue;
            if(TryGetComponent<EnemyStatusLayout>(out var layout))layout.Forget(s.root);
            s.active=false;s.root.gameObject.SetActive(false);
            s.root.SetParent(null,false);free[i].Push(s);signals[i]=null;
        }
    }
    readonly Signal[] signals = new Signal[4];
    SpriteRenderer body;
    Enemy enemy;
    static Material unlitFeedbackMaterial;

    public static void Show(Component owner, CombatHitFlags flags)
    {
        if (flags == CombatHitFlags.None || owner == null || !owner.gameObject.activeInHierarchy || !Application.isPlaying)
            return;
        var feedback = owner.GetComponent<CombatFeedback>();
        if (feedback == null) feedback = owner.gameObject.AddComponent<CombatFeedback>();
        feedback.enabled = true;
        if ((flags & CombatHitFlags.Block) != 0) feedback.Trigger(0);
        if ((flags & CombatHitFlags.Dodge) != 0) feedback.Trigger(1);
        if ((flags & CombatHitFlags.Miss) != 0) feedback.Trigger(2);
        if ((flags & CombatHitFlags.Critical) != 0) feedback.Trigger(3);
    }

    void Awake()
    {
        enemy=GetComponent<Enemy>();
        body = GetComponent<SpriteRenderer>();
        if (body == null) body = GetComponentInChildren<SpriteRenderer>(true);
    }

    void Trigger(int index)
    {
        Signal signal = signals[index];
        if (signal == null) signal = signals[index] = Create(index);
        // Keep one attached indicator per kind, but a fresh dodge/miss
        // during its fade refreshes it so a rapid salvo cannot hide the event.
        if (signal.active) {
            if((index==1||index==2)&&signal.elapsed>.55f) {
                signal.elapsed=.08f;Draw(signal,index);
            }
            return;
        }

        signal.lane = 0;
        if (index != 3)
        {
            for (int lane = 0; lane < 3; lane++)
            {
                bool occupied = false;
                for (int j = 0; j < 3; j++)
                    if (j != index && signals[j] != null && signals[j].active && signals[j].lane == lane)
                        occupied = true;
                if (!occupied) { signal.lane = lane; break; }
            }
        }
        signal.elapsed = 0f;
        signal.active = true;
        signal.root.gameObject.SetActive(true);
        Draw(signal, index);
    }

    Signal Create(int index)
    {
        while(free[index].Count>0)
        {
            var recycled=free[index].Pop();
            if(!recycled.root)continue;
            recycled.root.SetParent(transform,false);
            recycled.root.localPosition=Vector3.zero;
            recycled.root.localRotation=Quaternion.identity;
            if(body)
            {
                void Sort(SpriteRenderer r)
                {
                    if(!r)return;
                    r.sortingLayerID=body.sortingLayerID;
                    r.sortingOrder=Mathf.Clamp(Mathf.Max(58,body.sortingOrder+10),-32768,32767);
                }
                Sort(recycled.main);Sort(recycled.left);Sort(recycled.right);
            }
            return recycled;
        }
        CombatFeedbackArt.Ensure();
        var root = new GameObject(index == 0 ? "BlockFeedback" : index == 1 ? "DodgeFeedback" : index == 2 ? "MissFeedback" : "CriticalFeedback").transform;
        root.SetParent(transform, false);
        var signal = new Signal { root = root };
        signal.main = MakeRenderer(root, "Icon", index == 0 ? CombatFeedbackArt.Shield : index == 1 ? CombatFeedbackArt.Dodge : index == 2 ? CombatFeedbackArt.Miss : CombatFeedbackArt.Critical);
        if (index == 0)
        {
            signal.left = MakeRenderer(root, "ShieldLeft", CombatFeedbackArt.ShieldLeft);
            signal.right = MakeRenderer(root, "ShieldRight", CombatFeedbackArt.ShieldRight);
            signal.left.gameObject.SetActive(false);
            signal.right.gameObject.SetActive(false);
        }
        root.gameObject.SetActive(false);
        return signal;
    }

    SpriteRenderer MakeRenderer(Transform parent, string name, Sprite sprite)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        if (body != null)
        {
            sr.sharedMaterial = body.sharedMaterial;
            sr.sortingLayerID = body.sortingLayerID;
            sr.sortingOrder = Mathf.Clamp(Mathf.Max(58, body.sortingOrder + 10), -32768, 32767);
        }
        else sr.sortingOrder = 58;
        // Combat symbols need to remain legible in dim or brightly lit scenes.
        if(unlitFeedbackMaterial==null) {
            Shader shader=Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if(shader==null||!shader.isSupported)shader=Shader.Find("Sprites/Default");
            if(shader!=null&&shader.isSupported)unlitFeedbackMaterial=new Material(shader);
        }
        if(unlitFeedbackMaterial!=null)sr.sharedMaterial=unlitFeedbackMaterial;
        return sr;
    }

    void LateUpdate()
    {
        bool any = false;
        for (int i = 0; i < signals.Length; i++)
        {
            Signal signal = signals[i];
            if (signal == null || !signal.active) continue;
            signal.elapsed += Time.deltaTime;
            if (signal.elapsed >= Lifetime)
            {
                signal.active = false;
                signal.root.gameObject.SetActive(false);
                continue;
            }
            any = true;
            Draw(signal, i);
        }
        if (!any) enabled = false;
    }

    void OnDisable()
    {
        // Also clean up if a wave reset or a pooled character disables its body.
        for (int i = 0; i < signals.Length; i++)
        {
            Signal signal = signals[i];
            if (signal == null) continue;
            signal.active = false;
            if (signal.root != null) signal.root.gameObject.SetActive(false);
        }
    }

    void Draw(Signal signal, int index)
    {
        float t = Mathf.Clamp01(signal.elapsed / Lifetime);
        Bounds b = body != null && body.sprite != null ? body.bounds : new Bounds(transform.position, new Vector3(.6f,.7f,0f));
        // Compact, beside the upper body (not above the existing status bar).
        // World units are limited so bosses do not receive oversized popups.
        bool evasive=index==1||index==2;
        float size = evasive?Mathf.Clamp(b.size.y*.47f,.26f,.46f)*.80f:Mathf.Clamp(b.size.y*.32f,.18f,.32f);
        float rise = Mathf.SmoothStep(0f, Mathf.Clamp(b.size.y * .31f, .16f, .34f), t);
        bool crit = index == 3;
        float x = crit ? b.min.x - size * 1.02f : b.max.x + size * .38f;
        float y = b.center.y + b.size.y * .12f + rise + (crit ? 0f : signal.lane * size * .72f);
        if(enemy==null)signal.root.position = new Vector3(x, y, transform.position.z);
        signal.root.rotation = Quaternion.identity;
        Vector3 parentScale = transform.lossyScale;
        float appear = Mathf.SmoothStep(0f,1f,Mathf.Clamp01(t/.10f));
        float fadeStart=evasive?.63f:.43f;
        float fade = 1f - Mathf.SmoothStep(0f,1f,Mathf.Clamp01((t-fadeStart)/(1f-fadeStart)));
        float alpha = appear * fade;
        float pop = Mathf.Lerp(.80f,1f,appear);
        if (crit) pop *= 1f + .10f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t/.28f));
        // Compensate world scaling of the enemy (including boss multiplier).
        if(enemy!=null)
        {
            if(enemy.IsDead){signal.root.gameObject.SetActive(false);return;}
            enemy.StatusHud.Root(signal.root,enemy.StatusHud.Small(size),pop,100+index);
        }
        else signal.root.localScale = new Vector3(
            size * pop / Mathf.Max(.001f,Mathf.Abs(parentScale.x)),
            size * pop / Mathf.Max(.001f,Mathf.Abs(parentScale.y)),
            1f);
        Color tint = new Color(1f,1f,1f,alpha);
        bool broken = index == 0 && t >= ShieldBreakAt;
        signal.main.gameObject.SetActive(!broken);
        signal.main.color = tint;
        signal.main.transform.localPosition = Vector3.zero;
        if (index != 0) return;

        signal.left.gameObject.SetActive(broken);
        signal.right.gameObject.SetActive(broken);
        if (broken)
        {
            float split = Mathf.SmoothStep(0f,1f,Mathf.Clamp01((t-ShieldBreakAt)/.46f));
            signal.left.transform.localPosition = new Vector3(-.23f*split,-.045f*split,0f);
            signal.right.transform.localPosition = new Vector3(.23f*split,-.045f*split,0f);
            signal.left.transform.localRotation = Quaternion.Euler(0,0,26f*split);
            signal.right.transform.localRotation = Quaternion.Euler(0,0,-26f*split);
            signal.left.color = signal.right.color = tint;
        }
    }
}

// Tiny cached original art. No sprite imports, animator setup, new scene objects
// or external assets are required. All renderers reuse the generated sprites.
static class CombatFeedbackArt
{
    public static Sprite Shield, ShieldLeft, ShieldRight, Dodge, Miss, Critical;
    const int N = 72;

    static readonly Vector2[] ShieldOuter =
    {
        new Vector2(-.39f,.34f), new Vector2(-.18f,.41f), new Vector2(0,.46f), new Vector2(.18f,.41f),
        new Vector2(.39f,.34f), new Vector2(.38f,.00f), new Vector2(.29f,-.20f), new Vector2(.15f,-.34f),
        new Vector2(0,-.45f), new Vector2(-.15f,-.34f), new Vector2(-.29f,-.20f), new Vector2(-.38f,.00f)
    };

    static readonly Vector2[] Feather =
    {
        new Vector2(-.29f,-.28f), new Vector2(-.34f,-.08f), new Vector2(-.29f,.10f),
        new Vector2(-.19f,.25f), new Vector2(-.01f,.39f), new Vector2(.18f,.43f), new Vector2(.38f,.43f),
        new Vector2(.40f,.27f), new Vector2(.35f,.12f), new Vector2(.27f,.02f),
        new Vector2(.17f,-.07f), new Vector2(.23f,-.07f), new Vector2(.06f,-.21f),
        new Vector2(-.10f,-.25f), new Vector2(-.18f,-.30f)
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    public static void Ensure()
    {
        if (Shield != null && ShieldLeft != null && ShieldRight != null && Dodge != null && Miss != null && Critical != null) return;
        Shield = DrawSprite("FeedbackShield", N,N, p => ShieldPixel(p,0));
        ShieldLeft = DrawSprite("FeedbackShieldLeft",N,N, p => ShieldPixel(p,-1));
        ShieldRight = DrawSprite("FeedbackShieldRight",N,N, p => ShieldPixel(p,1));
        Dodge = DrawSprite("FeedbackWhiteFeather",N,N,p=>FeatherPixel(p,false));
        Miss = DrawSprite("FeedbackCrossedRedFeather",N,N,p=>FeatherPixel(p,true));
        Critical = MakeCritical();
    }

    static Sprite DrawSprite(string name,int w,int h,Func<Vector2,Color> pixel)
    {
        var colors = new Color32[w*h];
        // Antialias edge samples, using unpremultiplied color for SpriteRenderer.
        for (int y=0;y<h;y++)
            for (int x=0;x<w;x++)
            {
                Color sum = Color.clear;
                for(int sy=0;sy<2;sy++)
                    for(int sx=0;sx<2;sx++)
                    {
                        Color c = pixel(new Vector2((x+(sx+.5f)/2f)/w-.5f,(y+(sy+.5f)/2f)/h-.5f));
                        sum.r += c.r*c.a; sum.g += c.g*c.a; sum.b += c.b*c.a; sum.a += c.a;
                    }
                if(sum.a>0f) colors[y*w+x] = new Color(sum.r/sum.a,sum.g/sum.a,sum.b/sum.a,sum.a*.25f);
            }
        return MakeSprite(name,w,h,colors);
    }

    static Sprite MakeSprite(string name,int w,int h,Color32[] pixels)
    {
        var tex = new Texture2D(w,h,TextureFormat.RGBA32,false);
        tex.name=name; tex.filterMode=FilterMode.Bilinear; tex.wrapMode=TextureWrapMode.Clamp;
        tex.SetPixels32(pixels); tex.Apply(false,false);
        var sprite=Sprite.Create(tex,new Rect(0,0,w,h),new Vector2(.5f,.5f),h,0,SpriteMeshType.FullRect);
        sprite.name=name;
        return sprite;
    }

    static bool Inside(Vector2 p,Vector2[] points)
    {
        bool inside=false;
        for(int i=0,j=points.Length-1;i<points.Length;j=i++)
        {
            Vector2 a=points[i],b=points[j];
            if((a.y>p.y)!=(b.y>p.y) && p.x < (b.x-a.x)*(p.y-a.y)/(b.y-a.y)+a.x)
                inside=!inside;
        }
        return inside;
    }

    static float LineDistance(Vector2 p,Vector2 a,Vector2 b)
    {
        Vector2 d=b-a;
        float t=Mathf.Clamp01(Vector2.Dot(p-a,d)/Mathf.Max(.0001f,d.sqrMagnitude));
        return Vector2.Distance(p,a+d*t);
    }

    static float BorderDistance(Vector2 p,Vector2[] polygon)
    {
        float min=10f;
        for(int i=0;i<polygon.Length;i++)
            min=Mathf.Min(min,LineDistance(p,polygon[i],polygon[(i+1)%polygon.Length]));
        return min;
    }

    static float Crack(float y)
    {
        if(y>=.15f) return Mathf.Lerp(-.09f,.07f,Mathf.InverseLerp(.15f,.46f,y));
        if(y>=-.03f) return Mathf.Lerp(.08f,-.09f,Mathf.InverseLerp(-.03f,.15f,y));
        if(y>=-.21f) return Mathf.Lerp(-.06f,.08f,Mathf.InverseLerp(-.21f,-.03f,y));
        return Mathf.Lerp(.045f,-.06f,Mathf.InverseLerp(-.45f,-.21f,y));
    }

    static Color ShieldPixel(Vector2 p,int half)
    {
        if(!Inside(p,ShieldOuter)) return Color.clear;
        float crack=p.x-Crack(p.y);
        if(half<0 && crack>-.018f || half>0 && crack<.018f) return Color.clear;
        float border=BorderDistance(p,ShieldOuter);
        if(border<.028f) return new Color(.035f,.07f,.13f,1);
        if(border<.080f) return Color.Lerp(new Color(.48f,.62f,.76f,1),new Color(.95f,.99f,1f,1),Mathf.InverseLerp(-.4f,.45f,p.y-p.x*.22f));
        if(half!=0 && Mathf.Abs(crack)<.055f) return new Color(.86f,.94f,1f,1);
        Color c=Color.Lerp(new Color(.11f,.27f,.53f,1),new Color(.46f,.75f,.96f,1),Mathf.InverseLerp(-.38f,.38f,p.y));
        if(p.x<0f) c=Color.Lerp(c,new Color(.75f,.91f,1f,1),.22f);
        if(Mathf.Abs(p.x+p.y*.65f+.02f)<.048f) c=Color.Lerp(c,Color.white,.27f);
        return c;
    }

    static Color FeatherPixel(Vector2 p,bool missed)
    {
        Color result=Color.clear;
        bool inside=Inside(p,Feather);
        Vector2 shaftStart=new Vector2(-.37f,-.41f),shaftEnd=new Vector2(.31f,.34f);
        float shaft=LineDistance(p,shaftStart,shaftEnd);
        if(inside)
        {
            float border=BorderDistance(p,Feather);
            if (border<.042f) result=missed ? new Color(.20f,.025f,.025f,1) : new Color(.12f,.16f,.23f,1);
            else
            {
                result=missed ? Color.Lerp(new Color(.75f,.055f,.07f,1),new Color(1f,.49f,.42f,1),Mathf.InverseLerp(-.4f,.45f,p.y))
                              : Color.Lerp(new Color(.64f,.72f,.81f,1),new Color(1f,1f,1f,1),Mathf.InverseLerp(-.35f,.45f,p.y));
                // Three little feather barbs on either side of the central quill.
                for(int j=0;j<3;j++)
                {
                    Vector2 q=Vector2.Lerp(shaftStart,shaftEnd,.31f+.19f*j);
                    if(LineDistance(p,q,q+new Vector2(-.16f,.17f))<.013f ||
                       LineDistance(p,q,q+new Vector2(.13f,-.105f))<.013f)
                        result=Color.Lerp(result,missed?new Color(.38f,.025f,.035f,1):new Color(.36f,.43f,.55f,1),.58f);
                }
            }
        }
        if(shaft<.043f)
            result=shaft<.020f ? (missed ? new Color(1f,.60f,.50f,1) : new Color(.88f,.94f,1f,1)) :
                                  (missed ? new Color(.19f,.02f,.025f,1) : new Color(.16f,.20f,.26f,1));
        if(missed)
        {
            // A very clear diagonal strike-through, not another white feather.
            float slash=LineDistance(p,new Vector2(-.37f,.34f),new Vector2(.39f,-.35f));
            if(slash<.115f) result=new Color(.22f,.015f,.025f,1);
            if(slash<.075f) result=new Color(1f,.085f,.095f,1);
            if(slash<.026f) result=new Color(1f,.73f,.66f,1);
        }
        return result;
    }

    static Sprite MakeCritical()
    {
        // Bold 5x7 lettering, red with a dark edge for readability on the battlefield.
        string[][] glyphs =
        {
            new[]{"01111","11000","11000","11000","11000","11000","01111"},
            new[]{"11110","11011","11011","11110","11100","11010","11011"},
            new[]{"11111","00100","00100","00100","00100","00100","11111"},
            new[]{"11111","00100","00100","00100","00100","00100","00100"}
        };
        const int w=84,h=34,scale=3,padX=7,padY=6;
        var mask=new bool[w*h];
        for(int g=0;g<glyphs.Length;g++)
            for(int row=0;row<7;row++)
                for(int col=0;col<5;col++)
                    if(glyphs[g][row][col]=='1')
                        for(int dy=0;dy<scale;dy++)
                            for(int dx=0;dx<scale;dx++)
                            {
                                int x=padX+g*6*scale+col*scale+dx;
                                int y=padY+(6-row)*scale+dy;
                                mask[y*w+x]=true;
                            }
        var pixels=new Color32[w*h];
        for(int y=0;y<h;y++)
            for(int x=0;x<w;x++)
            {
                if(mask[y*w+x])
                {
                    pixels[y*w+x]=Color.Lerp(new Color(.78f,.025f,.045f,1f),new Color(1f,.28f,.23f,1f),Mathf.InverseLerp(padY,padY+20,y));
                    continue;
                }
                bool outline=false;
                for(int dy=-2;dy<=2&&!outline;dy++)
                    for(int dx=-2;dx<=2;dx++)
                        if(dx*dx+dy*dy<=5 && x+dx>=0 && x+dx<w && y+dy>=0 && y+dy<h && mask[(y+dy)*w+x+dx]) {outline=true;break;}
                if(outline) pixels[y*w+x]=new Color32(52,7,12,255);
            }
        return MakeSprite("FeedbackCriticalText",w,h,pixels);
    }
}
