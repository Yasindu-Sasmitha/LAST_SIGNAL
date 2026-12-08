using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Circular minimap in the bottom-right corner. Press M for the whole map.
// Shows a pre-baked flat image (no extra camera). Bake it with LAST SIGNAL > Minimap Baker.
public class Minimap : MonoBehaviour
{
    private enum Kind { Objective, Medkit, Note }

    private struct Marker
    {
        public Vector3 position;
        public Kind kind;
    }

    [Header("Map image (made by the Minimap Baker)")]
    [SerializeField] private MinimapData data;

    [Header("References (auto-found if empty)")]
    [SerializeField] private Transform player;
    [SerializeField] private Canvas canvas;

    [Header("Layout")]
    [SerializeField] private float mapSize = 220f;
    [SerializeField] private float largeMapSize = 560f;
    [SerializeField] private Vector2 margin = new Vector2(28f, 34f);
    [SerializeField] private KeyCode toggleKey = KeyCode.M;

    [Header("View")]
    [Tooltip("Metres from the centre to the edge of the small map.")]
    [SerializeField] private float worldRadius = 45f;
    [SerializeField] private bool rotateWithCamera = true;

    [Header("Markers")]
    [Tooltip("Arrow to the current objective. Turn off for pure exploration.")]
    [SerializeField] private bool guideToObjectives = true;
    [Tooltip("Radio parts only appear when this close (0 = always).")]
    [SerializeField] private float collectibleRevealRadius = 60f;

    private Transform playerRoot;
    private Camera mainCamera;

    private RectTransform root;
    private RectTransform mapRect;
    private RawImage mapImage;
    private RectTransform iconLayer;
    private RectTransform playerArrow;
    private RectTransform northLabel;
    private TMP_Text distanceText;
    private TMP_Text hintText;

    private Sprite circleSprite, triangleSprite, diamondSprite, plusSprite;
    private readonly List<Marker> markers = new List<Marker>();
    private readonly List<Image> icons = new List<Image>();

    private MissionInteractable[] allInteractables;
    private MissionCollectible[] allCollectibles;
    private MedKit[] allKits;
    private LoreNote[] allNotes;
    private int shownDistance = -2;

    private bool large;
    private bool visible = true;
    private float nextScan;

    private void Start()
    {
        if (data == null || data.texture == null)
        {
            Debug.LogError("Minimap: no map image. Run LAST SIGNAL > Minimap Baker first.");
            enabled = false;
            return;
        }

        if (player == null)
        {
            PlayerController found = FindFirstObjectByType<PlayerController>();
            if (found != null) player = found.transform;
        }

        if (canvas == null)
        {
            GameObject hud = GameObject.Find("HUDCanvas");
            canvas = hud != null ? hud.GetComponent<Canvas>() : FindFirstObjectByType<Canvas>();
        }

        if (player == null || canvas == null)
        {
            Debug.LogError("Minimap: assign the Player and the HUD Canvas.");
            enabled = false;
            return;
        }

        playerRoot = player;

        circleSprite = MakeSprite(128, (x, y) =>
            Mathf.Clamp01((1f - Mathf.Sqrt(x * x + y * y)) * 64f));
        diamondSprite = MakeSprite(64, (x, y) =>
            Mathf.Clamp01((1f - Mathf.Abs(x) - Mathf.Abs(y)) * 22f));
        triangleSprite = MakeSprite(64, (x, y) =>
        {
            float side = (0.7f * (0.9f - y) / 1.7f - Mathf.Abs(x)) * 32f;
            float bottom = (y + 0.8f) * 32f;
            return Mathf.Clamp01(Mathf.Min(side, bottom));
        });
        plusSprite = MakeSprite(64, (x, y) =>
        {
            float vertical = Mathf.Clamp01((0.32f - Mathf.Abs(x)) * 32f) *
                             Mathf.Clamp01((0.95f - Mathf.Abs(y)) * 32f);
            float horizontal = Mathf.Clamp01((0.32f - Mathf.Abs(y)) * 32f) *
                               Mathf.Clamp01((0.95f - Mathf.Abs(x)) * 32f);
            return Mathf.Max(vertical, horizontal);
        });

        // Cached once: searching the whole scene every scan creates garbage.
        allInteractables = FindObjectsByType<MissionInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        allCollectibles = FindObjectsByType<MissionCollectible>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        allKits = FindObjectsByType<MedKit>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        allNotes = FindObjectsByType<LoreNote>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        BuildUI();
        ApplyLayout();
    }

    private void Update()
    {
        // Only visible during normal play (hidden in menus, pause, cinematics, end screens).
        bool shouldShow = GameManager.Instance != null
            ? GameManager.Instance.IsPlaying
            : Time.timeScale > 0f;

        if (shouldShow != visible)
        {
            visible = shouldShow;
            root.gameObject.SetActive(visible);
        }

        if (!visible) return;

        if (Input.GetKeyDown(toggleKey))
        {
            large = !large;
            ApplyLayout();
        }

        if (Time.unscaledTime >= nextScan)
        {
            Scan();
            nextScan = Time.unscaledTime + 0.5f;
        }

        Refresh();
    }

