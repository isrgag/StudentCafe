using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;

public static class CafeBuild
{
    const string Scene = "Assets/Scenes/CafeMain.unity";
    static Color Hex(string code) { ColorUtility.TryParseHtmlString("#" + code, out var c); return c; }

    static void Place(Transform t, float x, float y, float w, float h)
    {
        var r = (RectTransform)t;
        r.anchorMin = r.anchorMax = r.pivot = Vector2.one * .5f;
        r.sizeDelta = new Vector2(w,h);
        r.anchoredPosition = new Vector2(x,y);
        r.localScale = Vector3.one;
    }

    static TMP_FontAsset FontAsset()
    {
        const string path = "Assets/Resources/CafeSans.asset";
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (font) return font;
        font = TMP_FontAsset.CreateFontAsset(AssetDatabase.LoadAssetAtPath<Font>("Assets/Resources/DejaVuSans.ttf"));
        AssetDatabase.CreateAsset(font,path);
        AssetDatabase.AddObjectToAsset(font.material,font);
        AssetDatabase.AddObjectToAsset(font.atlasTexture,font);
        font.TryAddCharacters("АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯ0123456789 ₽★.,+–-/");
        EditorUtility.SetDirty(font);
        AssetDatabase.SaveAssets();
        return font;
    }

    public static void Setup()
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath("Assets/Resources/CafeAtlas.png");
        importer.textureType = TextureImporterType.Default;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.mipmapEnabled = true;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();

        var scene = EditorSceneManager.OpenScene(Scene);
        var ui = GameObject.Find("GameUI").transform;
        var scaler = ui.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920,1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        var manager = new SerializedObject(ui.GetComponent<CafeUIManager>());
        var top = ui.Find("TopBar");
        var bottom = ui.Find("BottomBar");
        var font = FontAsset();
        foreach (var bar in new[]{top,bottom})
        {
            var layout = bar.GetComponent<HorizontalLayoutGroup>();
            if (layout) layout.enabled = false;
            var bg = bar.GetComponent<Image>();
            bg.sprite = null;
            bg.color = Hex("493025");
            Place(bar,0,bar==top ? 495 : -485,1920,bar==top ? 90 : 110);
        }
        string[] fields = {"Menu","Shop","Upgrade","Finance","Settings"};
        string[] titles = {"МЕНЮ","ЗАКУПКИ","УЛУЧШЕНИЯ","ФИНАНСЫ","НАСТРОЙКИ"};
        var template = bottom.Find("MenuButton");
        for (int i=0;i<5;i++)
        {
            string key = fields[i], field = char.ToLowerInvariant(key[0])+key.Substring(1);
            var t = bottom.Find(key+"Button");
            if (!t && i==1) t = bottom.Find("Button");
            if (!t) t = UnityEngine.Object.Instantiate(template,bottom);
            t.name = key+"Button";
            t.SetSiblingIndex(i);
            Place(t,(i-2)*305,0,250,70);
            var b = t.GetComponent<Button>() ?? t.gameObject.AddComponent<Button>();
            var img = t.GetComponent<Image>();
            img.color = Color.white;
            img.raycastTarget = true;
            b.targetGraphic = img;
            b.transition = Selectable.Transition.ColorTint;
            var c = ColorBlock.defaultColorBlock;
            c.normalColor = c.selectedColor = Hex("A66B45");
            c.highlightedColor = Hex("C58B61");
            c.pressedColor = Hex("805034");
            b.colors = c;
            var label = t.GetComponentInChildren<TMP_Text>(true);
            Place(label.transform,0,0,248,68);
            label.font = font;
            label.text = titles[i];
            label.fontSize = 24;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Hex("FFF1D6");
            label.raycastTarget = false;
            var panel = ui.Find(key+"Panel");
            Place(panel,0,10,1920,880);
            panel.GetComponent<Image>().enabled = false;
            foreach (Transform child in panel) child.gameObject.SetActive(false);
            panel.gameObject.SetActive(i==0);
            manager.FindProperty(field+"Button").objectReferenceValue = b;
            manager.FindProperty(field+"Panel").objectReferenceValue = panel.gameObject;
        }
        manager.ApplyModifiedPropertiesWithoutUndo();
        string[] hud = {"DayText","MoneyText","ProfitText","RatingText"};
        string[] values = {"ДЕНЬ  1","БЮДЖЕТ  15 000 ₽","ПРИБЫЛЬ  0 ₽","★  4,0 / 5"};
        for (int i=0;i<4;i++)
        {
            var t = top.Find(hud[i]).GetComponent<TMP_Text>();
            Place(t.transform,new[]{-740,-300,235,710}[i],0,490,80);
            t.font = font;
            t.fontSize = 26;
            t.text = values[i];
            t.alignment = TextAlignmentOptions.Center;
            t.fontStyle = FontStyles.Bold;
            t.color = Hex(i==3 ? "FFD786" : "FFF1D6");
            t.raycastTarget = false;
        }
        var bgRenderer = GameObject.Find("CafeBackground").GetComponent<SpriteRenderer>();
        var size = bgRenderer.bounds.size;
        Camera.main.orthographicSize = Mathf.Min(size.y,size.x*9/16)*.5f;
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new Exception("CafeMain save failed");
        EditorBuildSettings.scenes = new[]{new EditorBuildSettingsScene(Scene,true)};
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = false;
        AssetDatabase.SaveAssets();
        Debug.Log("CAFE SETUP OK");
    }

    [MenuItem("StudentCafe/Build Windows")]
    public static void Build()
    {
        CafeChecks.Run();
        string path = Environment.GetEnvironmentVariable("CAFE_BUILD") ?? "Build/StudentCafe.exe";
        var report = BuildPipeline.BuildPlayer(new[]{Scene},path,BuildTarget.StandaloneWindows64,BuildOptions.None);
        if (report.summary.result!=BuildResult.Succeeded) throw new Exception("Build failed");
        Debug.Log("CAFE BUILD OK");
    }
}
