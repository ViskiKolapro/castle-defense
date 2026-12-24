#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ForestTools
{
    const string Path="Assets/Resources/ForestKeep/Painted.paintkeep";
    const string Menu="Tools/Castle Defense/Forest Keep/";
    [MenuItem(Menu+"19 - Set up Test10")]
    static void Setup10()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetActiveScene().name!="BattleScene")
        {Debug.LogWarning("Открой BattleScene и выйди из Play.");return;}
        var layout=ForestKeep.Existing();
        if(!layout||!layout.Raised){Debug.LogWarning("Нужна сцена Test09 с поднятой дорогой.");return;}
        var art=AssetDatabase.LoadAssetAtPath<GameObject>(Path);
        var data=art?art.GetComponent<ForestKeep>():null;
        var verge=layout.transform.Find("Terrain/Verge");
        var lawn=verge?verge.GetComponent<SpriteRenderer>():null;
        if(!data||!data.meadowArt||!lawn)
        {Debug.LogError("Test10 · Проверь импорт Painted.paintkeep и объект Terrain/Verge.");return;}
        if(lawn.sprite!=data.meadowArt || layout.meadowArt!=data.meadowArt)
        {
            Undo.RecordObjects(new Object[]{layout,lawn},"Test10 Meadow");
            lawn.sprite=layout.meadowArt=data.meadowArt;
            EditorSceneManager.MarkSceneDirty(layout.gameObject.scene);
        }
        SceneView.RepaintAll();
        Check10();
    }
    [MenuItem(Menu+"20 - Check Test10")]
    static void Check10()=>CheckVisuals(true);
    [MenuItem(Menu+"16 - Set up Test09")]
    static void Setup09()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetActiveScene().name!="BattleScene")
        {Debug.LogWarning("Открой BattleScene и выйди из Play.");return;}
        Watch();
        SelectProp("ArrowStand");
        Check09();
    }
    [MenuItem(Menu+"18 - Yard/Fence")]
    static void Rail09()=>SelectProp("Rail");
    [MenuItem(Menu+"18 - Yard/Arrow stand")]
    static void Stand09()=>SelectProp("ArrowStand");
    [MenuItem(Menu+"18 - Yard/Arrow barrel")]
    static void Barrel09()=>SelectProp("ArrowBarrel");
    static void SelectProp(string key)
    {
        var keep=ForestKeep.Existing();
        Transform yard=keep?keep.transform.Find("Yard"):null;
        if(yard)
            foreach(var sr in yard.GetComponentsInChildren<SpriteRenderer>(true))
                if(sr.sprite&&sr.sprite.name==key)
                {
                    Selection.activeGameObject=sr.gameObject;
                    EditorGUIUtility.PingObject(sr.gameObject);SceneView.RepaintAll();return;
                }
        Debug.LogWarning("Предмет не найден. Выйди из Play и выбери 16 - Set up Test09.");
    }
    [MenuItem(Menu+"17 - Check Test09")]
    static void Check09()=>CheckVisuals(false);
    static void CheckVisuals(bool test10)
    {
        string label=test10?"Test10":"Test09";
        var keep=ForestKeep.Existing();
        if(!keep||!keep.roadMesh){Debug.LogWarning("Открой BattleScene с Painted.");return;}
        int errors=0;
        void Need(bool ok,string message)
        {
            if(ok)return;
            errors++;Debug.LogError(label+" · "+message);
        }
        foreach(string id in new[]{"ForestKeep/KeepGroundFire","CastleWorld/WorldSprite","ForestKeep/OrcSkin"})
        {
            var sh=Resources.Load<Shader>(id);
            Need(sh&&sh.isSupported&&!ShaderUtil.ShaderHasError(sh),"Проверь шейдер "+id);
        }
        var guard=Resources.Load<Sprite>("ForestKeep/Watch/Guard");
        var twin=Resources.Load<Sprite>("ForestKeep/Watch/Cross4");
        Need(guard&&twin,"Проверь Guard и Cross4 в Resources/ForestKeep/Watch.");
        var yard=keep.transform.Find("Yard");
        int found=0;
        if(yard)
        {
            var props=yard.GetComponentsInChildren<SpriteRenderer>(true);
            foreach(string id in new[]{"Rail","ArrowStand","ArrowBarrel"})
            {
                foreach(var sr in props)
                {
                    if(!sr.sprite||!sr.enabled||sr.sprite.name!=id)continue;
                    found++;break;
                }
            }
            foreach(var sr in props)
                Need(!sr.sprite||sr.sprite.name!="Yard"||!sr.enabled,"Включён старый общий рисунок двора.");
        }
        Need(found==3,"Проверь три отдельных объекта двора через пункт 16.");
        if(test10)
        {
            var verge=keep.transform.Find("Terrain/Verge");
            var grass=verge?verge.GetComponent<SpriteRenderer>():null;
            Need(keep.Raised&&grass&&grass.sprite&&grass.sprite==keep.meadowArt&&
                 grass.sprite.rect.height==101+ForestKeep.LiftPixels,"Проверь лужайку через пункт 19.");
            var trees=keep.transform.Find("Trees");
            Need(trees!=null,"Не найден Painted/Trees.");
            if(trees&&Application.isPlaying)
            {
                var props=new MaterialPropertyBlock();
                foreach(var tree in trees.GetComponentsInChildren<SpriteRenderer>())
                {
                    if(!tree.enabled||!tree.sprite)continue;
                    tree.GetPropertyBlock(props);
                    Need(props.GetVector("_KeepTree").z>0&&Mathf.Abs(props.GetVector("_KeepBend").y)>=.29f,
                        "Не закреплено основание дерева "+tree.name);
                }
            }
            foreach(string id in new[]{"Rail","ArrowStand","ArrowBarrel"})
            {
                var asset=Resources.Load<Sprite>("ForestKeep/Watch/"+id);
                Need(asset&&asset.texture&&asset.texture.mipmapCount>1&&asset.texture.mipMapBias<-.7f,"Проверь параметры импорта "+id+".png.meta");
            }
        }
        int troops=0,spirits=0;
        if(Application.isPlaying)
        {
            var wave=Object.FindAnyObjectByType<WaveSpawner>();
            foreach(var unit in Object.FindObjectsByType<CityArcherUnit>(FindObjectsInactive.Exclude,FindObjectsSortMode.None))
            {
                var r=unit.GetComponent<SpriteRenderer>();
                Need(unit.Rigged&&r&&r.sprite==guard&&unit.transform.Find("Bow and drawstring"),"Проверь лук и тело "+unit.name);
                if(wave&&r)Need(Mathf.Abs(r.bounds.center.y-wave.roadCenterY)+r.bounds.extents.y<=wave.roadHeight*.5f+.001f,
                    "Стрелок вне дороги · "+unit.name);
                troops++;
            }
            foreach(var spirit in Object.FindObjectsByType<ThunderClone>(FindObjectsInactive.Exclude,FindObjectsSortMode.None))
            {
                var part=spirit.transform.Find("SpiritGroundFeet/SpiritBody");
                var r=part?part.GetComponent<SpriteRenderer>():null;
                var block=new MaterialPropertyBlock();
                if(r)r.GetPropertyBlock(block);
                Need(r&&r.sprite==twin&&block.GetFloat("_CDKind")>5.5f,"Проверь белый облик духа.");
                spirits++;
            }
        }
        Debug.Log(label+" · Ошибок "+errors+". Предметов "+found+"/3. Активных лучников "+troops+
            ". Активных духов "+spirits+". Персонажи проверяются только в Play, пока видны на поле.");
    }
    // Optional, read-only inventory. A matching file hash does not imply that
    // two asset GUIDs or their import settings are interchangeable.
    [MenuItem(Menu+"21 - Audit assets (CSV)")]
    static void Audit10()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)
        {Debug.LogWarning("Выйди из Play перед проверкой файлов.");return;}
        string target=EditorUtility.SaveFilePanel("Отчёт по исходным файлам",
            System.IO.Directory.GetParent(Application.dataPath).FullName,"CastleDefense_Assets_"+System.DateTime.Now.ToString("yyyyMMdd_HHmmss"),"csv");
        if(string.IsNullOrEmpty(target))return;
        if(System.IO.File.Exists(target)||target.Replace('\\','/').StartsWith(Application.dataPath+"/",System.StringComparison.OrdinalIgnoreCase))
        {Debug.LogWarning("Выбери новое имя за пределами Assets.");return;}
        var paths=new System.Collections.Generic.List<string>();
        var roots=new System.Collections.Generic.List<string>();
        var sizes=new System.Collections.Generic.Dictionary<string,long>();
        var counts=new System.Collections.Generic.Dictionary<long,int>();
        var hashes=new System.Collections.Generic.Dictionary<string,string>();
        var frequencies=new System.Collections.Generic.Dictionary<string,int>();
        string Quote(string value)=>"\""+value.Replace("\"","\"\"")+"\"";
        try
        {
            foreach(var scene in EditorBuildSettings.scenes)
                if(scene.enabled&&System.IO.File.Exists(scene.path))roots.Add(scene.path);
            foreach(string path in AssetDatabase.GetAllAssetPaths())
            {
                if(!path.StartsWith("Assets/")||!System.IO.File.Exists(path))continue;
                long bytes=new System.IO.FileInfo(path).Length;
                paths.Add(path);sizes.Add(path,bytes);
                counts.TryGetValue(bytes,out int n);counts[bytes]=n+1;
                if(path.Contains("/Resources/"))roots.Add(path);
            }
            var linked=new System.Collections.Generic.HashSet<string>();
            if(roots.Count>0)linked.UnionWith(AssetDatabase.GetDependencies(roots.ToArray(),true));
            paths.Sort((a,b)=>sizes[b].CompareTo(sizes[a]));
            using(var sha=System.Security.Cryptography.SHA256.Create())
            {
                for(int i=0;i<paths.Count;i++)
                {
                    string path=paths[i];
                    if(i%32==0&&EditorUtility.DisplayCancelableProgressBar("Castle Defense",path,(float)i/paths.Count))return;
                    if(counts[sizes[path]]<2||sizes[path]==0)continue;
                    string digest;
                    using(var fs=System.IO.File.OpenRead(path))digest=System.BitConverter.ToString(sha.ComputeHash(fs)).Replace("-","");
                    hashes[path]=digest;
                    frequencies.TryGetValue(digest,out int copies);frequencies[digest]=copies+1;
                }
            }
            using(var output=new System.IO.StreamWriter(target,false,new System.Text.UTF8Encoding(true)))
            {
                output.WriteLine("Байты;Путь;Категория;Одинаковых файлов;SHA256 дубликатов;GUID");
                foreach(string path in paths)
                {
                    string group=path.Contains("/Editor/")?"Editor":path.Contains("/StreamingAssets/")?"StreamingAssets":
                        path.Contains("/Resources/")?"Resources":linked.Contains(path)?"Зависимость сцен или Resources":"Нужна ручная проверка";
                    int copies=hashes.TryGetValue(path,out string hash)?frequencies[hash]:1;
                    output.WriteLine(sizes[path]+";"+Quote(path)+";"+group+";"+copies+";"+(copies>1?hash:"")+";"+AssetDatabase.AssetPathToGUID(path));
                }
            }
            Debug.Log("Test10 · Файлов "+paths.Count+". Отчёт по исходникам сохранён в "+target+". Размер сборки проверяется отдельно.");
        }
        catch(System.Exception error){Debug.LogError("Test10 · Ошибка отчёта. "+error.Message);}
        finally{EditorUtility.ClearProgressBar();}
    }
    [MenuItem(Menu+"14 - Set up Test08")]
    static void Watch()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetActiveScene().name!="BattleScene")
        {Debug.LogWarning("Открой BattleScene и выйди из Play.");return;}
        var layout=ForestKeep.Existing();
        if(!layout||!layout.gate){Debug.LogWarning("В сцене нет активного Painted.");return;}
        Undo.IncrementCurrentGroup();
        int group=Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Set up Forest Keep");
        Undo.RegisterFullObjectHierarchyUndo(layout.gameObject,"Set up Test08");
        if(layout.PrepareWatch(go=>Undo.RegisterCreatedObjectUndo(go,"Create "+go.name)))
        {
            EditorSceneManager.MarkSceneDirty(layout.gameObject.scene);
            SceneView.RepaintAll();
        }
        Undo.CollapseUndoOperations(group);
        var yard=layout.transform.Find("Yard");
        if(yard)Selection.activeGameObject=yard.gameObject;
        // Re-enable the existing editor preview when Test08 is installed.
        PaintedGamePreview.EnableForTest08();
        CheckWatch();
    }
    [MenuItem(Menu+"15 - Check Test08")]
    static void CheckWatch()
    {
        int units=0,objects=0;
        foreach(string key in new[]{"Bow","Vic","Cross","Fire","Ice","Gold","Lore"})
        {
            int n=key=="Gold"||key=="Lore"||key=="Bow"?3:5;
            for(int i=0;i<n;i++)
                if(Resources.Load<Sprite>("ForestKeep/Watch/"+key+i))units++;
                else Debug.LogError("Test08 · Нет спрайта "+key+i);
        }
        var keep=ForestKeep.Existing();
        if(!keep||!keep.gate){Debug.LogWarning("Открой BattleScene с Painted.");return;}
        var yard=keep.transform.Find("Yard");
        if(yard)foreach(var r in yard.GetComponentsInChildren<SpriteRenderer>(true))
            if(r.sprite&&r.enabled&&(r.sprite.name=="Rail"||r.sprite.name=="ArrowStand"||r.sprite.name=="ArrowBarrel"))objects++;
        bool anchor=keep.gate.Find("Upgrade anchor")!=null;
        string report=$"Test08 · Обликов {units}/29. Предметов двора {objects}. Привязка ворот {anchor}.";
        if(units!=29||objects<3||!anchor)Debug.LogWarning(report+" Проверь пункт 14 и импорт Watch.");
        else Debug.Log(report);
        if(Application.isPlaying)
        {
            foreach(var r in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Exclude,FindObjectsSortMode.None))
            {
                if(r.name!="Hero motion"&&r.name!="Archer rig")continue;
                if(r.enabled&&(!r.sharedMesh||!r.sharedMaterial||!r.sharedMaterial.mainTexture||r.forceRenderingOff))
                    Debug.LogWarning("Test08 · Проверь отображение "+r.transform.parent.name,r);
            }
            var castle=Object.FindAnyObjectByType<Castle>();
            if(castle&&castle.CanOpenUpgradePanel)
            {
                var slot=castle.GetComponentInChildren<CastleUpgradeSlotClick>();
                if(!slot||!slot.TryGetComponent<BoxCollider2D>(out var box)||!box.enabled||
                   !slot.TryGetComponent<SpriteRenderer>(out var border)||!border.enabled||
                   !border.sprite||border.forceRenderingOff||border.color.a<.95f)
                    Debug.LogWarning("Test08 · Проверь клик и рамку ворот.");
            }
        }
    }
    [MenuItem(Menu+"7 - Raise road and castle")]
    static void Lift()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        var layout=ForestKeep.Existing();
        if(!layout||!layout.gate||!layout.roadMesh){Debug.LogWarning("Сначала добавь Painted в BattleScene.");return;}
        Undo.RegisterFullObjectHierarchyUndo(layout.gameObject,"Raise road and castle");
        if(layout.RaiseRoad())EditorSceneManager.MarkSceneDirty(layout.gameObject.scene);
        Selection.activeGameObject=layout.gameObject;
    }
    [MenuItem(Menu+"1 - Add painted world")]
    static void Build()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetActiveScene().name!="BattleScene")
        { Debug.LogWarning("Открой BattleScene и выйди из Play Mode.");return; }
        var instance=ForestKeep.Existing();
        if(!instance)
        {
            var template=AssetDatabase.LoadAssetAtPath<GameObject>(Path);
            if(!template){Debug.LogError("Не импортирована Painted.paintkeep. Проверь Console.");return;}
            var go=PrefabUtility.IsPartOfPrefabAsset(template) ? (GameObject)PrefabUtility.InstantiatePrefab(template) : Object.Instantiate(template);
            if(!go){Debug.LogError("Не удалось создать Forest Keep.");return;}
            go.name=template.name;
            Undo.RegisterCreatedObjectUndo(go,"Add Forest Keep");
            if(PrefabUtility.IsOutermostPrefabInstanceRoot(go))PrefabUtility.UnpackPrefabInstance(go,PrefabUnpackMode.Completely,InteractionMode.UserAction);
            instance=go.GetComponent<ForestKeep>();
            EditorSceneManager.MarkSceneDirty(go.scene);
        }
        foreach(var old in Object.FindObjectsByType<ForestKeep>(FindObjectsInactive.Exclude,FindObjectsSortMode.None))
        {
            if(old==instance||old.painted)continue;
            Undo.RecordObject(old.gameObject,"Hide previous Test02");
            old.gameObject.SetActive(false);
        }
        Legacy(false);
        Selection.activeGameObject=instance.gameObject;
        Debug.Log("Forest Keep · Painted добавлен. Редактируй дочерние объекты в Scene и сохрани сцену.");
    }
    static void Legacy(bool show)
    {
        foreach(string key in new[]{"Background","CastleArea","CityArcherManager"})
        {
            var obj=GameObject.Find(key);if(!obj)continue;
            if(show)SceneVisibilityManager.instance.Show(obj,true);
            else SceneVisibilityManager.instance.Hide(obj,true);
        }
    }
    [MenuItem(Menu+"2 - Check scene and rigs")]
    static void Check()
    {
        int bad=0,active=0;
        var layout=ForestKeep.Existing();
        if(!layout||!layout.gate||!layout.roadMesh)
        {
            Debug.LogError("Сначала добавь Forest Keep через 1 - Add painted world.");return;
        }
        foreach(var sr in layout.GetComponentsInChildren<SpriteRenderer>(true))
            if(!sr.sprite){bad++;Debug.LogError("Пустой слой "+sr.name,sr);}
        foreach(string id in new[]{"Normal","Fast","Tank","BossA","BossB"})
        {
            string name="Enemies/"+id;
            if(!Resources.Load<Texture2D>(name)&&!Resources.Load<Sprite>(name))
            {Debug.LogError("Нет спрайта Resources/"+name);bad++;}
        }
        var shader=Resources.Load<Shader>("ForestKeep/OrcSkin");
        if(!shader||!shader.isSupported||ShaderUtil.ShaderHasError(shader))
        {Debug.LogError("Проверь ForestKeep/OrcSkin.shader");bad++;}
        if(Application.isPlaying)
        {
            if(!ForestKeep.Active){Debug.LogError("Не работает привязка поля");bad++;}
            foreach(var enemy in Object.FindObjectsByType<EnemyVisual>(FindObjectsInactive.Exclude,FindObjectsSortMode.None))
            {
                var rig=enemy.GetComponentInChildren<SkinnedMeshRenderer>(true);
                if(!enemy.Ready||!rig||!rig.sharedMesh||rig.bones.Length!=12||!rig.sharedMaterial)
                {Debug.LogError("Не собран скелет "+enemy.name,enemy);bad++;}
                else active++;
            }
        }
        if(bad==0)Debug.Log("Forest Keep · ресурсы на месте. Активных скелетов "+active+
            (active==0 ? ". Для проверки движения повтори во время волны." : "."));
        else Debug.LogError("Forest Keep · ошибок "+bad);
    }
    [MenuItem(Menu+"8 - Check Test04 hotfix")]
    static void Check04()
    {
        var layout=ForestKeep.Existing();
        var wave=Object.FindAnyObjectByType<WaveSpawner>();
        var grid=Object.FindAnyObjectByType<HeroSlotManager>();
        if(!layout||!wave||!grid){Debug.LogError("Test04 — открой BattleScene с объектом Painted.");return;}
        int issues=0;
        void Verify(bool pass,string message)
        {
            if(!pass){Debug.LogError("Test04 — "+message);issues++;}
        }
        Verify(layout.Raised,"Сначала выбери 7 - Raise road and castle и сохрани сцену.");
        Verify(layout.meadowArt && layout.meadowArt.rect.height==101+ForestKeep.LiftPixels,"Нет луга. Выполни Reimport для Painted.paintkeep.");
        var prefab=wave.bossPrefab;
        if(!prefab||!prefab.GetComponent<Enemy>())prefab=wave.enemyPrefab;
        Verify(prefab && prefab.GetComponent<Enemy>(),"Для босса нужен префаб с Enemy.");
        foreach(string key in new[]{"BossA","BossB","Tank"})
            Verify(Resources.Load<Texture2D>("Enemies/"+key)||Resources.Load<Sprite>("Enemies/"+key),"Нет Enemies/"+key);
        int cycle=wave.bossEveryWaves;
        Verify(cycle>0,"Волны боссов отключены.");
        if(cycle>0)Debug.Log("Test04 — плановый босс в конце спавна волны "+((wave.currentWave+cycle-1)/cycle*cycle)+".");
        for(int stage=0;stage<=4;stage++)
        {
            var form=IceBalance.For(stage);
            if(form.Strip)continue;
            Vector2 r=form.Radius;
            Verify(Mathf.Abs(r.y/r.x-IceBalance.GroundAspect)<.001f &&
              IceMageCombat.Inside(new Vector2(.6f*r.x,.8f*r.y),Vector2.zero,r) &&
              !IceMageCombat.Inside(new Vector2(.8f*r.x,.8f*r.y),Vector2.zero,r),
              "Граница эллипса. Эволюция "+stage);
        }
        if(Application.isPlaying)
        {
            Verify(ForestKeep.Active,"Не запущена локация.");
            Canvas.ForceUpdateCanvases();
            var counters=Object.FindObjectsByType<KeepDigits>(FindObjectsInactive.Exclude,FindObjectsSortMode.None);
            Verify(counters.Length==6,"Проверь шесть полей HUD.");
            foreach(var number in counters)Verify(number.HasNumber,"Пустой счётчик "+number.transform.parent.name);
            bool menu=GameStateManager.Instance && GameStateManager.Instance.currentState==GameStateManager.GameState.Menu;
            if(menu)
            {
                foreach(var squad in Object.FindObjectsByType<CityArcherSlotClick>(FindObjectsInactive.Exclude,FindObjectsSortMode.None))
                {
                    var border=squad.GetComponent<SpriteRenderer>();
                    Verify(border && border.enabled && Mathf.Abs(border.bounds.size.x-ForestKeep.SlotEdge)<.01f &&
                        Mathf.Abs(border.bounds.size.y-ForestKeep.SlotEdge)<.01f,"Проверь рамку отряда "+squad.name);
                }
            }
            int arrows=0;
            foreach(var unit in Object.FindObjectsByType<CityArcherUnit>(FindObjectsInactive.Exclude,FindObjectsSortMode.None))
            {
                var rig=unit.GetComponentInChildren<SkinnedMeshRenderer>();
                Verify(unit.Rigged && rig && rig.bones.Length==6,"Проверь лучника "+unit.name);
                arrows++;
            }
            int used=0;
            for(int id=1;id<=12;id++)
            {
                var slot=grid.GetSlotTransform(id);
                Verify(slot!=null,"Не найдена ячейка "+id);
                if(slot==null)continue;
                if(menu && grid.IsSlotUnlocked(id))
                {
                    var t=slot.Find("EmptySlotVisual");
                    var border=t?t.GetComponent<SpriteRenderer>():null;
                    Verify(border && border.enabled && border.gameObject.activeInHierarchy &&
                        Mathf.Abs(border.bounds.size.x-ForestKeep.SlotEdge)<.01f &&
                        Mathf.Abs(border.bounds.size.y-ForestKeep.SlotEdge)<.01f,"Рамка ячейки "+id);
                }
                var hero=grid.GetInstalledHeroInSlot(id);
                if(!hero)continue;
                used++;
                var click=slot.GetComponentInChildren<EmptyHeroSlotClick>(true);
                Verify(click && click.slotIndex==id,"Неверная привязка ячейки "+id);
                if(GameStateManager.Instance && GameStateManager.Instance.currentState==GameStateManager.GameState.Battle)
                {
                    var box=click?click.GetComponent<BoxCollider2D>():null;
                    Verify(box && box.enabled && box.gameObject.activeInHierarchy,"Неактивна область ульты "+id);
                }
            }
            foreach(var unit in Object.FindObjectsByType<EnemyVisual>(FindObjectsInactive.Exclude,FindObjectsSortMode.None))
            {
                if(!unit.Heavy)continue;
                float ratio=unit.GetComponent<Enemy>().IsBoss?4:2;
                Verify(Mathf.Approximately(unit.Height,EnemyVisual.OldTank(wave.roadHeight)*ratio),"Проверь размер "+unit.name);
            }
            Debug.Log("Test04 — героев "+used+", городских лучников "+arrows+", живых боссов "+wave.LivingBossCount+".");
        }
        if(issues==0)Debug.Log("Test04 — проверки пройдены."+(Application.isPlaying?"":" Для проверки персонажей и HUD повтори во время волны."));
    }
    [MenuItem(Menu+"9 - Preview hero actions")]
    static void GestureTest()
    {
        if(!Application.isPlaying||!GameStateManager.Instance||
            GameStateManager.Instance.currentState!=GameStateManager.GameState.Menu)
        {Debug.Log("Запусти Play и оставайся в меню перед волной.");return;}
        foreach(var actor in Object.FindObjectsByType<Hero>(FindObjectsInactive.Exclude,FindObjectsSortMode.None))
            if(actor.isInstalled&&actor.isPurchased)actor.PreviewIdleGesture();
    }
    [MenuItem(Menu+"10 - Preview sunset or sunrise")]
    static void PreviewTransition()
    {
        if(!Application.isPlaying || !CastleWorld.PreviewTransition())
            Debug.LogWarning("Запусти BattleScene в Play, выбери Full или Light через F8.");
    }
    [MenuItem(Menu+"11 - Preview wind")]
    static void PreviewWind()
    {
        if(Application.isPlaying && ForestKeep.Active)ForestKeep.TestGust();
        else Debug.LogWarning("Запусти BattleScene в Play.");
    }
    [MenuItem(Menu+"12 - Check combat poses (5s)")]
    static void CheckPoses()
    {
        var w=Object.FindAnyObjectByType<CastleWorld>();
        if(!Application.isPlaying||!w||!w.isActiveAndEnabled||!ForestKeep.Active||
           !GameStateManager.Instance||GameStateManager.Instance.currentState!=GameStateManager.GameState.Battle)
        {Debug.LogWarning("Сначала начни волну.");return;}
        w.StartCoroutine(SamplePoses());
    }
    static System.Collections.IEnumerator SamplePoses()
    {
        var heroes=Object.FindObjectsByType<Hero>(FindObjectsInactive.Exclude,FindObjectsSortMode.None);
        int samples=0,actors=0,frames=0;
        var end=new WaitForEndOfFrame();
        var until=Time.unscaledTimeAsDouble+5;
        var bodies=new SpriteRenderer[heroes.Length];
        var props=new Renderer[heroes.Length][];
        for(int i=0;i<heroes.Length;i++)
        {
            var h=heroes[i];
            if(!h||!h.isInstalled||!h.isPurchased)continue;
            var rig=h.transform.Find("Hero motion");
            if(rig)props[i]=rig.GetComponentsInChildren<Renderer>(true);
            if(h.heroName=="Bow Master"||h.heroName=="Victoria"||h.IsCrossbowman)
            {
                if(!h.aimSprite){Debug.LogError("Нет Aim у "+h.heroName,h);yield break;}
                bodies[i]=h.GetComponent<SpriteRenderer>();actors++;
            }
        }
        if(actors==0){Debug.LogWarning("Установи хотя бы одного героя со стойкой Aim.");yield break;}
        while(Time.unscaledTimeAsDouble<until)
        {
            yield return end;
            if(!GameStateManager.Instance||GameStateManager.Instance.currentState!=GameStateManager.GameState.Battle)
            {Debug.LogWarning("Проверка прервана. Запусти её во время длинной волны.");yield break;}
            frames++;
            for(int i=0;i<heroes.Length;i++)
            {
                var h=heroes[i];
                if(!h||!h.isInstalled||!h.isPurchased)continue;
                if(bodies[i])
                {
                    if(bodies[i].sprite!=h.aimSprite)
                    {Debug.LogError("Потеря Aim у "+h.heroName,h);yield break;}
                    samples++;
                }
                if(props[i]==null)continue;
                foreach(var part in props[i])
                    if(part && part.enabled && !(part is SkinnedMeshRenderer))
                    {Debug.LogError("В бою виден предмет из меню у "+h.heroName,h);yield break;}
            }
        }
        if(samples==0){Debug.LogWarning("Нет данных по стойкам.");yield break;}
        Debug.Log("Test06 · Aim сохранялся, предметы меню скрыты. Проверено кадров "+frames+", стрелков "+actors+".");
    }
    [MenuItem(Menu+"Show legacy objects in Scene view")]
    static void Show(){Legacy(true);}
}
#endif
