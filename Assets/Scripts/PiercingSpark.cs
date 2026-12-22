using UnityEngine;

public class PiercingSpark : MonoBehaviour
{
    static Sprite pixel;
    static int liveBursts;
    SpriteRenderer[] streaks;
    Vector3[] velocities;
    float age;
    const float life = 0.16f;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() { liveBursts = 0; }
    public static void Burst(Vector2 at, Vector2 direction, SpriteRenderer reference, bool stronger)
    {
        if (liveBursts >= 48) return;
        if (pixel == null)
        {
            Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.SetPixel(0, 0, Color.white); tex.Apply();
            pixel = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1);
        }
        var root = new GameObject("PiercingSparks");
        root.transform.position = at;
        var burst = root.AddComponent<PiercingSpark>();
        liveBursts++;
        int count = stronger ? 5 : 3;
        burst.streaks = new SpriteRenderer[count];
        burst.velocities = new Vector3[count];
        for (int i = 0; i < count; i++)
        {
            float a = Mathf.Atan2(direction.y, direction.x) + Mathf.PI + Random.Range(-1.0f, 1.0f);
            Vector2 v = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(1.4f, 2.8f);
            GameObject item = new GameObject("Spark");
            item.transform.SetParent(root.transform, false);
            item.transform.rotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg);
            item.transform.localScale = new Vector3(Random.Range(0.09f, 0.16f), 0.018f, 1);
            SpriteRenderer sr = item.AddComponent<SpriteRenderer>(); sr.sprite = pixel;
            if (reference != null) { sr.sharedMaterial = reference.sharedMaterial; sr.sortingLayerID = reference.sortingLayerID; sr.sortingOrder = reference.sortingOrder + 3; }
            sr.color = new Color(1f, 0.95f, 0.77f, 1f);
            burst.streaks[i] = sr; burst.velocities[i] = v;
        }
    }
    void Update()
    {
        age += Time.deltaTime;
        if (age >= life) { Destroy(gameObject); return; }
        for (int i = 0; i < streaks.Length; i++)
        {
            var sr = streaks[i];
            sr.transform.localPosition += velocities[i] * Time.deltaTime;
            Color c = sr.color; c.a = 1f - age / life; sr.color = c;
        }
    }
    void OnDestroy() { liveBursts = Mathf.Max(0, liveBursts - 1); }
}
