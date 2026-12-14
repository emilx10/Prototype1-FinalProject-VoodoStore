using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Builds Assets/Scenes/MainMenu.unity out of the game's own art and puts it first in Build Settings.
/// Menu: Tools > Voodoo Store > Build Main Menu Scene. Safe to re-run; it overwrites the menu scene.
/// </summary>
public static class MainMenuSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/MainMenu.unity";
    private const string GeneratedFolder = "Assets/Art/UI Assets/MainMenu";
    private const string BackgroundPath = "Assets/Art/Main Store Background/Store Background.PNG";
    private const string ButtonPath = "Assets/Art/UI Assets/Button For Text.png";
    private const string VinesPath = "Assets/Art/UI Assets/Main Panel Leavs.png";
    private const string FontPath = "Assets/Art/Fonts/Voodoo Regular SDF.asset";
    private const string AudioManagerPrefabPath = "Assets/Prefabs/AudioManager.prefab";

    // Palette sampled from the game's existing UI (opening-cinematic title, sell panel, copper buttons).
    private static readonly Color TitleGold = new Color(0.96f, 0.82f, 0.43f, 1f);
    private static readonly Color LabelCream = new Color(1f, 0.91f, 0.66f, 1f);
    private static readonly Color OutlinePurple = new Color32(31, 12, 35, 255);
    private static readonly Color VineTint = new Color(0.55f, 0.68f, 0.5f, 1f);
    private static readonly Color WarmGlow = new Color(1f, 0.62f, 0.25f, 0.6f);

    [MenuItem("Tools/Voodoo Store/Build Main Menu Scene")]
    public static void BuildMenuItem()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        Build();
        EditorUtility.DisplayDialog("Main Menu", "Built " + ScenePath + " and set it as the first scene in Build Settings.", "OK");
    }

    /// <summary>Batch-mode entry: -executeMethod MainMenuSceneBuilder.BuildFromCommandLine [-captureTo path.png]</summary>
    public static void BuildFromCommandLine()
    {
        Build();

        string[] args = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(args, "-captureTo");
        if (i >= 0 && i + 1 < args.Length)
            Capture(args[i + 1]);
    }

    private static void Build()
    {
        Sprite vignette = EnsureGeneratedSprite("Menu Vignette.png", 512, VignetteAlpha);
        Sprite softGlow = EnsureGeneratedSprite("Menu Soft Glow.png", 256, SoftGlowAlpha);

        Sprite background = LoadSprite(BackgroundPath, null);
        Sprite buttonSprite = LoadSprite(ButtonPath, "Button For Text_0");
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        Material textMaterial = EnsureTextMaterial(font);

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Camera
        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        Camera cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        camGo.transform.position = new Vector3(0f, 0f, -10f);

        // Event system (project uses the new Input System)
        GameObject esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        esGo.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

        // Canvas
        GameObject canvasGo = new GameObject("Main Menu Canvas", typeof(RectTransform));
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();
        Transform root = canvasGo.transform;

        // Background: the shop interior, slightly dimmed so the title reads.
        Image bg = CreateImage("Background", root, background, new Color(0.82f, 0.78f, 0.8f, 1f));
        bg.preserveAspect = false;
        Stretch(bg.rectTransform);

        Image vig = CreateImage("Vignette", root, vignette, new Color(0.04f, 0.01f, 0.05f, 1f));
        Stretch(vig.rectTransform);

        // Dark pool behind the title + button keeps text contrast high without hiding the art.
        Image pool = CreateImage("Title Shade", root, softGlow, new Color(0.03f, 0.01f, 0.04f, 0.88f));
        Place(pool.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(2000f, 950f));

        // Vines from the game's panel art framing the corners.
        CreateVine(root, VinesPath, "Main Panel Leavs_0", new Vector2(0f, 1f), new Vector2(60f, -10f), 2.0f, false);
        CreateVine(root, VinesPath, "Main Panel Leavs_1", new Vector2(1f, 1f), new Vector2(-70f, -10f), 2.0f, false);
        CreateVine(root, VinesPath, "Main Panel Leavs_4", new Vector2(0f, 0f), new Vector2(40f, 20f), 2.0f, false);
        CreateVine(root, VinesPath, "Main Panel Leavs_5", new Vector2(1f, 0f), new Vector2(-20f, 0f), 1.9f, false);

        // Fireflies are spawned at runtime into this layer.
        GameObject fireflyGo = new GameObject("Fireflies", typeof(RectTransform));
        fireflyGo.transform.SetParent(root, false);
        Stretch((RectTransform)fireflyGo.transform);

        // Title
        TextMeshProUGUI title = CreateText("Title", root, "VOODO STORE", font, textMaterial, 180f, TitleGold);
        title.characterSpacing = 6f;
        Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(1600f, 280f));

        // Play button: warm glow + the game's red/copper text button.
        Image glow = CreateImage("Play Glow", root, softGlow, WarmGlow);
        Place(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -170f), new Vector2(760f, 380f));

        Image buttonImage = CreateImage("Play Button", root, buttonSprite, Color.white);
        buttonImage.raycastTarget = true;
        buttonImage.preserveAspect = true;
        Place(buttonImage.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -170f), new Vector2(440f, 196f));

        Button play = buttonImage.gameObject.AddComponent<Button>();
        play.targetGraphic = buttonImage;
        ColorBlock colors = play.colors;
        colors.normalColor = new Color(0.9f, 0.88f, 0.88f, 1f);
        colors.highlightedColor = Color.white;
        colors.selectedColor = Color.white;
        colors.pressedColor = new Color(0.68f, 0.62f, 0.62f, 1f);
        colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 1f);
        colors.fadeDuration = 0.15f;
        play.colors = colors;

        TextMeshProUGUI label = CreateText("Label", buttonImage.transform, "PLAY", font, textMaterial, 96f, LabelCream);
        label.characterSpacing = 8f;
        Stretch(label.rectTransform);
        label.rectTransform.offsetMin = new Vector2(20f, 14f);
        label.rectTransform.offsetMax = new Vector2(-20f, -10f);

        // Fade overlay (transparent in the editor; the controller fades it in/out at runtime).
        GameObject fadeGo = new GameObject("Fade Overlay", typeof(RectTransform), typeof(CanvasGroup));
        fadeGo.transform.SetParent(root, false);
        Stretch((RectTransform)fadeGo.transform);
        Image fadeImage = fadeGo.AddComponent<Image>();
        fadeImage.color = Color.black;
        CanvasGroup fadeGroup = fadeGo.GetComponent<CanvasGroup>();
        fadeGroup.alpha = 0f;
        fadeGroup.blocksRaycasts = false;

        // Controller wiring
        MainMenuController controller = canvasGo.AddComponent<MainMenuController>();
        SerializedObject so = new SerializedObject(controller);
        so.FindProperty("playButton").objectReferenceValue = play;
        so.FindProperty("fadeOverlay").objectReferenceValue = fadeGroup;
        so.FindProperty("title").objectReferenceValue = title.rectTransform;
        so.FindProperty("playGlow").objectReferenceValue = glow;
        so.FindProperty("fireflyLayer").objectReferenceValue = fireflyGo.transform;
        so.FindProperty("audioManagerPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(AudioManagerPrefabPath);
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuildSettingsFirst(ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("[MainMenuSceneBuilder] Built " + ScenePath);
    }

    // ---------- helpers ----------

    private static void AddToBuildSettingsFirst(string path)
    {
        List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.Where(s => s.path != path).ToList();
        scenes.Insert(0, new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static Sprite LoadSprite(string path, string subName)
    {
        Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
        if (sprites.Length == 0)
        {
            Debug.LogWarning("[MainMenuSceneBuilder] No sprite at " + path);
            return null;
        }
        return subName == null ? sprites[0] : sprites.FirstOrDefault(s => s.name == subName) ?? sprites[0];
    }

    private static void CreateVine(Transform parent, string path, string sprite, Vector2 corner, Vector2 offset, float scale, bool flip)
    {
        Sprite s = LoadSprite(path, sprite);
        if (s == null)
            return;

        Image img = CreateImage("Vine " + sprite.Substring(sprite.Length - 1), parent, s, VineTint);
        img.preserveAspect = true;
        RectTransform rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = corner;
        rt.anchoredPosition = offset;
        rt.sizeDelta = s.rect.size * scale;
        if (flip)
            rt.localScale = new Vector3(-1f, 1f, 1f);
    }

    private static Image CreateImage(string name, Transform parent, Sprite sprite, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Image img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private static TextMeshProUGUI CreateText(string name, Transform parent, string text, TMP_FontAsset font, Material mat, float size, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        if (font != null)
            t.font = font;
        if (mat != null)
            t.fontSharedMaterial = mat;
        t.text = text;
        t.fontSize = size;
        t.enableAutoSizing = true;
        t.fontSizeMin = size * 0.4f;
        t.fontSizeMax = size;
        t.alignment = TextAlignmentOptions.Center;
        t.color = color;
        t.raycastTarget = false;
        return t;
    }

    /// <summary>Persistent material preset: dark purple outline + soft drop shadow, like the cinematic title.</summary>
    private static Material EnsureTextMaterial(TMP_FontAsset font)
    {
        if (font == null)
            return null;

        EnsureFolder(GeneratedFolder);
        string path = GeneratedFolder + "/Voodoo Menu Title.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(font.material) { name = "Voodoo Menu Title" };
            AssetDatabase.CreateAsset(mat, path);
        }

        mat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.28f);
        mat.SetColor(ShaderUtilities.ID_OutlineColor, OutlinePurple);
        mat.SetFloat(ShaderUtilities.ID_FaceDilate, 0.25f);
        mat.EnableKeyword(ShaderUtilities.Keyword_Underlay);
        mat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0f, 0f, 0f, 0.75f));
        mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.6f);
        mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.6f);
        mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.5f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private delegate float AlphaFn(float distance01);

    private static float VignetteAlpha(float d) => Mathf.SmoothStep(0f, 0.92f, Mathf.InverseLerp(0.45f, 1.15f, d));
    private static float SoftGlowAlpha(float d) => Mathf.Pow(Mathf.Clamp01(1f - d), 1.8f);

    private static Sprite EnsureGeneratedSprite(string fileName, int size, AlphaFn alpha)
    {
        EnsureFolder(GeneratedFolder);
        string assetPath = GeneratedFolder + "/" + fileName;

        if (!File.Exists(assetPath))
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Elliptical distance so it stretches nicely over 16:9.
                    float dx = (x + 0.5f - half) / half;
                    float dy = (y + 0.5f - half) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha(d)));
                }
            }
            tex.Apply();
            File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(assetPath);
        }

        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(assetPath);
        if (importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder))
            return;
        string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
    }

    private static void Place(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    /// <summary>Renders the open menu scene to a PNG (used to preview from batch mode). Does not save changes.</summary>
    private static void Capture(string pngPath)
    {
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        Camera cam = Camera.main;
        if (canvas == null || cam == null)
            return;

        RenderTexture rt = new RenderTexture(1920, 1080, 24);
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 5f;
        cam.targetTexture = rt;
        Canvas.ForceUpdateCanvases();
        cam.Render();
        Canvas.ForceUpdateCanvases();
        cam.Render();

        RenderTexture.active = rt;
        Texture2D shot = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        shot.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
        shot.Apply();
        File.WriteAllBytes(pngPath, shot.EncodeToPNG());
        RenderTexture.active = null;
        cam.targetTexture = null;
        Debug.Log("[MainMenuSceneBuilder] Captured " + pngPath);
    }
}
