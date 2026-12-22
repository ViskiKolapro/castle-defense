using UnityEngine;

public class StunIndicator : MonoBehaviour
{
    static Sprite[] frames;
    static Sprite star;
    const int steps = 16;
    Transform root;
    SpriteRenderer icon;
    SpriteRenderer[] orbit;
    float total;
    Enemy enemy;
    SpriteRenderer body;
    public void Show(float remaining, bool bleeding)
    {
        if (remaining <= 0f) { if(root != null) root.gameObject.SetActive(false); total = 0; return; }
        if (root == null) Setup();
        if (root == null || body == null) return;
        total = Mathf.Max(total, remaining);
        root.gameObject.SetActive(true);
        Bounds bb = body.bounds;
        float width = bb.size.x;
        Vector3 anchor = new Vector3(bb.center.x, bb.max.y, transform.position.z);
        if (enemy.healthBarFill != null && enemy.healthBarFill.parent != null)
        {
            var bar = enemy.healthBarFill.parent;
            anchor = bar.TransformPoint(new Vector3(0, 0.85f, -0.1f));
            width = Mathf.Abs(bar.lossyScale.x) * 1.1f;
        }
        float size = Mathf.Max(0.01f, width * enemy.bleedingIconWidth);
        SetWorld(icon.transform, anchor + Vector3.up * (width * enemy.bleedingIconGap + size * 0.5f) + Vector3.right * (bleeding ? size * 0.55f : 0), size);
        icon.sprite = frames[Mathf.Clamp(Mathf.CeilToInt(remaining / Mathf.Max(0.001f, total) * steps), 0, steps)];
        for (int i = 0; i < orbit.Length; i++)
        {
            float a = Time.time * 15f + i * Mathf.PI * 2f / orbit.Length;
            Vector3 pos = new Vector3(bb.center.x + Mathf.Cos(a) * bb.extents.x * 0.65f, bb.max.y - bb.size.y * 0.13f + Mathf.Sin(a) * bb.size.y * 0.06f, transform.position.z);
            SetWorld(orbit[i].transform, pos, size * 0.55f);
        }
    }
    void SetWorld(Transform t, Vector3 p, float size)
    {
        t.position = p;
        Vector3 scale = transform.lossyScale;
        t.localScale = new Vector3(size / Mathf.Max(0.001f, Mathf.Abs(scale.x)), size / Mathf.Max(0.001f, Mathf.Abs(scale.y)), 1);
    }
    void Setup()
    {
        enemy = GetComponent<Enemy>(); body = GetComponent<SpriteRenderer>();
        if (enemy == null || body == null) return;
        EnsureSprites();
        root = new GameObject("StunStatus").transform; root.SetParent(transform, false);
        icon = Make("Icon", frames[steps], Mathf.Max(42, body.sortingOrder + 4));
        orbit = new SpriteRenderer[3];
        for (int i = 0; i < orbit.Length; i++) orbit[i] = Make("OrbitStar", star, Mathf.Max(41, body.sortingOrder + 3));
    }
    SpriteRenderer Make(string name, Sprite sprite, int order)
    {
        var go = new GameObject(name); go.transform.SetParent(root, false);
        var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = sprite; sr.sharedMaterial = body.sharedMaterial;
        sr.sortingLayerID = body.sortingLayerID; sr.sortingOrder = order; return sr;
    }
    static void EnsureSprites()
    {
        if (frames != null && frames[steps] != null) return;
        const int n = 40;
        frames = new Sprite[steps+1];
        // A gold five-point star with a dark outline. Gray progresses down from the top.
        var atlas = new Texture2D(n * (steps+1), n, TextureFormat.RGBA32, false);
        var pixels = new Color32[n*n*(steps+1)];
        for (int f = 0; f <= steps; f++) for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            Vector2 q = new Vector2(x+0.5f-n/2f,y+0.5f-n/2f);
            float angle = Mathf.Atan2(q.y,q.x) - Mathf.PI/2;
            float phase = Mathf.Repeat(angle, Mathf.PI*2/5) / (Mathf.PI*2/5);
            float limit = Mathf.Lerp(17f, 8f, 1f-Mathf.Abs(phase*2f-1f));
            float radius = q.magnitude;
            Color c = Color.clear;
            if (radius < limit+1.5f) c = new Color(0.14f,0.10f,0.055f,1);
            if (radius < limit) c = y < f*n/(float)steps ? new Color(1f,0.79f,0.16f,1) : new Color(0.43f,0.43f,0.43f,1);
            pixels[y*atlas.width+f*n+x] = c;
        }
        atlas.SetPixels32(pixels); atlas.Apply(); atlas.filterMode = FilterMode.Bilinear;
        for (int i = 0; i <= steps; i++) frames[i] = Sprite.Create(atlas,new Rect(i*n,0,n,n),new Vector2(0.5f,0.5f),n);
        star = frames[steps];
    }
}
