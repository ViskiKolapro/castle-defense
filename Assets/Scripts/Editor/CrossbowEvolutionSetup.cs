using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CrossbowEvolutionSetup
{
    [MenuItem("Tools/Castle Defense/Install Crossbowman Evolutions")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorUtility.DisplayDialog("Арбалетчик","Сначала выйди из Play Mode.","OK"); return; }
        var hero = UnityEngine.Object.FindObjectsByType<Hero>(FindObjectsInactive.Include).FirstOrDefault(h=>h.heroName=="Crossbowman");
        if (hero == null) { EditorUtility.DisplayDialog("Арбалетчик","Открой BattleScene.","OK"); return; }
        string[] names = { "CrossbowmanPiercingEvolution1Ready","CrossbowmanPiercingEvolution1Aim","CrossbowmanPiercingEvolution1Card","CrossbowmanFormationBreakerEvolution2Ready","CrossbowmanFormationBreakerEvolution2Aim","CrossbowmanFormationBreakerEvolution2Card","CrossbowmanFormationBreakerBolt", "CrossbowmanThunderEvolution1Ready", "CrossbowmanThunderEvolution1Aim", "CrossbowmanThunderEvolution1Card", "CrossbowmanThunderEvolution2Ready", "CrossbowmanThunderEvolution2Aim", "CrossbowmanThunderEvolution2Card", "CrossbowmanThunderBolt", "CrossbowmanThunderCloneReady", "CrossbowmanThunderCloneAim", "CrossbowmanThunderCloneBolt" };
        string[] paths = names.Select(n=>AssetDatabase.FindAssets(n+" t:Texture2D").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p=>System.IO.Path.GetFileNameWithoutExtension(p)==n)).ToArray();
        if(paths.Any(p=>string.IsNullOrEmpty(p))) { EditorUtility.DisplayDialog("Арбалетчик","Не найдены спрайты: "+string.Join(", ",names.Where((n,i)=>string.IsNullOrEmpty(paths[i]))),"OK"); return; }
        if(!EditorUtility.DisplayDialog("Арбалетчик","Подключить обе ветки (17 спрайтов) и сохранить сцену? Новые изображения будут импортированы как Single Sprite. Сохранения игрока не меняются.","Подключить","Отмена"))return;
        Sprite[] s=new Sprite[names.Length];
        for(int i=0;i<paths.Length;i++)
        {
            var importer=AssetImporter.GetAtPath(paths[i]) as TextureImporter;
            if(importer!=null && (i>=7 || importer.textureType!=TextureImporterType.Sprite || importer.spriteImportMode!=SpriteImportMode.Single))
            {
                importer.textureType=TextureImporterType.Sprite; importer.spriteImportMode=SpriteImportMode.Single;
                importer.alphaIsTransparency=true; importer.mipmapEnabled=false;
                if(i>=7) {
                    importer.textureCompression=TextureImporterCompression.Uncompressed;
                    importer.maxTextureSize=4096;
                    if(i==7||i==8||i==10||i==11||i==14||i==15) {
                        // Match the base sprite's visible height and world-space foot position.
                        // Measurements are alpha-silhouette bounds of the supplied PNGs.
                        var baseSprite=hero.BaseReady;
                        float basePPU=baseSprite!=null?baseSprite.pixelsPerUnit:100f;
                        float imageHeight=i==7?1011f:i==8?1016f:i==10?1128f:i==11?1079f:i==14?1141f:1078f;
                        float footX=i==7?596.5f:i==8?596f:i==10?644f:i==11?613.5f:i==14?645f:614f;
                        float bottom=i==7?57f:i==8?56f:i==10?42f:i==11?59f:i==14?40f:60f;
                        float ratio=imageHeight/1005f;
                        importer.spritePixelsPerUnit=basePPU*ratio;
                        float w=(i==7||i==8)?1333f:1312f;
                        float h=(i==7||i==8)?1180f:1199f;
                        var settings=new TextureImporterSettings(); importer.ReadTextureSettings(settings);
                        settings.spriteAlignment=(int)SpriteAlignment.Custom;
                        settings.spritePivot=new Vector2((footX+68.5f*ratio)/w,(bottom+533f*ratio)/h);
                        importer.SetTextureSettings(settings);
                    }
                }
                importer.SaveAndReimport();
            }
            s[i]=AssetDatabase.LoadAllAssetsAtPath(paths[i]).OfType<Sprite>().FirstOrDefault();
            if(s[i]==null){EditorUtility.DisplayDialog("Арбалетчик","Не удалось импортировать "+names[i],"OK");return;}
        }
        Undo.RecordObject(hero,"Crossbowman Evolutions");
        hero.crossbowReady1=s[0]; hero.crossbowAim1=s[1]; hero.crossbowCard1=s[2];
        hero.crossbowReady2=s[3]; hero.crossbowAim2=s[4]; hero.crossbowCard2=s[5]; hero.crossbowBolt2=s[6];
        hero.crossbowThunderReady1=s[7]; hero.crossbowThunderAim1=s[8]; hero.crossbowThunderCard1=s[9];
        hero.crossbowThunderReady2=s[10]; hero.crossbowThunderAim2=s[11]; hero.crossbowThunderCard2=s[12];
        hero.crossbowThunderBolt=s[13]; hero.crossbowCloneReady=s[14]; hero.crossbowCloneAim=s[15]; hero.crossbowCloneBolt=s[16];
        // The project already has a working trail shader (Victoria's red trail).
        // Use its material without modifying the shared asset.
        foreach(string n in new[]{"VictoriaRedElfArrowEvolution2","VictoriaBlueElfArrowEvolution2","GoldenArrow"})
        {
            string path=AssetDatabase.FindAssets(n+" t:Prefab").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p=>System.IO.Path.GetFileNameWithoutExtension(p)==n);
            if(string.IsNullOrEmpty(path))continue;
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var trail=prefab!=null?prefab.GetComponentInChildren<TrailRenderer>(true):null;
            if(trail!=null && trail.sharedMaterial!=null && trail.sharedMaterial.shader!=null && trail.sharedMaterial.shader.isSupported){string materialPath="Assets/CrossbowMetallicTrail.mat";
                Material metallic=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                if(metallic==null)
                {
                    metallic=new Material(trail.sharedMaterial);
                    if(metallic.HasProperty("_BaseColor"))metallic.SetColor("_BaseColor",Color.white);
                    if(metallic.HasProperty("_Color"))metallic.SetColor("_Color",Color.white);
                    AssetDatabase.CreateAsset(metallic,materialPath);
                }
                hero.crossbowTrailMaterial=metallic;break;}
        }
        EditorUtility.SetDirty(hero); AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(hero.gameObject.scene);
        EditorSceneManager.SaveScene(hero.gameObject.scene);
        Selection.activeGameObject=hero.gameObject;
        EditorUtility.DisplayDialog("Арбалетчик",hero.crossbowTrailMaterial!=null?"Готово. Запусти Play и открой эволюции арбалетчика.":"Спрайты подключены, но рабочий материал следа не найден. Остальная механика будет работать; след пока отключён.","OK");
    }
}
