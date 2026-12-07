using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Menu: LAST SIGNAL > Minimap Baker.
// Takes ONE top-down picture of your island and saves it as a flat image for the minimap.
public class MinimapBaker : EditorWindow
{
    private const string Folder = "Assets/Maps";
    private const string PngPath = Folder + "/MinimapTexture.png";
    private const string DataPath = Folder + "/MinimapData.asset";

    private Vector2 center;
    private float size = 600f;
    private int resolution = 2048;
    private float brightness = 1.15f;
    private float gizmoY = 50f;
    private bool fitted;

    [MenuItem("LAST SIGNAL/Minimap Baker")]
    private static void Open()
    {
        GetWindow<MinimapBaker>("Minimap Baker");
    }

    private void OnEnable()
    {
        SceneView.duringSceneGui += DrawBounds;

        if (!fitted)
        {
            FitToMission();
            fitted = true;
        }
    }

    private void OnDisable()
    {
        SceneView.duringSceneGui -= DrawBounds;
    }

    private void DrawBounds(SceneView view)
    {
        Handles.color = Color.yellow;
        Handles.DrawWireCube(new Vector3(center.x, gizmoY, center.y), new Vector3(size, 100f, size));
    }

    private void OnGUI()
    {
        EditorGUILayout.HelpBox(
            "1. Make the yellow box (see the Scene view) cover your whole playable area.\n" +
            "2. Press BAKE MAP. The image and data are saved in Assets/Maps.",
            MessageType.Info);

        EditorGUI.BeginChangeCheck();
        center = EditorGUILayout.Vector2Field("Center (X, Z)", center);
        size = Mathf.Max(50f, EditorGUILayout.FloatField("Size (metres)", size));
        if (EditorGUI.EndChangeCheck())
            SceneView.RepaintAll();

        resolution = EditorGUILayout.IntPopup("Texture size", resolution,
            new[] { "1024", "2048", "4096" }, new[] { 1024, 2048, 4096 });
        brightness = EditorGUILayout.Slider("Brightness", brightness, 0.7f, 1.8f);

        GUILayout.Space(6);
        if (GUILayout.Button("Fit to mission objects")) FitToMission();
        if (GUILayout.Button("Fit to terrain under the player")) FitToTerrain();
        if (GUILayout.Button("Fit to selected objects")) FitToSelection();

        GUILayout.Space(10);
        EditorGUILayout.LabelField("Detail: " + (size / resolution).ToString("0.00") + " m per pixel");

        using (new EditorGUI.DisabledScope(Application.isPlaying))
        {
            if (GUILayout.Button("BAKE MAP", GUILayout.Height(36)))
                Bake();
        }
    }

    // ---------- Fitting ----------

    private void ApplyBounds(Bounds bounds, float marginScale)
    {
        center = new Vector2(bounds.center.x, bounds.center.z);
        size = Mathf.Max(Mathf.Max(bounds.size.x, bounds.size.z) * marginScale, 250f);
        gizmoY = bounds.center.y;
        SceneView.RepaintAll();
        Repaint();
    }

    private void FitToMission()
    {
        List<Vector3> points = new List<Vector3>();

        foreach (MissionInteractable o in FindObjectsByType<MissionInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None)) points.Add(o.transform.position);
        foreach (MissionCollectible o in FindObjectsByType<MissionCollectible>(FindObjectsInactive.Include, FindObjectsSortMode.None)) points.Add(o.transform.position);
        foreach (MedKit o in FindObjectsByType<MedKit>(FindObjectsInactive.Include, FindObjectsSortMode.None)) points.Add(o.transform.position);
        foreach (LoreNote o in FindObjectsByType<LoreNote>(FindObjectsInactive.Include, FindObjectsSortMode.None)) points.Add(o.transform.position);
        foreach (PlayerController o in FindObjectsByType<PlayerController>(FindObjectsInactive.Include, FindObjectsSortMode.None)) points.Add(o.transform.position);

        if (points.Count == 0)
            return;

        Bounds bounds = new Bounds(points[0], Vector3.zero);

        foreach (Vector3 point in points)
            bounds.Encapsulate(point);

