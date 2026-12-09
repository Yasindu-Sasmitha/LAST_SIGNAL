using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

// Plays the crash intro and the rescue ending. Add to an empty object and hook it to GameManager.
// Everything (canvas, film effects, title card, blink) is built at runtime.
// Works without video clips too: you still get the title card and the wake-up blink.
public class CinematicPlayer : MonoBehaviour
{
    [Serializable]
    public class Subtitle
    {
        [Tooltip("Seconds from the start of the video.")]
        public float time;
        public float duration = 3f;
        [TextArea(1, 3)] public string text;
    }

    [Header("Intro")]
    [SerializeField] private VideoClip introClip;
    [SerializeField] private List<Subtitle> introSubtitles = new List<Subtitle>();
    [SerializeField] private string titleLine = "DAY 1";
    [SerializeField] private string subtitleLine = "No signal. No rescue. One island.";
    [Tooltip("Optional: ear-ringing sound played after the white flash.")]
    [SerializeField] private AudioClip ringingSound;
    [SerializeField] private float silenceAfterFlash = 1.5f;

    [Header("Ending")]
    [SerializeField] private VideoClip endingClip;
    [SerializeField] private List<Subtitle> endingSubtitles = new List<Subtitle>();
    [SerializeField] private string endingTitle = "SIGNAL RECEIVED";
    [SerializeField] private string endingSubtitle = "Rescue is on the way.";

    [Header("Film look (makes generated video match the game)")]
    [SerializeField, Range(0f, 0.5f)] private float grain = 0.16f;
    [SerializeField, Range(0f, 1f)] private float vignette = 0.75f;
    [Tooltip("Hand-held camera wobble, in pixels.")]
    [SerializeField] private float handheldShake = 7f;
    [SerializeField] private float slowZoom = 0.05f;
    [SerializeField, Range(0f, 0.2f)] private float flicker = 0.05f;
    [SerializeField] private Color gradeTint = new Color(0.45f, 0.7f, 0.75f, 0.10f);
    [SerializeField, Range(0f, 0.25f)] private float letterbox = 0.11f;

    public bool IsRunning { get; private set; }

    private Canvas overlay;
    private bool built;

    private Coroutine filmRoutine, barsRoutine;
    private Image black, flash, haze, wakeVignette, flickerImage, scratchA, scratchB;
    private RawImage videoImage, grainImage;
    private AspectRatioFitter fitter;
    private CanvasGroup videoGroup, filmGroup, titleGroup;
    private RectTransform barTop, barBottom, lidTop, lidBottom;
    private TMP_Text titleText, subText, subtitleText, skipHint;

    private VideoPlayer player;
    private AudioSource audioSource;
    private RenderTexture videoTexture;

    private Sprite vignetteSprite, gradientSprite;
    private Texture2D noiseTexture;

    private bool videoFinished, videoFailed, skipAll;
    private float skipHeld, runTime, videoProgress, lidClosed = 1f;
    private float seed;

    public void PlayIntro(Action done)
    {
        if (!IsRunning)
            StartCoroutine(IntroRoutine(done));
    }

    public void PlayEnding(Action done)
    {
        if (!IsRunning)
            StartCoroutine(EndingRoutine(done));
    }

    private void OnDestroy()
    {
        if (videoTexture != null)
            videoTexture.Release();
    }

    // ---------- Per-frame: skip input and hand-held motion ----------

    private void Update()
    {
        if (!IsRunning)
            return;

        runTime += Time.unscaledDeltaTime;

        bool down = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.Return) ||
                    Input.GetKey(KeyCode.Escape);
        skipHeld = down ? skipHeld + Time.unscaledDeltaTime : 0f;

        if (skipHeld >= 0.6f)
            skipAll = true;

        // Hint only while the player might want it.
        float hintAlpha = runTime > 1.5f && !skipAll ? 0.7f : 0f;
        skipHint.color = new Color(1f, 1f, 1f, hintAlpha);

