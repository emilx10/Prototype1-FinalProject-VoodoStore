using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Drives the main menu: intro fade, ambient motion (title float, play-button glow, fireflies),
/// menu music, and the Play transition into the game scene.
/// The visual hierarchy is built by MainMenuSceneBuilder (Tools > Voodoo Store > Build Main Menu Scene).
/// </summary>
public sealed class MainMenuController : MonoBehaviour
{
    [Header("Flow")]
    [SerializeField] private string gameSceneName = "PrototypeScene";
    [SerializeField] private Button playButton;
    [SerializeField] private CanvasGroup fadeOverlay;
    [SerializeField] private float introFadeDuration = 0.9f;
    [SerializeField] private float exitFadeDuration = 1.1f;

    [Header("Audio")]
    [Tooltip("Spawned only for the menu so hover/click SFX and music work; destroyed before the game scene loads.")]
    [SerializeField] private GameObject audioManagerPrefab;

    [Header("Ambient Motion")]
    [SerializeField] private RectTransform title;
    [SerializeField] private float titleBobAmount = 8f;
    [SerializeField] private float titleBobSpeed = 0.8f;
    [SerializeField] private Graphic playGlow;
    [SerializeField] private float glowPulseSpeed = 1.6f;
    [SerializeField] private RectTransform fireflyLayer;
    [SerializeField] private int fireflyCount = 26;
    [SerializeField] private Color fireflyColor = new Color(0.55f, 0.95f, 0.55f, 1f);

    private readonly List<Firefly> fireflies = new List<Firefly>();
    private Vector2 titleBasePosition;
    private Vector3 glowBaseScale;
    private GameObject menuAudioManager;
    private bool isLeaving;

    private struct Firefly
    {
        public RectTransform Rect;
        public Image Image;
        public Vector2 Origin;
        public Vector2 Drift;
        public float Phase;
        public float Speed;
        public float Size;
    }

    private void Awake()
    {
        if (fadeOverlay != null)
        {
            fadeOverlay.alpha = 1f;
            fadeOverlay.blocksRaycasts = true;
        }
    }

    private void Start()
    {
        if (title != null)
            titleBasePosition = title.anchoredPosition;
        if (playGlow != null)
            glowBaseScale = playGlow.rectTransform.localScale;

        if (playButton != null)
        {
            playButton.onClick.AddListener(OnPlayPressed);
            // Keyboard / gamepad: Enter, Space or South button submits the selected Play button.
            EventSystem.current?.SetSelectedGameObject(playButton.gameObject);
        }

        SetupAudio();
        SpawnFireflies();
        StartCoroutine(Fade(1f, 0f, introFadeDuration, false));
    }

    private void OnDestroy()
    {
        if (playButton != null)
            playButton.onClick.RemoveListener(OnPlayPressed);
    }

    private void Update()
    {
        float t = Time.unscaledTime;

        if (title != null)
            title.anchoredPosition = titleBasePosition + new Vector2(0f, Mathf.Sin(t * titleBobSpeed) * titleBobAmount);

        if (playGlow != null)
        {
            float pulse = (Mathf.Sin(t * glowPulseSpeed) + 1f) * 0.5f;
            Color c = playGlow.color;
            c.a = Mathf.Lerp(0.35f, 0.8f, pulse);
            playGlow.color = c;
            playGlow.rectTransform.localScale = glowBaseScale * Mathf.Lerp(0.96f, 1.06f, pulse);
        }

        AnimateFireflies(t);

        // Keep a selection so keyboard players never lose focus after a mouse click on empty space.
        if (!isLeaving && playButton != null && EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null)
            EventSystem.current.SetSelectedGameObject(playButton.gameObject);
    }

    public void OnPlayPressed()
    {
        if (isLeaving)
            return;

        isLeaving = true;
        playButton.interactable = false;
        StartCoroutine(LeaveToGame());
    }

    private IEnumerator LeaveToGame()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.FadeOutMusic(exitFadeDuration);

        yield return Fade(0f, 1f, exitFadeDuration, true);

        // The game scene owns its fully configured AudioManager; drop the menu copy so it takes over.
        if (menuAudioManager != null)
            Destroy(menuAudioManager);

        yield return null;
        SceneManager.LoadScene(gameSceneName);
    }

    private IEnumerator Fade(float from, float to, float duration, bool blockInput)
    {
        if (fadeOverlay == null)
            yield break;

        fadeOverlay.blocksRaycasts = true;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(elapsed / duration);
            fadeOverlay.alpha = Mathf.Lerp(from, to, k * k * (3f - 2f * k));
            yield return null;
        }

        fadeOverlay.alpha = to;
        fadeOverlay.blocksRaycasts = blockInput;
    }

    private void SetupAudio()
    {
        if (AudioManager.Instance == null && audioManagerPrefab != null)
        {
            menuAudioManager = Instantiate(audioManagerPrefab);
            menuAudioManager.name = "AudioManager (Menu)";
        }

        AudioManager.Instance?.PlayOpeningMusic();
    }

    private void SpawnFireflies()
    {
        if (fireflyLayer == null || fireflyCount <= 0)
            return;

        Sprite glow = CreateGlowSprite();
        Rect area = fireflyLayer.rect;

        for (int i = 0; i < fireflyCount; i++)
        {
            GameObject go = new GameObject("Firefly", typeof(RectTransform));
            go.transform.SetParent(fireflyLayer, false);

            Image image = go.AddComponent<Image>();
            image.sprite = glow;
            image.raycastTarget = false;
            image.color = fireflyColor;

            Firefly fly = new Firefly
            {
                Rect = image.rectTransform,
                Image = image,
                Origin = new Vector2(Random.Range(area.xMin, area.xMax), Random.Range(area.yMin, area.yMax * 0.6f)),
                Drift = new Vector2(Random.Range(30f, 90f), Random.Range(20f, 70f)),
                Phase = Random.Range(0f, 100f),
                Speed = Random.Range(0.15f, 0.45f),
                Size = Random.Range(10f, 26f),
            };
            fly.Rect.sizeDelta = Vector2.one * fly.Size;
            fireflies.Add(fly);
        }
    }

    private void AnimateFireflies(float t)
    {
        for (int i = 0; i < fireflies.Count; i++)
        {
            Firefly f = fireflies[i];
            float p = t * f.Speed + f.Phase;
            f.Rect.anchoredPosition = f.Origin + new Vector2(Mathf.Sin(p * 1.3f) * f.Drift.x, Mathf.Sin(p * 0.9f + 1.7f) * f.Drift.y);

            float flicker = Mathf.Clamp01(0.5f + 0.5f * Mathf.Sin(p * 4.2f) * Mathf.Sin(p * 1.9f + 0.5f));
            Color c = fireflyColor;
            c.a = Mathf.Lerp(0.05f, 0.9f, flicker);
            f.Image.color = c;
        }
    }

    private static Sprite CreateGlowSprite()
    {
        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Firefly Glow", wrapMode = TextureWrapMode.Clamp };
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half)) / half;
                float core = Mathf.Clamp01(1f - d * 3.2f);
                float halo = Mathf.Pow(Mathf.Clamp01(1f - d), 2.4f) * 0.55f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(core + halo)));
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }
}
