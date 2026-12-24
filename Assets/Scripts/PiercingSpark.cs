using UnityEngine;

public class PiercingSpark : MonoBehaviour
{
    static Sprite pixel;
    static int liveBursts;
    static readonly System.Collections.Generic.Stack<PiercingSpark> reuse=new System.Collections.Generic.Stack<PiercingSpark>(48);
    public static int Created{get;private set;}
    public static int Reused{get;private set;}
    bool live;
    int size;
    SpriteRenderer[] streaks;
    Vector3[] velocities;
    float age;
    const float life = 0.16f;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetPool() { liveBursts=Created=Reused=0;reuse.Clear(); }
    public static void Burst(Vector2 at, Vector2 direction, SpriteRenderer reference, bool stronger)
    {
        if (liveBursts >= 48) return;
        if (pixel == null)
        {
            Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.SetPixel(0, 0, Color.white); tex.Apply();
            pixel = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1);
        }
        PiercingSpark burst=null;
        while(reuse.Count>0&&!burst)burst=reuse.Pop();
        if(!burst)
        {
            Created++;
            var root=new GameObject("PiercingSparks");
            burst=root.AddComponent<PiercingSpark>();
            burst.streaks=new SpriteRenderer[5];
            burst.velocities=new Vector3[5];
            for(int k=0;k<5;k++)
            {
                var item=new GameObject("Spark");
                item.transform.SetParent(root.transform,false);
                var r=item.AddComponent<SpriteRenderer>();r.sprite=pixel;
                burst.streaks[k]=r;
            }
        }
        else Reused++;
        liveBursts++;burst.live=true;burst.age=0;
        burst.transform.position=at;
        burst.size=stronger?5:3;
        for(int i=0;i<5;i++)
        {
            var sr=burst.streaks[i];sr.enabled=i<burst.size;
            if(!sr.enabled)continue;
            float a = Mathf.Atan2(direction.y, direction.x) + Mathf.PI + Random.Range(-1.0f, 1.0f);
            Vector2 v = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(1.4f, 2.8f);
            sr.transform.localPosition=Vector3.zero;
            sr.transform.localRotation=Quaternion.Euler(0,0,a*Mathf.Rad2Deg);
            sr.transform.localScale=new Vector3(Random.Range(.09f,.16f),.018f,1);
            if (reference != null) { sr.sharedMaterial = reference.sharedMaterial; sr.sortingLayerID = reference.sortingLayerID; sr.sortingOrder = reference.sortingOrder + 3; }
            sr.color = new Color(1f, 0.95f, 0.77f, 1f);
            burst.velocities[i]=v;
        }
        burst.gameObject.SetActive(true);
    }
    void Update()
    {
        age += Time.deltaTime;
        if(age>=life){live=false;liveBursts--;gameObject.SetActive(false);reuse.Push(this);return;}
        for (int i = 0; i < size; i++)
        {
            var sr = streaks[i];
            sr.transform.localPosition += velocities[i] * Time.deltaTime;
            Color c = sr.color; c.a = 1f - age / life; sr.color = c;
        }
    }
    void OnDestroy() { if(live)liveBursts = Mathf.Max(0, liveBursts - 1); }
}
