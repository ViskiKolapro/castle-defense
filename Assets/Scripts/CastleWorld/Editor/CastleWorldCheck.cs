#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;

// Read-only diagnostics. Never writes to a scene, a prefab or the save directory.
public static class CastleWorldCheck
{
    [MenuItem("Tools/Castle Defense/Forest Keep/13 - Compare tower sprites")]
    static void ToggleMiniatures()
    {
        if(!Application.isPlaying){Debug.LogWarning("Включи Play.");return;}
        CastleWorld.ToggleFilter();
        Debug.Log("Test08 · Новая графика башни "+(CastleWorld.FilterEnabled?"включена":"отключена")+
            ". Загружено обликов "+CastleWorld.FilterCount+". У карточек всегда исходный рисунок.");
    }
    [MenuItem("Tools/Castle Defense/Measure World FPS (5s)")]
    static void Measure()
    {
        var world=Object.FindAnyObjectByType<CastleWorld>();
        if(!Application.isPlaying||!world||!world.isActiveAndEnabled)
        {
            Debug.LogWarning("Сначала запусти BattleScene в Play Mode.");
            return;
        }
        world.StartCoroutine(Sample(world));
    }
    static System.Collections.IEnumerator Sample(CastleWorld world)
    {
        var times=new List<float>(1200);
        var mode=world.quality;
        int newArrows=Projectile.Created,usedArrows=Projectile.Reused,spark=PiercingSpark.Created,usedSpark=PiercingSpark.Reused;
        long all=PiercingCombat.Possible,tests=PiercingCombat.Tests;
        int volleys=PiercingCombat.Volleys;
        int newArcs=ThunderArcVisual.Created,reusedArcs=ThunderArcVisual.Reused;
        int gc=System.GC.CollectionCount(0),slow=0;
        bool filtered=CastleWorld.FilterEnabled;
        float speed=Time.timeScale;
        yield return null;
        double start=Time.realtimeSinceStartupAsDouble,previous=start;
        while(previous-start<5)
        {
            yield return null;
            if(!world||world.quality!=mode||filtered!=CastleWorld.FilterEnabled||speed!=Time.timeScale)
            {
                Debug.LogWarning("Режим изменён. Запусти замер заново.");
                yield break;
            }
            double now=Time.realtimeSinceStartupAsDouble;
            if(now-previous>.03334)slow++;
            times.Add((float)((now-previous)*1000));
            previous=now;
        }
        if(times.Count==0)yield break;
        times.Sort();
        float p95=times[Mathf.Clamp(Mathf.CeilToInt(times.Count*.95f)-1,0,times.Count-1)];
        string aim=PiercingCombat.Volleys==volleys?"За время замера не было пробивающих залпов.":
            $"Пробивающих залпов {PiercingCombat.Volleys-volleys}. Проверок углов {PiercingCombat.Tests-tests} из {PiercingCombat.Possible-all}.";
        int collections=System.GC.CollectionCount(0)-gc;
        string icon="старый резервный значок";
        var hud=Object.FindAnyObjectByType<KeepHud>();
        if(hud)
        {
            var rect=GameObject.Find("Castle HUD/Emeralds/Icon");
            if(rect&&rect.TryGetComponent<UnityEngine.UI.Image>(out var image)&&image.sprite)
            {
                if(image.sprite.name=="Emerald - Victoria price")icon="Виктория";
                else if(image.sprite.name=="Emerald - Evolution price")icon="карточка эволюции";
            }
        }
        Debug.Log($"Test11 · Изумруд — {icon}. Кадров дольше 33 мс {slow}/{times.Count}, GC0 {collections}. "+
            $"Разрядов создано {ThunderArcVisual.Created-newArcs}, из пула {ThunderArcVisual.Reused-reusedArcs}. "+
            $"{mode} · ×{speed:F1} · {times.Count/(previous-start):F1} FPS · p95 {p95:F1} мс · самый долгий кадр {times[times.Count-1]:F1} мс. "+
            $"Снаряды, создано {Projectile.Created-newArrows}, повторно {Projectile.Reused-usedArrows}. "+
            $"Вспышки искр, создано {PiercingSpark.Created-spark}, повторно {PiercingSpark.Reused-usedSpark}. "+aim);
    }
    [MenuItem("Tools/Castle Defense/Check World Lighting")]
    static void Inspect()
    {
        var issues=new List<string>();
        Shader surface=CheckShader("WorldSprite",issues);
        CheckShader("WorldShade",issues);
        CheckShader("KeepCelestial",issues);
        if(SceneManager.GetActiveScene().name!="BattleScene")issues.Add("Открой BattleScene.");
        var camera=Camera.main;
        if(!camera||!camera.orthographic)issues.Add("Нужна ортографическая Main Camera.");
        var backdrop=GameObject.Find("Background");
        var tower=Object.FindAnyObjectByType<Castle>();
        var floor=backdrop?backdrop.GetComponent<SpriteRenderer>():null;
        var stone=tower?tower.GetComponent<SpriteRenderer>():null;
        if(!floor||!floor.sprite)issues.Add("Не найден спрайт фона Background.");
        if(!stone||!stone.sprite)issues.Add("Не найден спрайт замка Castle.");
        if(floor && stone && floor.sortingLayerID==stone.sortingLayerID && floor.sortingOrder>=stone.sortingOrder-1)
            issues.Add("Между фоном и замком нет места для тени.");
        if(!Object.FindAnyObjectByType<WaveSpawner>())issues.Add("Не найден WaveSpawner.");
        string report="Проверены шейдеры, камера, дорога, замок и фон.";
        if(Application.isPlaying)
        {
            var w=Object.FindAnyObjectByType<CastleWorld>();
            if(!w||!w.isActiveAndEnabled)issues.Add("Castle World не запущен. Проверь сообщения Console при старте.");
            else
            {
                int copies=0;
                foreach(var r in w.GetComponentsInChildren<SpriteRenderer>(true))
                    if(r.enabled && r.sprite)copies++;
                if(w.GetComponentsInChildren<Collider2D>(true).Length!=0)issues.Add("У теней не должно быть коллайдеров.");
                if(w.quality!=CastleWorld.Detail.Original)
                {
                    CheckSurface(floor,surface,1,"Background",issues);
                    CheckSurface(stone,surface,3,"Castle",issues);
                    if(copies==0)issues.Add("Нет активных теней. Дождись первого кадра игры.");
                }
                else if(copies!=0)issues.Add("В режиме Original остались тени дополнения.");
                report+=$" Режим {w.quality}. Активных теней и пятен контакта {copies}.";
            }
        }
        else report+=" Для проверки активных теней повтори в Play Mode.";
        if(issues.Count==0)Debug.Log("Castle World OK. "+report);
        else Debug.LogError("Castle World\n"+string.Join("\n",issues));
    }
    static void CheckSurface(SpriteRenderer r,Shader shader,int expected,string id,List<string> issues)
    {
        if(!r)return;
        var properties=new MaterialPropertyBlock();
        r.GetPropertyBlock(properties);
        if(!r.sharedMaterial||r.sharedMaterial.shader!=shader||properties.GetFloat("_CDKind")!=expected)
            issues.Add("Не применилось освещение "+id+".");
    }
    static Shader CheckShader(string id,List<string> issues)
    {
        var shader=Resources.Load<Shader>("CastleWorld/"+id);
        if(!shader)issues.Add("Не загружается Assets/Resources/CastleWorld/"+id+".shader");
        else if(!shader.isSupported || ShaderUtil.ShaderHasError(shader))
            issues.Add("Проверь ошибки шейдера "+id+" в Inspector.");
        return shader;
    }
}
#endif