    private void BuildUI()
    {
        root = NewUI("Minimap", canvas.transform);

        // Own canvas: moving icons then only rebuild the map, not the whole HUD.
        root.gameObject.AddComponent<Canvas>();

        Image frame = NewUI("Frame", root).gameObject.AddComponent<Image>();
        frame.sprite = circleSprite;
        frame.color = new Color(0.04f, 0.06f, 0.08f, 0.92f);
        frame.raycastTarget = false;
        Stretch(frame.rectTransform, -7f);

        RectTransform maskRect = NewUI("Mask", root);
        Image maskImage = maskRect.gameObject.AddComponent<Image>();
        maskImage.sprite = circleSprite;
        maskImage.raycastTarget = false;
        maskRect.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        Stretch(maskRect, 0f);

        // The map image is turned to match the camera. A square always covers the circle.
        mapRect = NewUI("Map", maskRect);
        mapImage = mapRect.gameObject.AddComponent<RawImage>();
        mapImage.texture = data.texture;
        mapImage.raycastTarget = false;
        Stretch(mapRect, 0f);

        iconLayer = NewUI("Icons", maskRect);
        Stretch(iconLayer, 0f);

        playerArrow = NewUI("PlayerArrow", maskRect);
        Image arrow = playerArrow.gameObject.AddComponent<Image>();
        arrow.sprite = triangleSprite;
        arrow.color = Color.white;
        arrow.raycastTarget = false;
        Center(playerArrow, 22f);

        northLabel = NewUI("North", root);
        TMP_Text n = northLabel.gameObject.AddComponent<TextMeshProUGUI>();
        n.text = "N";
        n.fontSize = 16f;
        n.color = new Color(1f, 0.35f, 0.3f);
        n.alignment = TextAlignmentOptions.Center;
        n.raycastTarget = false;
        Center(northLabel, 24f);

        RectTransform dist = NewUI("Distance", root);
        distanceText = dist.gameObject.AddComponent<TextMeshProUGUI>();
        distanceText.fontSize = 17f;
        distanceText.color = new Color(1f, 0.85f, 0.2f);
        distanceText.alignment = TextAlignmentOptions.Center;
        distanceText.raycastTarget = false;
        dist.anchorMin = dist.anchorMax = new Vector2(0.5f, 1f);
        dist.pivot = new Vector2(0.5f, 0f);
        dist.sizeDelta = new Vector2(260f, 26f);
        dist.anchoredPosition = new Vector2(0f, 10f);

        RectTransform hint = NewUI("Hint", root);
        hintText = hint.gameObject.AddComponent<TextMeshProUGUI>();
        hintText.fontSize = 14f;
        hintText.color = new Color(1f, 1f, 1f, 0.8f);
        hintText.alignment = TextAlignmentOptions.Center;
        hintText.raycastTarget = false;
        hint.anchorMin = hint.anchorMax = new Vector2(0.5f, 0f);
        hint.pivot = new Vector2(0.5f, 1f);
        hint.sizeDelta = new Vector2(200f, 22f);
        hint.anchoredPosition = new Vector2(0f, -10f);
    }

    private void ApplyLayout()
    {
        float size = large ? largeMapSize : mapSize;
        Vector2 anchor = large ? new Vector2(0.5f, 0.5f) : new Vector2(1f, 0f);

        root.anchorMin = anchor;
        root.anchorMax = anchor;
        root.pivot = anchor;
        root.anchoredPosition = large ? Vector2.zero : new Vector2(-margin.x, margin.y);
        root.sizeDelta = new Vector2(size, size);

        hintText.text = "[" + toggleKey + "] " + (large ? "Close map" : "Big map");
    }

    private void Scan()
    {
        markers.Clear();
        MissionManager manager = MissionManager.Instance;

        if (manager == null) return;

        if (guideToObjectives)
        {
            foreach (MissionInteractable item in allInteractables)
            {
                if (item != null && item.gameObject.activeInHierarchy && item.CanInteract)
                    Add(item.transform.position, Kind.Objective);
            }
        }

        foreach (MissionCollectible part in allCollectibles)
        {
            if (part == null || !part.gameObject.activeInHierarchy ||
                !manager.IsCurrentObjective(part.ObjectiveId))
                continue;

            Vector3 offset = part.transform.position - playerRoot.position;
            offset.y = 0f;

            if (collectibleRevealRadius <= 0f || offset.magnitude <= collectibleRevealRadius)
                Add(part.transform.position, Kind.Objective);
        }

        foreach (MedKit kit in allKits)
        {
            if (kit != null && kit.gameObject.activeInHierarchy)
                Add(kit.transform.position, Kind.Medkit);
        }

        foreach (LoreNote note in allNotes)
        {
            if (note != null && note.gameObject.activeInHierarchy)
                Add(note.transform.position, Kind.Note);
        }
    }

    private void Add(Vector3 position, Kind kind)
    {
        markers.Add(new Marker { position = position, kind = kind });
    }

    private void Refresh()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        // Small map turns with the camera; the big map keeps north up.
        float yawDegrees = !large && rotateWithCamera && mainCamera != null
            ? mainCamera.transform.eulerAngles.y
            : 0f;

