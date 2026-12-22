#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class VictoriaBlueArrowSetup
{
    private const string BlueSpritePath = "Assets/Sprites/Heroes/Victoria/VictoriaBlueElfArrow.png";
    private const string RedOne = "VictoriaRedElfArrow";
    private const string RedTwo = "VictoriaRedElfArrowEvolution2";
    private const string BlueOne = "VictoriaBlueElfArrow";
    private const string BlueTwo = "VictoriaBlueElfArrowEvolution2";

    [MenuItem("Tools/Castle Defense/Setup Victoria Blue Arrows")]
    private static void Setup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Victoria", "Сначала выйди из Play Mode.", "OK");
            return;
        }

        if (PrefabStageUtility.GetCurrentPrefabStage() != null)
        {
            EditorUtility.DisplayDialog("Victoria",
                "Сначала выйди из режима редактирования префаба стрелы и вернись в BattleScene.",
                "OK");
            return;
        }

        try
        {
            Scene scene = SceneManager.GetActiveScene();
            Hero[] heroes = UnityEngine.Object.FindObjectsByType<Hero>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            Hero[] victorias = heroes.Where(h => h.gameObject.scene == scene &&
                string.Equals(h.heroName?.Trim(), "Victoria", StringComparison.OrdinalIgnoreCase)).ToArray();
            if (victorias.Length != 1)
                throw new InvalidOperationException("Открой BattleScene: в активной сцене должна быть ровно одна Victoria с компонентом Hero.");

            string red2Path = FindPrefab(RedTwo, true);
            string red1Path = FindPrefab(RedOne, false) ?? red2Path;
            GameObject red2Asset = AssetDatabase.LoadAssetAtPath<GameObject>(red2Path);

            if (red2Asset.GetComponentInChildren<SpriteRenderer>(true) == null)
                throw new InvalidOperationException("У красной стрелы II не найден Sprite Renderer.");
            TrailRenderer redTrail = red2Asset.GetComponentsInChildren<TrailRenderer>(true)
                .FirstOrDefault(t => t.enabled && t.sharedMaterial != null);
            if (redTrail == null || redTrail.sharedMaterial.shader == null ||
                !redTrail.sharedMaterial.shader.isSupported ||
                redTrail.sharedMaterial.shader.name == "Hidden/InternalErrorShader")
                throw new InvalidOperationException("Сначала сохрани рабочий материал Trail Renderer красной стрелы II.");

            if (!red2Asset.GetComponentsInChildren<SpriteRenderer>(true).Any(IsGlow))
                throw new InvalidOperationException("В красной стреле II не найден дочерний Glow/Grow.");

            string folder = Path.GetDirectoryName(red2Path).Replace('\\', '/');
            string oldBlue1 = FindPrefab(BlueOne, false);
            string oldBlue2 = FindPrefab(BlueTwo, false);
            string blue1Path = oldBlue1 ?? folder + "/" + BlueOne + ".prefab";
            string blue2Path = oldBlue2 ?? folder + "/" + BlueTwo + ".prefab";

            if (oldBlue1 != null || oldBlue2 != null)
            {
                if (!EditorUtility.DisplayDialog("Victoria – обновление",
                    "Синие префабы уже существуют. Перенастроить их по рабочим красным префабам? " +
                    "Красные стрелы и сохранения игроков не изменятся.",
                    "Перенастроить", "Отмена"))
                    return;
            }

            Sprite blue = GetBlueSprite();
            if (blue == null) return; // User declined a necessary import change.

            GameObject blue1 = BuildPrefab(red1Path, blue1Path, BlueOne, blue, false);
            GameObject blue2 = BuildPrefab(red2Path, blue2Path, BlueTwo, blue, true);

            Hero victoria = victorias[0];
            Undo.RecordObject(victoria, "Assign Victoria Blue Evolution Arrows");
            victoria.victoriaBlueEvolution1ProjectilePrefab = blue1;
            victoria.victoriaBlueEvolution2ProjectilePrefab = blue2;
            if (PrefabUtility.IsPartOfPrefabInstance(victoria))
                PrefabUtility.RecordPrefabInstancePropertyModifications(victoria);
            EditorUtility.SetDirty(victoria);
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();

            Selection.activeGameObject = victoria.gameObject;
            EditorUtility.DisplayDialog("Victoria – готово",
                "Созданы и назначены обе синие стрелы.\n\n" +
                "I: обычная стрела без следа и свечения.\n" +
                "II: синее свечение и синий след с материалом красной II.\n\n" +
                "Нажми Ctrl+S для сохранения BattleScene, затем Play.",
                "OK");
            Debug.Log("Victoria blue arrows setup complete: " + blue1Path + " | " + blue2Path, victoria);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            EditorUtility.DisplayDialog("Victoria – настройка прервана",
                e.Message + "\n\nЕсли один из синих префабов успел создаться, его можно перенастроить повторным запуском.",
                "OK");
        }
    }

    private static string FindPrefab(string name, bool required)
    {
        string[] paths = AssetDatabase.FindAssets(name + " t:Prefab", new[] { "Assets" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => string.Equals(Path.GetFileNameWithoutExtension(p), name, StringComparison.OrdinalIgnoreCase))
            .Distinct().ToArray();
        if (paths.Length > 1)
            throw new InvalidOperationException("Найдено несколько префабов с именем " + name +
                ". Уточни имена, чтобы скрипт не перезаписал чужой префаб.");
        if (paths.Length == 1) return paths[0];
        if (required) throw new FileNotFoundException("Не найден префаб " + name + ".prefab.");
        return null;
    }

    private static Sprite GetBlueSprite()
    {
        string path = BlueSpritePath;
        if (AssetDatabase.LoadMainAssetAtPath(path) == null)
        {
            string[] candidates = AssetDatabase.FindAssets(BlueOne + " t:Texture2D", new[] { "Assets" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => string.Equals(Path.GetFileNameWithoutExtension(p), BlueOne, StringComparison.OrdinalIgnoreCase))
                .Distinct().ToArray();
            if (candidates.Length != 1)
                throw new FileNotFoundException("Не найден однозначный спрайт " + BlueSpritePath);
            path = candidates[0];
        }

        Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
        // The user's PNG is imported in Multiple mode. If it contains exactly
        // one Sprite already, keep its GUID/local ID and import settings.
        if (sprites.Length == 1) return sprites[0];

        if (!EditorUtility.DisplayDialog("Синяя стрела – импорт",
            "PNG импортирован без одного цельного спрайта. Переключить только эту картинку в Sprite Mode: Single? " +
            "Если на неё уже были ссылки как на отдельные фрагменты Multiple, они могут потребовать переназначения.",
            "Сделать Single", "Отмена"))
            return null;

        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) throw new InvalidOperationException("Не удалось открыть настройки импорта синей стрелы.");
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.SaveAndReimport();
        Sprite result = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
        if (result == null) throw new InvalidOperationException("Синяя стрела не импортировалась как Sprite.");
        return result;
    }

    private static bool IsGlow(SpriteRenderer renderer)
    {
        string n = renderer.gameObject.name;
        return n.IndexOf("glow", StringComparison.OrdinalIgnoreCase) >= 0 ||
               n.IndexOf("grow", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static GameObject BuildPrefab(string sourcePath, string destPath, string name,
        Sprite blueSprite, bool enhanced)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(sourcePath);
        try
        {
            root.name = name;
            SpriteRenderer main = root.GetComponent<SpriteRenderer>();
            if (main == null || main.sprite == null)
                throw new InvalidOperationException("У исходной стрелы отсутствует основной спрайт: " + sourcePath);

            Sprite redSprite = main.sprite;
            // Keep approximately the same arrow length in world units while
            // retaining the source prefab's proportions and child glow scale.
            float ratio = redSprite.bounds.size.x / Mathf.Max(0.001f, blueSprite.bounds.size.x);
            Vector3 scale = root.transform.localScale;
            root.transform.localScale = new Vector3(scale.x * ratio, scale.y * ratio, scale.z);
            main.sprite = blueSprite;
            main.color = Color.white;
            main.enabled = true;

            foreach (SpriteRenderer sr in root.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sr == main) continue;
                bool glow = IsGlow(sr);
                if (sr.sprite == redSprite || glow)
                    sr.sprite = blueSprite;
                if (!glow) continue;

                if (enhanced)
                {
                    sr.gameObject.SetActive(true);
                    sr.enabled = true;
                    sr.color = new Color(0.25f, 0.65f, 1f, sr.color.a);
                }
                else
                {
                    sr.gameObject.SetActive(false);
                }
            }

            foreach (TrailRenderer trail in root.GetComponentsInChildren<TrailRenderer>(true))
            {
                if (!enhanced)
                {
                    trail.emitting = false;
                    trail.enabled = false;
                    continue;
                }

                // Retain the working shared material, width, time, alignment
                // and relative render order from the configured red II prefab.
                if (!trail.enabled || trail.sharedMaterial == null ||
                    trail.sharedMaterial.shader == null || !trail.sharedMaterial.shader.isSupported ||
                    trail.sharedMaterial.shader.name == "Hidden/InternalErrorShader")
                {
                    // Ignore optional disabled or invalid auxiliary trails.
                    trail.emitting = false;
                    trail.enabled = false;
                    continue;
                }
                trail.emitting = true;
                trail.autodestruct = false;
                Gradient g = new Gradient();
                g.SetKeys(new[]
                {
                    new GradientColorKey(new Color(0.35f, 0.8f, 1f), 0f),
                    new GradientColorKey(new Color(0.12f, 0.38f, 1f), 1f)
                }, new[]
                {
                    new GradientAlphaKey(0.8f, 0f),
                    new GradientAlphaKey(0.45f, 0.45f),
                    new GradientAlphaKey(0f, 1f)
                });
                trail.colorGradient = g;
            }

            root.SetActive(true);
            PrefabUtility.SaveAsPrefabAsset(root, destPath, out bool success);
            if (!success) throw new IOException("Не удалось сохранить " + destPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        AssetDatabase.ImportAsset(destPath);
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(destPath);
        if (prefab == null) throw new IOException("Не удалось загрузить сохранённый префаб " + destPath);
        return prefab;
    }
}
#endif
