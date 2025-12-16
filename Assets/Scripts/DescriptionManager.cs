using UnityEngine;
using System.Collections.Generic;

public class VRDescriptionManager : MonoBehaviour
{
    public static VRDescriptionManager Instance;

    [Header("Configuración Global VR")]
    public bool enableDescriptions = true;
    public float descriptionDelay = 0.3f;
    public int maxVisibleDescriptions = 1;

    [Header("UI VR")]
    public Transform vrUIParent; // Parent para organizar UIs
    public float uiScale = 0.002f;

    // Tracking
    private List<VRDescriptionDisplay> activeDescriptions = new List<VRDescriptionDisplay>();

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // Registrar cuando una descripción se activa
    public void RegisterActiveDescription(VRDescriptionDisplay description)
    {
        if (!activeDescriptions.Contains(description))
        {
            activeDescriptions.Add(description);

            // Limitar número de descripciones visibles
            if (activeDescriptions.Count > maxVisibleDescriptions)
            {
                // Ocultar la más antigua
                VRDescriptionDisplay oldest = activeDescriptions[0];
                activeDescriptions.RemoveAt(0);
                // Llamar a método para ocultar si existe
                // oldest.HideDescription();
            }
        }
    }

    // Desregistrar cuando se oculta
    public void UnregisterActiveDescription(VRDescriptionDisplay description)
    {
        if (activeDescriptions.Contains(description))
        {
            activeDescriptions.Remove(description);
        }
    }

    // Método global para mostrar mensaje en VR
    public void ShowVRMessage(string message, float duration = 3f)
    {
        // Crear UI temporal para mensajes globales
        GameObject messageUI = new GameObject("VRMessage");

        if (vrUIParent != null)
        {
            messageUI.transform.SetParent(vrUIParent);
        }

        // Configurar como Canvas World Space
        Canvas canvas = messageUI.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = Camera.main;

        // Agregar texto
        GameObject textObj = new GameObject("MessageText");
        textObj.transform.SetParent(messageUI.transform);
        textObj.transform.localPosition = Vector3.zero;

        // Aquí podrías agregar TextMeshProUGUI si tienes TMP instalado

        // Auto-destruir después de tiempo
        Destroy(messageUI, duration);
    }
}