using UnityEngine;
using TMPro;
using UnityEngine.XR.Interaction.Toolkit;

public class VRDescriptionDisplay : MonoBehaviour
{
    [Header("Configuración de Descripción")]
    [TextArea(2, 4)]
    public string description = "Descripción de la pieza";
    public float descriptionDuration = 3f;

    [Header("Referencias VR")]
    public Transform playerHead; // Cámara principal del jugador
    public GameObject descriptionPrefab; // Prefab del Canvas VR
    public float uiDistance = 1.5f; // Distancia del UI al jugador
    public float uiHeightOffset = 0.2f; // Altura sobre la línea de visión

    [Header("Configuración Visual")]
    public float fadeInSpeed = 5f;
    public float fadeOutSpeed = 3f;
    public float minViewAngle = 30f; // Ángulo mínimo para mostrar
    [Header("Color del Texto")]
    public Color textColor = Color.white;


    // Componentes internos
    private Canvas descriptionCanvas;
    private TextMeshProUGUI descriptionText;
    private CanvasGroup canvasGroup;
    private XRGrabInteractable grabInteractable;

    // Estado
    private bool isBeingViewed = false;
    private float viewTimer = 0f;
    private float currentAlpha = 0f;
    private GameObject currentUIInstance;

    void Start()
    {
        // Obtener referencia al grab interactable
        grabInteractable = GetComponent<XRGrabInteractable>();

        // Buscar cabeza del jugador si no está asignada
        if (playerHead == null)
        {
            Camera mainCamera = Camera.main;
            if (mainCamera != null)
            {
                playerHead = mainCamera.transform;
            }
        }

        // Crear prefab si no existe
        if (descriptionPrefab == null)
        {
            CreateDefaultVRPrefab();
        }

        // Suscribir eventos de XR
        if (grabInteractable != null)
        {
            grabInteractable.hoverEntered.AddListener(OnXRHoverEnter);
            grabInteractable.hoverExited.AddListener(OnXRHoverExit);
        }
    }

    void CreateDefaultVRPrefab()
    {
        // Crear GameObject para el prefab
        GameObject prefab = new GameObject("VRDescriptionPrefab");

        // Canvas
        Canvas canvas = prefab.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = Camera.main;

        // Canvas Group para fade
        CanvasGroup cg = prefab.AddComponent<CanvasGroup>();
        cg.alpha = 0;

        // Panel de fondo
        GameObject panel = new GameObject("Background");
        panel.transform.SetParent(prefab.transform);
        panel.transform.localPosition = new Vector3(0, 0, 0);
        panel.transform.localScale = new Vector3(0.002f, 0.002f, 0.002f);

        RectTransform panelRT = panel.AddComponent<RectTransform>();
        panelRT.sizeDelta = new Vector2(600, 150);

        // Fondo con shader para VR
        CanvasRenderer panelCR = panel.AddComponent<CanvasRenderer>();
        UnityEngine.UI.Image bgImage = panel.AddComponent<UnityEngine.UI.Image>();
        bgImage.color = new Color(0.3f, 0.3f, 0.3f, 0.90f);
        bgImage.material = new Material(Shader.Find("UI/Default"));

        // Texto
        GameObject textObj = new GameObject("DescriptionText");
        textObj.transform.SetParent(panel.transform);
        textObj.transform.localPosition = Vector3.zero;

        TextMeshProUGUI text = textObj.AddComponent<TextMeshProUGUI>();
        text.text = description;
        text.fontSize = 20;
        text.color = textColor;
        text.alignment = TextAlignmentOptions.Center;
        text.enableWordWrapping = true;
        text.overflowMode = TextOverflowModes.Overflow;

        RectTransform textRT = textObj.GetComponent<RectTransform>();
        textRT.anchorMin = Vector2.zero;
        textRT.anchorMax = Vector3.one;
        textRT.offsetMin = new Vector2(20, 20);
        textRT.offsetMax = new Vector2(-20, -20);

        descriptionPrefab = prefab;
        descriptionPrefab.SetActive(false);
    }

    void Update()
    {
        // Manejar timer de visualización
        if (isBeingViewed)
        {
            viewTimer += Time.deltaTime;

            // Mostrar UI después de un breve momento
            if (viewTimer > 0.3f && currentUIInstance == null)
            {
                ShowVRDescription();
            }
        }
        else if (currentUIInstance != null)
        {
            viewTimer = Mathf.Max(0, viewTimer - Time.deltaTime);

            // Ocultar UI cuando el timer llegue a 0
            if (viewTimer <= 0)
            {
                HideVRDescription();
            }
        }

        // Actualizar fade
        UpdateUIFade();

        // Posicionar UI en VR
        if (currentUIInstance != null && playerHead != null)
        {
            PositionUIForVR();
        }
    }