        float side = data.worldSize;
        float radius = large ? side * 0.5f : worldRadius;

        // Small map follows the player; the big map shows the whole image.
        Vector3 focus = large
            ? new Vector3(data.worldMin.x + side * 0.5f, 0f, data.worldMin.y + side * 0.5f)
            : playerRoot.position;

        // Move a window over the flat image (setting an unchanged value costs nothing).
        float halfWindow = radius / side;
        float u = (focus.x - data.worldMin.x) / side;
        float v = (focus.z - data.worldMin.y) / side;
        mapImage.uvRect = new Rect(u - halfWindow, v - halfWindow, halfWindow * 2f, halfWindow * 2f);
        mapRect.localEulerAngles = new Vector3(0f, 0f, yawDegrees);

        float half = root.rect.width * 0.5f;
        float pixelsPerMetre = half / radius;
        float limit = half * 0.86f;

        float yaw = yawDegrees * Mathf.Deg2Rad;
        Vector3 right = new Vector3(Mathf.Cos(yaw), 0f, -Mathf.Sin(yaw));
        Vector3 up = new Vector3(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw));

        int used = 0;
        float nearest = float.MaxValue;
        float pulse = 1f + 0.15f * Mathf.Sin(Time.unscaledTime * 5f);

        foreach (Marker marker in markers)
        {
            Vector3 offset = marker.position - focus;
            offset.y = 0f;

            Vector2 point = new Vector2(
                Vector3.Dot(offset, right),
                Vector3.Dot(offset, up)) * pixelsPerMetre;

            bool clamped = false;

            if (point.magnitude > limit)
            {
                // Only objectives stick to the edge, so they point the way.
                if (marker.kind != Kind.Objective) continue;

                point = point.normalized * limit;
                clamped = true;
            }

            Image icon = GetIcon(used++);
            RectTransform rect = icon.rectTransform;
            rect.anchoredPosition = point;

            switch (marker.kind)
            {
                case Kind.Objective:
                    icon.sprite = diamondSprite;
                    icon.color = clamped
                        ? new Color(1f, 0.85f, 0.2f, 0.9f)
                        : new Color(1f, 0.85f, 0.2f, 1f);
                    rect.sizeDelta = new Vector2(20f, 20f);
                    rect.localScale = Vector3.one * pulse;

                    Vector3 real = marker.position - playerRoot.position;
                    real.y = 0f;
                    nearest = Mathf.Min(nearest, real.magnitude);
                    break;

                case Kind.Medkit:
                    icon.sprite = plusSprite;
                    icon.color = new Color(0.25f, 1f, 0.45f, 1f);
                    rect.sizeDelta = new Vector2(16f, 16f);
                    rect.localScale = Vector3.one;
                    break;

                default:
                    icon.sprite = circleSprite;
                    icon.color = new Color(0.45f, 0.75f, 1f, 1f);
                    rect.sizeDelta = new Vector2(11f, 11f);
                    rect.localScale = Vector3.one;
                    break;
            }
        }

        for (int i = used; i < icons.Count; i++)
            icons[i].gameObject.SetActive(false);

        // Only touch the text when the number changes: text rebuilds are costly.
        int distance = nearest < float.MaxValue ? Mathf.RoundToInt(nearest) : -1;

        if (distance != shownDistance)
        {
            shownDistance = distance;
            distanceText.text = distance >= 0 ? "OBJECTIVE  " + distance + " m" : "";
        }

        // Player arrow: sits where the player is (centre on the small map).
        Vector3 playerOffset = playerRoot.position - focus;
        playerOffset.y = 0f;
        Vector2 arrowPoint = new Vector2(
            Vector3.Dot(playerOffset, right),
            Vector3.Dot(playerOffset, up)) * pixelsPerMetre;
        if (arrowPoint.magnitude > limit) arrowPoint = arrowPoint.normalized * limit;

        playerArrow.anchoredPosition = arrowPoint;
        playerArrow.localEulerAngles = new Vector3(
            0f, 0f, -(playerRoot.eulerAngles.y - yawDegrees));

        // North sits on the ring and swings around as the camera turns.
        northLabel.anchoredPosition = new Vector2(-Mathf.Sin(yaw), Mathf.Cos(yaw)) * (half - 11f);
    }

    private Image GetIcon(int index)
    {
        while (icons.Count <= index)
        {
            RectTransform rect = NewUI("Icon", iconLayer);
            Image image = rect.gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            icons.Add(image);
        }

        Image icon = icons[index];
        icon.gameObject.SetActive(true);
        return icon;
    }

    private static RectTransform NewUI(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    private static void Stretch(RectTransform rect, float inset)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }

    private static void Center(RectTransform rect, float size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(size, size);
        rect.anchoredPosition = Vector2.zero;
    }

    private static Sprite MakeSprite(int size, System.Func<float, float, float> alphaAt)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Color[] pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f) / size * 2f - 1f;
                float ny = (y + 0.5f) / size * 2f - 1f;
                pixels[y * size + x] = new Color(1f, 1f, 1f, alphaAt(nx, ny));
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();

        return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
    }
}