        if (videoGroup.alpha > 0.01f)
        {
            float t = Time.unscaledTime;
            float dx = (Mathf.PerlinNoise(t * 0.7f, seed) - 0.5f) * 2f * handheldShake;
            float dy = (Mathf.PerlinNoise(seed, t * 0.8f) - 0.5f) * 2f * handheldShake;
            float roll = (Mathf.PerlinNoise(t * 0.4f, seed + 7f) - 0.5f) * 0.8f;
            float scale = 1.04f + slowZoom * videoProgress;

            RectTransform rect = videoImage.rectTransform;
            rect.anchoredPosition = new Vector2(dx, dy);
            rect.localEulerAngles = new Vector3(0f, 0f, roll);
            rect.localScale = new Vector3(scale, scale, 1f);
        }
    }

    // Grain, flicker and film scratches change 24 times a second, like real film.
    private IEnumerator FilmLoop()
    {
        WaitForSecondsRealtime step = new WaitForSecondsRealtime(1f / 24f);

        while (true)
        {
            grainImage.uvRect = new Rect(UnityEngine.Random.value, UnityEngine.Random.value, 3f, 1.7f);
            flickerImage.color = new Color(0f, 0f, 0f, UnityEngine.Random.value * flicker);

            SetScratch(scratchA, UnityEngine.Random.value < 0.07f);
            SetScratch(scratchB, UnityEngine.Random.value < 0.04f);

            yield return step;
        }
    }

    private void SetScratch(Image scratch, bool visible)
    {
        scratch.gameObject.SetActive(visible);

        if (!visible) return;

        float x = UnityEngine.Random.value;
        RectTransform rect = scratch.rectTransform;
        rect.anchorMin = new Vector2(x, 0f);
        rect.anchorMax = new Vector2(x, 1f);
        scratch.color = new Color(1f, 1f, 1f, UnityEngine.Random.Range(0.08f, 0.25f));
    }

    // ---------- Intro ----------

    private IEnumerator IntroRoutine(Action done)
    {
        BeginRun();
        black.color = Color.black;

        if (introClip != null)
        {
            yield return PlayVideo(introClip, introSubtitles);

            // The crash: white flash, then silence.
            HideVideoLayers();
            flash.color = Color.white;

            if (ringingSound != null)
                audioSource.PlayOneShot(ringingSound, 0.6f);

            yield return Wait(0.15f);
            yield return Fade(a => flash.color = new Color(1f, 1f, 1f, 1f - a), 0.7f);
            yield return Wait(silenceAfterFlash);
        }
        else
        {
            yield return Wait(0.6f);
        }

        yield return TitleCard(titleLine, subtitleLine);
        yield return Wait(0.6f);
        yield return WakeUp();

        EndRun();

        if (done != null)
            done();
    }

    // Eyes open and close a few times, hazy and dizzy, then everything is clear.
    private IEnumerator WakeUp()
    {
        lidTop.gameObject.SetActive(true);
        lidBottom.gameObject.SetActive(true);
        SetLids(1f);

        haze.color = new Color(0.9f, 0.95f, 1f, 0.5f);
        wakeVignette.color = new Color(0f, 0f, 0f, 1f);

        // Reveal the game world behind the closed eyelids.
        black.color = new Color(0f, 0f, 0f, 0f);

        yield return Lid(0.55f, 0.7f);
        yield return Lid(1.00f, 0.35f);
        yield return Wait(0.25f);
        yield return Lid(0.30f, 0.9f);
        yield return Lid(0.85f, 0.30f);
        yield return Wait(0.2f);
        yield return Lid(0.00f, 1.4f);

        yield return Fade(a =>
        {
            haze.color = new Color(0.9f, 0.95f, 1f, 0.1f * (1f - a));
            wakeVignette.color = new Color(0f, 0f, 0f, 1f - a);
        }, 1.2f);
    }

    private IEnumerator Lid(float target, float duration)
    {
        float from = lidClosed;
        yield return Fade(a =>
        {
            SetLids(Mathf.Lerp(from, target, a));
            // Hazier and darker at the edges while the eyes are mostly shut.
            haze.color = new Color(0.9f, 0.95f, 1f, 0.1f + 0.4f * lidClosed);
            wakeVignette.color = new Color(0f, 0f, 0f, 0.4f + 0.6f * lidClosed);
        }, duration);
    }

    private void SetLids(float closed)
    {
        lidClosed = closed;
        bool show = closed > 0.002f;

        lidTop.gameObject.SetActive(show);
        lidBottom.gameObject.SetActive(show);

        lidTop.anchorMin = new Vector2(0f, Mathf.Lerp(1f, 0.5f, closed));
        lidTop.anchorMax = new Vector2(1f, 1f);
        lidBottom.anchorMin = new Vector2(0f, 0f);
        lidBottom.anchorMax = new Vector2(1f, Mathf.Lerp(0f, 0.5f, closed));
    }

    // ---------- Ending ----------

    private IEnumerator EndingRoutine(Action done)
    {
        BeginRun();
        black.color = new Color(0f, 0f, 0f, 0f);

        // Fade the world out first.
        yield return Fade(a => black.color = new Color(0f, 0f, 0f, a), 1f);

        // The message comes first, on black, then the rescue plays.
        yield return Wait(0.4f);
        yield return TitleCard(endingTitle, endingSubtitle);
        yield return Wait(0.4f);

        if (endingClip != null)
        {
            yield return PlayVideo(endingClip, endingSubtitles);
            yield return Fade(a => videoGroup.alpha = 1f - a, 0.8f);
            HideVideoLayers();
            yield return Wait(0.5f);
        }

        if (done != null)
            done();

        // Let the result screen appear underneath before the black layer goes.
        yield return null;
        EndRun();
    }

    // ---------- Video ----------

    private IEnumerator PlayVideo(VideoClip clip, List<Subtitle> cues)
    {
        if (videoTexture != null)
            videoTexture.Release();

        videoTexture = new RenderTexture((int)clip.width, (int)clip.height, 0);
        videoImage.texture = videoTexture;
        fitter.aspectRatio = (float)clip.width / (float)clip.height;

        player.clip = clip;
        player.targetTexture = videoTexture;
        player.isLooping = false;
        player.audioOutputMode = VideoAudioOutputMode.AudioSource;
        player.controlledAudioTrackCount = 1;
        player.EnableAudioTrack(0, true);
        player.SetTargetAudioSource(0, audioSource);
        audioSource.volume = PlayerPrefs.GetFloat("MasterVolume", 0.8f);

        videoFinished = false;
        videoFailed = false;
        videoProgress = 0f;
        player.loopPointReached += OnVideoEnd;
        player.errorReceived += OnVideoError;

        player.Prepare();

        float waited = 0f;

        while (!player.isPrepared && !videoFailed && waited < 10f)
        {
            waited += Time.unscaledDeltaTime;
            yield return null;
        }

        if (player.isPrepared && !videoFailed)
        {
            player.Play();

            // Wait for the first real frame so a blank texture never shows.
            while (player.frame < 1 && !videoFailed && !skipAll)
                yield return null;

            videoGroup.alpha = 0f;
            filmGroup.alpha = 1f;
            StopFilmRoutines();
            filmRoutine = StartCoroutine(FilmLoop());
            barsRoutine = StartCoroutine(SlideBars(0f, 1f, 0.9f));
            yield return Fade(a => videoGroup.alpha = a, 0.5f);

            double length = clip.length;

            while (!videoFinished && !videoFailed && !skipAll)
            {
                float time = (float)player.time;
                videoProgress = length > 0.01 ? Mathf.Clamp01((float)(time / length)) : 0f;
                ShowSubtitle(cues, time);
                yield return null;
            }

            player.Stop();
        }
        else
        {
            Debug.LogWarning("CinematicPlayer: the video could not be played, skipping it.");
        }

        player.loopPointReached -= OnVideoEnd;
        player.errorReceived -= OnVideoError;
        subtitleText.text = "";
    }

    private void OnVideoEnd(VideoPlayer source)
    {
        videoFinished = true;
    }

    private void OnVideoError(VideoPlayer source, string message)
    {
        Debug.LogWarning("CinematicPlayer video error: " + message);
        videoFailed = true;
    }

    private void ShowSubtitle(List<Subtitle> cues, float time)
    {
        string line = "";

        foreach (Subtitle cue in cues)
        {
            if (time >= cue.time && time < cue.time + cue.duration)
            {
                line = cue.text;
                break;
            }
        }

        if (subtitleText.text != line)
            subtitleText.text = line;
    }

    private void HideVideoLayers()
    {
        // Only stop the film effects. Stopping every coroutine would also kill the intro/ending routine itself.
        StopFilmRoutines();

        videoGroup.alpha = 0f;
        filmGroup.alpha = 0f;
        SetBars(0f);
        subtitleText.text = "";
    }

    private void StopFilmRoutines()
    {
        if (filmRoutine != null) StopCoroutine(filmRoutine);
        if (barsRoutine != null) StopCoroutine(barsRoutine);
        filmRoutine = null;
        barsRoutine = null;
    }

    private IEnumerator SlideBars(float from, float to, float duration)
    {
        yield return Fade(a => SetBars(Mathf.Lerp(from, to, a)), duration);
    }

    private void SetBars(float amount)
    {
        float height = letterbox * amount;
        barTop.anchorMin = new Vector2(0f, 1f - height);
        barBottom.anchorMax = new Vector2(1f, height);
    }

    // ---------- Title card ----------

    private IEnumerator TitleCard(string big, string small)
    {
        titleText.text = big;
        subText.text = "";
        titleGroup.alpha = 0f;

        yield return Fade(a => titleGroup.alpha = a, 1.2f);

        // Typewriter.
        for (int i = 1; i <= small.Length; i++)
        {
            if (skipAll)
            {
                subText.text = small;
                break;
            }

            subText.text = small.Substring(0, i);
            yield return Wait(1f / 35f);
        }

        yield return Wait(2.2f);
        yield return Fade(a => titleGroup.alpha = 1f - a, 1f);
    }

    // ---------- Helpers ----------

    private IEnumerator Wait(float seconds)
    {
        float t = 0f;

        while (t < seconds && !skipAll)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    // Runs apply(0..1) over the time. Jumps to 1 if the player skips.
    private IEnumerator Fade(Action<float> apply, float duration)
    {
        float t = 0f;

        while (t < duration)
        {
            if (skipAll) break;

            t += Time.unscaledDeltaTime;
            apply(Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / duration)));
            yield return null;
        }

        apply(1f);
    }

    private void BeginRun()
    {
        Build();
        IsRunning = true;
        skipAll = false;
        skipHeld = 0f;
        runTime = 0f;
        lidClosed = 1f;
        seed = UnityEngine.Random.value * 100f;

        overlay.gameObject.SetActive(true);

        videoGroup.alpha = 0f;
        filmGroup.alpha = 0f;
        titleGroup.alpha = 0f;
        flash.color = new Color(1f, 1f, 1f, 0f);
        haze.color = new Color(1f, 1f, 1f, 0f);
        wakeVignette.color = new Color(0f, 0f, 0f, 0f);
        subtitleText.text = "";
        SetBars(0f);
        lidTop.gameObject.SetActive(false);
        lidBottom.gameObject.SetActive(false);
    }

    private void EndRun()
    {
        StopAllCoroutines();
        IsRunning = false;
        overlay.gameObject.SetActive(false);

        if (player != null) player.Stop();
        if (videoTexture != null) videoTexture.Release();
    }

    // ---------- Building the overlay ----------

    private void Build()
    {
        if (built) return;
        built = true;

        vignetteSprite = MakeVignette();
        gradientSprite = MakeGradient();
        noiseTexture = MakeNoise();

        GameObject canvasObject = new GameObject("CinematicCanvas");
        canvasObject.transform.SetParent(transform, false);

        overlay = canvasObject.AddComponent<Canvas>();
        overlay.renderMode = RenderMode.ScreenSpaceOverlay;
        overlay.sortingOrder = 500;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Transform root = canvasObject.transform;

        // 1. Black base.
        black = NewImage("Black", root, Color.black, null);

        // 2. Video, cropped to fill the screen.
        RectTransform holder = NewRect("VideoHolder", root);
        Stretch(holder);
        videoGroup = holder.gameObject.AddComponent<CanvasGroup>();
        videoGroup.blocksRaycasts = false;
        videoGroup.interactable = false;

        RectTransform videoRect = NewRect("Video", holder);
        videoRect.anchorMin = videoRect.anchorMax = videoRect.pivot = new Vector2(0.5f, 0.5f);
        videoImage = videoRect.gameObject.AddComponent<RawImage>();
        videoImage.raycastTarget = false;
        fitter = videoRect.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fitter.aspectRatio = 16f / 9f;

        // 3. Film look: tint, grain, scratches, vignette, flicker.
        RectTransform film = NewRect("Film", root);
        Stretch(film);
        filmGroup = film.gameObject.AddComponent<CanvasGroup>();
        filmGroup.blocksRaycasts = false;
        filmGroup.interactable = false;

        NewImage("Grade", film, gradeTint, null);

        grainImage = NewRect("Grain", film).gameObject.AddComponent<RawImage>();
        Stretch(grainImage.rectTransform);
        grainImage.texture = noiseTexture;
        grainImage.color = new Color(1f, 1f, 1f, grain);
        grainImage.raycastTarget = false;

        scratchA = NewImage("ScratchA", film, new Color(1f, 1f, 1f, 0.15f), null);
        scratchB = NewImage("ScratchB", film, new Color(1f, 1f, 1f, 0.15f), null);
        foreach (Image scratch in new[] { scratchA, scratchB })
        {
            scratch.rectTransform.sizeDelta = new Vector2(2f, 0f);
            scratch.rectTransform.offsetMin = new Vector2(-1f, 0f);
            scratch.rectTransform.offsetMax = new Vector2(1f, 0f);
        }

        NewImage("Vignette", film, new Color(0f, 0f, 0f, vignette), vignetteSprite);
        flickerImage = NewImage("Flicker", film, new Color(0f, 0f, 0f, 0f), null);

        // 4. Letterbox bars (the subtitle lives in the bottom bar).
        barTop = NewImage("BarTop", root, Color.black, null).rectTransform;
        barTop.anchorMin = new Vector2(0f, 1f);
        barTop.anchorMax = new Vector2(1f, 1f);
        barTop.offsetMin = barTop.offsetMax = Vector2.zero;

        barBottom = NewImage("BarBottom", root, Color.black, null).rectTransform;
        barBottom.anchorMin = new Vector2(0f, 0f);
        barBottom.anchorMax = new Vector2(1f, 0f);
        barBottom.offsetMin = barBottom.offsetMax = Vector2.zero;

        RectTransform subRect = NewRect("Subtitle", root);
        subRect.anchorMin = new Vector2(0.1f, 0f);
        subRect.anchorMax = new Vector2(0.9f, letterbox);
        subRect.offsetMin = subRect.offsetMax = Vector2.zero;
        subtitleText = subRect.gameObject.AddComponent<TextMeshProUGUI>();
        subtitleText.fontSize = 30f;
        subtitleText.alignment = TextAlignmentOptions.Center;
        subtitleText.color = new Color(0.92f, 0.96f, 1f, 1f);
        subtitleText.raycastTarget = false;

        // 5. White flash for the crash.
        flash = NewImage("Flash", root, new Color(1f, 1f, 1f, 0f), null);

        // 6. Title card.
        RectTransform titleRect = NewRect("TitleCard", root);
        Stretch(titleRect);
        titleGroup = titleRect.gameObject.AddComponent<CanvasGroup>();
        titleGroup.blocksRaycasts = false;
        titleGroup.interactable = false;

        titleText = NewText("Title", titleRect, 110f, new Vector2(0.5f, 0.56f), new Vector2(1400f, 160f));
        titleText.color = Color.white;
        subText = NewText("Sub", titleRect, 40f, new Vector2(0.5f, 0.44f), new Vector2(1400f, 80f));
        subText.color = new Color(0.8f, 0.9f, 1f, 0.95f);

        // 7. Wake-up: haze, dark edges, eyelids.
        haze = NewImage("Haze", root, new Color(1f, 1f, 1f, 0f), null);
        wakeVignette = NewImage("WakeVignette", root, new Color(0f, 0f, 0f, 0f), vignetteSprite);

        lidTop = MakeLid("LidTop", root, true);
        lidBottom = MakeLid("LidBottom", root, false);

        // 8. Skip hint.
        RectTransform hintRect = NewRect("SkipHint", root);
        hintRect.anchorMin = hintRect.anchorMax = new Vector2(1f, 0f);
        hintRect.pivot = new Vector2(1f, 0f);
        hintRect.anchoredPosition = new Vector2(-30f, 20f);
        hintRect.sizeDelta = new Vector2(420f, 40f);
        skipHint = hintRect.gameObject.AddComponent<TextMeshProUGUI>();
        skipHint.text = "Hold SPACE to skip";
        skipHint.fontSize = 22f;
        skipHint.alignment = TextAlignmentOptions.Right;
        skipHint.color = new Color(1f, 1f, 1f, 0f);
        skipHint.raycastTarget = false;

        // Video and its sound.
        player = gameObject.AddComponent<VideoPlayer>();
        player.playOnAwake = false;
        player.renderMode = VideoRenderMode.RenderTexture;
        player.waitForFirstFrame = true;
        player.skipOnDrop = true;

        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
    }

    private RectTransform MakeLid(string name, Transform parent, bool top)
    {
        Image lid = NewImage(name, parent, Color.black, null);
        RectTransform rect = lid.rectTransform;

        // Soft edge hanging from the inner side of the lid.
        Image edge = NewImage("Soft", rect, Color.black, gradientSprite);
        RectTransform edgeRect = edge.rectTransform;
        edgeRect.anchorMin = new Vector2(0f, top ? 0f : 1f);
        edgeRect.anchorMax = new Vector2(1f, top ? 0f : 1f);
        edgeRect.pivot = new Vector2(0.5f, top ? 1f : 0f);
        edgeRect.sizeDelta = new Vector2(0f, 170f);
        edgeRect.anchoredPosition = Vector2.zero;
        edgeRect.localScale = new Vector3(1f, top ? 1f : -1f, 1f);

        return rect;
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    private static Image NewImage(string name, Transform parent, Color color, Sprite sprite)
    {
        RectTransform rect = NewRect(name, parent);
        Stretch(rect);

        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static TMP_Text NewText(string name, Transform parent, float size, Vector2 anchor, Vector2 dimensions)
    {
        RectTransform rect = NewRect(name, parent);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = dimensions;
        rect.anchoredPosition = Vector2.zero;

        TMP_Text text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.fontSize = size;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return text;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static Sprite MakeVignette()
    {
        int size = 256;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color[] pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f) / size * 2f - 1f;
                float ny = (y + 0.5f) / size * 2f - 1f;
                float d = Mathf.Sqrt(nx * nx + ny * ny) / 1.414f;
                float t = Mathf.Clamp01((d - 0.35f) / 0.65f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, t * t * (3f - 2f * t));
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    // Black at the top fading to nothing at the bottom.
    private static Sprite MakeGradient()
    {
        int height = 128;
        Texture2D tex = new Texture2D(4, height, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color[] pixels = new Color[4 * height];

        for (int y = 0; y < height; y++)
        {
            float a = Mathf.Clamp01((float)y / (height - 1));
            a = a * a;

            for (int x = 0; x < 4; x++)
                pixels[y * 4 + x] = new Color(1f, 1f, 1f, a);
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0f, 0f, 4f, height), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Texture2D MakeNoise()
    {
        int size = 256;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Point;
        Color[] pixels = new Color[size * size];

        for (int i = 0; i < pixels.Length; i++)
        {
            float v = UnityEngine.Random.value;
            pixels[i] = new Color(v, v, v, 1f);
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }
}