        ApplyBounds(bounds, 1.35f);
    }

    private void FitToTerrain()
    {
        PlayerController player = FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);
        Vector3 at = player != null ? player.transform.position : Vector3.zero;

        foreach (Terrain terrain in Terrain.activeTerrains)
        {
            Vector3 position = terrain.GetPosition();
            Vector3 terrainSize = terrain.terrainData.size;

            if (at.x >= position.x && at.x <= position.x + terrainSize.x &&
                at.z >= position.z && at.z <= position.z + terrainSize.z)
            {
                ApplyBounds(new Bounds(position + terrainSize * 0.5f, terrainSize), 1f);
                return;
            }
        }

        Debug.LogWarning("Minimap Baker: the player is not over any terrain.");
    }

    private void FitToSelection()
    {
        Bounds bounds = new Bounds();
        bool any = false;

        foreach (GameObject go in Selection.gameObjects)
        {
            foreach (Renderer renderer in go.GetComponentsInChildren<Renderer>())
            {
                if (!any) { bounds = renderer.bounds; any = true; }
                else bounds.Encapsulate(renderer.bounds);
            }

            Terrain terrain = go.GetComponent<Terrain>();

            if (terrain != null)
            {
                Bounds terrainBounds = new Bounds(
                    terrain.GetPosition() + terrain.terrainData.size * 0.5f, terrain.terrainData.size);

                if (!any) { bounds = terrainBounds; any = true; }
                else bounds.Encapsulate(terrainBounds);
            }
        }

        if (any)
            ApplyBounds(bounds, 1.1f);
    }

    // ---------- Baking ----------

    private void Bake()
    {
        float topY = 300f;

        foreach (Terrain terrain in Terrain.activeTerrains)
            topY = Mathf.Max(topY, terrain.GetPosition().y + terrain.terrainData.size.y);

        float cameraY = topY + 200f;

        // Things we switch off or change for the picture, restored afterwards.
        List<GameObject> hiddenPlayers = new List<GameObject>();
        List<Light> hiddenLights = new List<Light>();
        Dictionary<Terrain, float> pixelErrors = new Dictionary<Terrain, float>();
        bool oldFog = RenderSettings.fog;

        GameObject cameraObject = null;
        RenderTexture target = null;
        Texture2D picture = null;

        try
        {
            // The player and runtime lights (lightning, power lights) must not be in the picture.
            foreach (PlayerController p in FindObjectsByType<PlayerController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (p.gameObject.activeSelf)
                {
                    hiddenPlayers.Add(p.gameObject);
                    p.gameObject.SetActive(false);
                }
            }

            foreach (Light l in FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (l.type != LightType.Directional && l.enabled)
                {
                    hiddenLights.Add(l);
                    l.enabled = false;
                }
            }

            foreach (Terrain terrain in Terrain.activeTerrains)
            {
                pixelErrors[terrain] = terrain.heightmapPixelError;
                terrain.heightmapPixelError = 1f;
            }

            RenderSettings.fog = false;

            cameraObject = new GameObject("MinimapBakeCamera");
            cameraObject.hideFlags = HideFlags.HideAndDontSave;

            Camera cam = cameraObject.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = size * 0.5f;
            cam.aspect = 1f;
            cam.nearClipPlane = 1f;
            cam.farClipPlane = cameraY + 1000f;
            cam.transform.position = new Vector3(center.x, cameraY, center.y);
            cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.2f, 0.28f, 1f);
            cam.cullingMask = ~LayerMask.GetMask("UI");
            cam.allowHDR = false;

            UniversalAdditionalCameraData extra = cam.GetUniversalAdditionalCameraData();
            extra.renderPostProcessing = false;
            extra.antialiasing = AntialiasingMode.None;

            target = new RenderTexture(resolution, resolution, 24, RenderTextureFormat.ARGB32);
            target.Create();

            // Preferred way to render a camera by hand in URP; falls back to the older call.
            UniversalRenderPipeline.SingleCameraRequest request =
                new UniversalRenderPipeline.SingleCameraRequest { destination = target };

            if (RenderPipeline.SupportsRenderRequest(cam, request))
            {
                RenderPipeline.SubmitRenderRequest(cam, request);
            }
            else
            {
                cam.targetTexture = target;
                cam.Render();
                cam.targetTexture = null;
            }

            RenderTexture.active = target;
            picture = new Texture2D(resolution, resolution, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, resolution, resolution), 0, 0);
            RenderTexture.active = null;

            if (!Mathf.Approximately(brightness, 1f))
            {
                Color32[] pixels = picture.GetPixels32();

                for (int i = 0; i < pixels.Length; i++)
                {
                    pixels[i].r = (byte)Mathf.Min(255, Mathf.RoundToInt(pixels[i].r * brightness));
                    pixels[i].g = (byte)Mathf.Min(255, Mathf.RoundToInt(pixels[i].g * brightness));
                    pixels[i].b = (byte)Mathf.Min(255, Mathf.RoundToInt(pixels[i].b * brightness));
                }

                picture.SetPixels32(pixels);
            }

            picture.Apply();

            Directory.CreateDirectory(Folder);
            File.WriteAllBytes(PngPath, picture.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = null;

            foreach (GameObject p in hiddenPlayers) if (p != null) p.SetActive(true);
            foreach (Light l in hiddenLights) if (l != null) l.enabled = true;
            foreach (KeyValuePair<Terrain, float> pair in pixelErrors)
                if (pair.Key != null) pair.Key.heightmapPixelError = pair.Value;

            RenderSettings.fog = oldFog;

            if (cameraObject != null) DestroyImmediate(cameraObject);
            if (target != null) { target.Release(); DestroyImmediate(target); }
            if (picture != null) DestroyImmediate(picture);
        }

        Import();
    }

    private void Import()
    {
        AssetDatabase.ImportAsset(PngPath, ImportAssetOptions.ForceUpdate);

        TextureImporter importer = AssetImporter.GetAtPath(PngPath) as TextureImporter;

        if (importer != null)
        {
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.mipmapEnabled = true;
            importer.isReadable = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Trilinear;
            importer.maxTextureSize = resolution;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
        }

        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(PngPath);
        MinimapData data = AssetDatabase.LoadAssetAtPath<MinimapData>(DataPath);

        if (data == null)
        {
            data = CreateInstance<MinimapData>();
            AssetDatabase.CreateAsset(data, DataPath);
        }

        data.texture = texture;
        data.worldMin = new Vector2(center.x - size * 0.5f, center.y - size * 0.5f);
        data.worldSize = size;
        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();

        // Hook it up to the Minimap in the open scene.
        Minimap minimap = FindFirstObjectByType<Minimap>();
        string message = "Saved to " + Folder + ".";

        if (minimap != null)
        {
            SerializedObject serialized = new SerializedObject(minimap);
            serialized.FindProperty("data").objectReferenceValue = data;
            serialized.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(minimap.gameObject.scene);
            message += "\nAssigned to the Minimap in this scene. Press Ctrl+S to save the scene.";
        }
        else
        {
            message += "\nNo Minimap object found: drag MinimapData onto the Minimap component's Data field.";
        }

        EditorGUIUtility.PingObject(texture);
        EditorUtility.DisplayDialog("Minimap baked", message, "OK");
    }
}
