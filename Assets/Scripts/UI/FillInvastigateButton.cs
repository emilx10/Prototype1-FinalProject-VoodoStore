using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class FillInvestigateButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    public Image fillImage;
    public Image outLineImage;
    public Button button;

    [HideInInspector] public string itemName; // assigned by GameManager
    public float holdTime = 1f;

    [Header("Magnifier icon (replaces the circle outline)")]
    [Tooltip("Leave empty to load Resources/UI/InvestigateMagnifier automatically.")]
    public Sprite magnifierSprite;
    public bool useMagnifierIcon = true;
    [Tooltip("How far (in UI pixels) the magnifier circles while searching.")]
    public float searchRadius = 6f;
    [Tooltip("Full circles per second while holding.")]
    public float searchSpeed = 1.5f;
    [Tooltip("How much the magnifier tilts back and forth (degrees).")]
    public float searchTilt = 10f;
    [Tooltip("How quickly the magnifier eases in/out of the search motion.")]
    public float searchBlendSpeed = 8f;

    private RectTransform magnifierRect;
    private Vector2 magnifierBasePos;
    private Quaternion magnifierBaseRot;
    private float searchPhase = 0f;
    private float searchBlend = 0f;

    private float timer = 0f;
    private bool isHolding = false;

    private ObjectiveManager objectiveManager;
    private GameManager gameManager;

    private void Start()
    {
        if (fillImage == null)
            fillImage = GetComponent<Image>();

        if (button == null)
            button = GetComponent<Button>();
        if(outLineImage == null)
            outLineImage = GetComponent<Image>();

        if (fillImage != null)
            fillImage.fillAmount = 0f;

        SetupMagnifier();

        objectiveManager = FindObjectOfType<ObjectiveManager>();
        gameManager = FindObjectOfType<GameManager>();

        UpdateButtonState();
    }

    private void Update()
    {
        AnimateMagnifier();

        if (objectiveManager == null)
            return;

        UpdateButtonState();

        if (isHolding)
        {
            timer += Time.deltaTime;
            if (fillImage != null)
                fillImage.fillAmount = timer / holdTime;

            if (timer >= holdTime)
            {
                isHolding = false;
                if (fillImage != null)
                    fillImage.fillAmount = 1f;

                TryInvestigate();
            }
        }
    }

    void UpdateButtonState()
    {
        if (button == null || objectiveManager == null)
            return;

        bool canUse =
            objectiveManager.CanInvestigateToday() &&
            objectiveManager.CanAffordInvestigation();
        if (!canUse)
        {
            if (outLineImage != null)
            {
                Color c = outLineImage.color;
                c.a = 0.5f;
                outLineImage.color = c;
            }
        }
        else if (outLineImage != null)
        {
            Color c = outLineImage.color;
            c.a = 1f;
            outLineImage.color = c;
        }

        button.interactable = canUse;
    }

    void TryInvestigate()
    {
        if (!objectiveManager.CanInvestigateToday())
            return;

        if (!objectiveManager.CanAffordInvestigation())
            return;

        bool success = objectiveManager.InvestigateItem(itemName);

        if (success && gameManager != null)
        {
            gameManager.PopulateInventoryPanel();
            FamilyMarketUI.RefreshIfVisible();
        }

        ResetFill();
        UpdateButtonState();
    }

    void SetupMagnifier()
    {
        if (!useMagnifierIcon || outLineImage == null)
            return;

        // Only swap a separate child icon, never the button's own (fill) image.
        if (outLineImage == fillImage || outLineImage.transform == transform)
            return;

        if (magnifierSprite == null)
            magnifierSprite = Resources.Load<Sprite>("UI/InvestigateMagnifier");
        if (magnifierSprite == null)
            return;

        outLineImage.sprite = magnifierSprite;
        outLineImage.type = Image.Type.Simple;
        outLineImage.preserveAspect = true;

        magnifierRect = outLineImage.rectTransform;
        magnifierBasePos = magnifierRect.anchoredPosition;
        magnifierBaseRot = magnifierRect.localRotation;
    }

    void AnimateMagnifier()
    {
        if (magnifierRect == null)
            return;

        float target = isHolding ? 1f : 0f;
        searchBlend = Mathf.MoveTowards(searchBlend, target, searchBlendSpeed * Time.deltaTime);

        if (isHolding)
            searchPhase += searchSpeed * Mathf.PI * 2f * Time.deltaTime;

        // Small circular "scanning" path, plus a gentle tilt.
        Vector2 offset = new Vector2(Mathf.Cos(searchPhase), Mathf.Sin(searchPhase)) * searchRadius;
        float tilt = Mathf.Sin(searchPhase * 2f) * searchTilt;

        magnifierRect.anchoredPosition = magnifierBasePos + offset * searchBlend;
        magnifierRect.localRotation = magnifierBaseRot * Quaternion.Euler(0f, 0f, tilt * searchBlend);

        if (searchBlend <= 0f)
            searchPhase = 0f;
    }

    void ResetFill()
    {
        timer = 0f;
        if (fillImage != null)
            fillImage.fillAmount = 0f;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (button == null || !button.interactable)
            return;

        isHolding = true;
        timer = 0f;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        isHolding = false;
        ResetFill();
    }
}