    void ShowVRDescription()
    {
        if (descriptionPrefab == null || playerHead == null) return;

        // Instanciar UI si no existe
        if (currentUIInstance == null)
        {
            currentUIInstance = Instantiate(descriptionPrefab);
            descriptionCanvas = currentUIInstance.GetComponent<Canvas>();
            canvasGroup = currentUIInstance.GetComponent<CanvasGroup>();

            // Buscar el texto en los hijos
            TextMeshProUGUI[] texts = currentUIInstance.GetComponentsInChildren<TextMeshProUGUI>(true);
            if (texts.Length > 0)
            {
                descriptionText = texts[0];
                descriptionText.text = description;
            }

            currentUIInstance.SetActive(true);
        }

        // Posicionar inicialmente
        PositionUIForVR();

        // Configurar fade
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0;
        }
    }

    void HideVRDescription()
    {
        if (currentUIInstance != null)
        {
            Destroy(currentUIInstance);
            currentUIInstance = null;
            descriptionCanvas = null;
            descriptionText = null;
            canvasGroup = null;
        }
    }

    void PositionUIForVR()
    {
        if (currentUIInstance == null || playerHead == null) return;

        // Calcular posición frente al jugador
        Vector3 headPosition = playerHead.position;
        Vector3 headForward = playerHead.forward;

        // Ignorar componente Y para rotación horizontal
        Vector3 horizontalForward = new Vector3(headForward.x, 0, headForward.z).normalized;

        // Posición: frente al jugador a cierta distancia
        Vector3 targetPosition = headPosition + (horizontalForward * uiDistance);
        targetPosition.y = headPosition.y + uiHeightOffset;

        // Suavizar movimiento
        currentUIInstance.transform.position = Vector3.Lerp(
            currentUIInstance.transform.position,
            targetPosition,
            Time.deltaTime * 5f
        );

        // Rotar para mirar al jugador
        Vector3 directionToPlayer = headPosition - currentUIInstance.transform.position;
        directionToPlayer.y = 0; // Mantener horizontal
        Quaternion targetRotation = Quaternion.LookRotation(-directionToPlayer);

        currentUIInstance.transform.rotation = Quaternion.Slerp(
            currentUIInstance.transform.rotation,
            targetRotation,
            Time.deltaTime * 5f
        );

        // Ajustar escala según distancia
        float distanceToPlayer = Vector3.Distance(currentUIInstance.transform.position, headPosition);
        float scaleFactor = Mathf.Clamp(distanceToPlayer * 0.002f, 0.0015f, 0.003f);
        currentUIInstance.transform.localScale = new Vector3(scaleFactor, scaleFactor, scaleFactor);
    }

    void UpdateUIFade()
    {
        if (canvasGroup == null) return;

        float targetAlpha = (isBeingViewed && viewTimer > 0.3f) ? 1f : 0f;
        float fadeSpeed = targetAlpha > currentAlpha ? fadeInSpeed : fadeOutSpeed;

        currentAlpha = Mathf.Lerp(currentAlpha, targetAlpha, Time.deltaTime * fadeSpeed);
        canvasGroup.alpha = currentAlpha;
    }

    void OnXRHoverEnter(HoverEnterEventArgs args)
    {
        if (args.interactorObject is XRRayInteractor rayInteractor)
        {
            isBeingViewed = true;
            viewTimer = 0f;

            // Feedback háptico opcional
            // rayInteractor.GetComponent<XRController>()?.SendHapticImpulse(0.1f, 0.1f);
        }
    }

    void OnXRHoverExit(HoverExitEventArgs args)
    {
        if (args.interactorObject is XRRayInteractor)
        {
            isBeingViewed = false;
        }
    }

    // Método para actualizar descripción dinámicamente
    public void UpdateDescription(string newDescription)
    {
        description = newDescription;

        if (descriptionText != null)
        {
            descriptionText.text = newDescription;
        }
    }

    void OnDestroy()
    {
        // Limpiar eventos
        if (grabInteractable != null)
        {
            grabInteractable.hoverEntered.RemoveListener(OnXRHoverEnter);
            grabInteractable.hoverExited.RemoveListener(OnXRHoverExit);
        }

        // Limpiar UI
        HideVRDescription();
    }

    // Para debug desde el editor
    [ContextMenu("Test Show Description")]
    public void TestShowDescription()
    {
        isBeingViewed = true;
        viewTimer = 0.5f;
    }

    [ContextMenu("Test Hide Description")]
    public void TestHideDescription()
    {
        isBeingViewed = false;
    }
}