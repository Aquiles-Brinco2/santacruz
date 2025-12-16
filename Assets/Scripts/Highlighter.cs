using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

public class VRPieceHighlighter : MonoBehaviour
{
    [Header("Resaltado Visual")]
    public Material highlightMaterial;
    public Color highlightColor = Color.yellow;
    public float highlightIntensity = 1.5f;

    [Header("Configuración")]
    public float highlightFadeSpeed = 5f;

    // Referencias
    private MeshRenderer meshRenderer;
    private Material[] originalMaterials;
    private Material[] highlightMaterials;
    private XRGrabInteractable grabInteractable;

    // Estado
    private bool isHighlighted = false;
    private float currentHighlight = 0f;

    void Start()
    {
        meshRenderer = GetComponent<MeshRenderer>();
        grabInteractable = GetComponent<XRGrabInteractable>();

        if (meshRenderer != null)
        {
            // Guardar materiales originales
            originalMaterials = meshRenderer.materials;

            // Crear materiales de resaltado
            highlightMaterials = new Material[originalMaterials.Length];
            for (int i = 0; i < originalMaterials.Length; i++)
            {
                if (highlightMaterial != null)
                {
                    highlightMaterials[i] = new Material(highlightMaterial);
                    highlightMaterials[i].color = originalMaterials[i].color * highlightColor * highlightIntensity;
                }
                else
                {
                    // Material simple si no hay uno asignado
                    highlightMaterials[i] = new Material(Shader.Find("Standard"));
                    highlightMaterials[i].color = originalMaterials[i].color * highlightColor * highlightIntensity;
                    highlightMaterials[i].EnableKeyword("_EMISSION");
                }
            }
        }

        // Suscribir eventos XR
        if (grabInteractable != null)
        {
            grabInteractable.hoverEntered.AddListener(OnHoverEnter);
            grabInteractable.hoverExited.AddListener(OnHoverExit);
        }
    }

    void Update()
    {
        // Actualizar fade del resaltado
        if (currentHighlight != (isHighlighted ? 1f : 0f))
        {
            currentHighlight = Mathf.Lerp(
                currentHighlight,
                isHighlighted ? 1f : 0f,
                Time.deltaTime * highlightFadeSpeed
            );

            UpdateHighlightMaterials();
        }
    }

    void UpdateHighlightMaterials()
    {
        if (meshRenderer == null || originalMaterials == null || highlightMaterials == null)
            return;

        Material[] currentMaterials = new Material[originalMaterials.Length];

        for (int i = 0; i < originalMaterials.Length; i++)
        {
            if (currentHighlight > 0.01f)
            {
                // Interpolar entre material original y resaltado
                currentMaterials[i] = highlightMaterials[i];

                // Ajustar intensidad según el fade
                Color baseColor = originalMaterials[i].color;
                Color highlightColorFinal = baseColor * highlightColor * highlightIntensity;
                currentMaterials[i].color = Color.Lerp(baseColor, highlightColorFinal, currentHighlight);

                // Emisión para mejor visibilidad en VR
                currentMaterials[i].SetColor("_EmissionColor", highlightColor * currentHighlight * 0.5f);
            }
            else
            {
                currentMaterials[i] = originalMaterials[i];
            }
        }

        meshRenderer.materials = currentMaterials;
    }

    void OnHoverEnter(HoverEnterEventArgs args)
    {
        if (args.interactorObject is XRRayInteractor)
        {
            isHighlighted = true;
        }
    }

    void OnHoverExit(HoverExitEventArgs args)
    {
        if (args.interactorObject is XRRayInteractor)
        {
            isHighlighted = false;
        }
    }

    // Métodos públicos para control manual
    public void SetHighlight(bool highlight)
    {
        isHighlighted = highlight;
    }

    void OnDestroy()
    {
        // Limpiar materiales creados dinámicamente
        if (highlightMaterials != null)
        {
            foreach (Material mat in highlightMaterials)
            {
                if (mat != null)
                    Destroy(mat);
            }
        }

        // Limpiar eventos
        if (grabInteractable != null)
        {
            grabInteractable.hoverEntered.RemoveListener(OnHoverEnter);
            grabInteractable.hoverExited.RemoveListener(OnHoverExit);
        }
    }
}