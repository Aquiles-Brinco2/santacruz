using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using System.Collections.Generic;

public class PieceSnap : MonoBehaviour
{
    [Header("Configuración")]
    public GameObject targetPiece;
    public float snapSpeed = 10f;
    public bool startHung = true;

    [Header("Efectos de Sonido")]
    public AudioClip snapSound;
    public AudioClip grabSound;
    public float snapSoundVolume = 0.7f;
    public float grabSoundVolume = 0.5f;

    [Header("Referencias")]
    public XRGrabInteractable grabInteractable;
    public PieceSnap nextPieceInSequence;
    public AudioSource audioSource;

    [Header("Configuración de Colliders Hijos")]
    public bool useChildColliders = true; // Marcar como true si usas colliders en hijos
    public List<Collider> childColliders = new List<Collider>(); // Lista manual opcional

    [Header("Estado")]
    public bool isSnapped = false;
    public bool isMovingToTarget = false;
    public bool isActiveInSequence = false;

    private Rigidbody rb;
    private bool hasBeenGrabbed = false;
    private Vector3 targetPosition;
    private Quaternion targetRotation;
    private List<Collider> allColliders = new List<Collider>();

    void Start()
    {
        rb = GetComponent<Rigidbody>();

        if (targetPiece != null)
        {
            targetPosition = targetPiece.transform.position;
            targetRotation = targetPiece.transform.rotation;
        }

        if (grabInteractable == null)
        {
            grabInteractable = GetComponent<XRGrabInteractable>();
        }

        // Obtener AudioSource
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                ConfigureAudioSource(audioSource);
            }
        }

        // Configurar colliders (propio o hijos)
        SetupColliders();

        // Estado inicial
        InitializeRigidbodyState();

        // Suscribir eventos
        if (grabInteractable != null)
        {
            grabInteractable.selectEntered.AddListener(OnGrab);
        }
    }

    void SetupColliders()
    {
        if (useChildColliders)
        {
            // Opción 1: Buscar automáticamente todos los colliders en hijos
            Collider[] childCollidersArray = GetComponentsInChildren<Collider>(true);
            allColliders.AddRange(childCollidersArray);

            // Opción 2: Usar lista manual si está asignada
            if (childColliders.Count > 0)
            {
                allColliders.Clear();
                allColliders.AddRange(childColliders);
            }

            Debug.Log($"{name} tiene {allColliders.Count} colliders hijos");
        }
        else
        {
            // Opción 3: Usar collider en este objeto
            Collider ownCollider = GetComponent<Collider>();
            if (ownCollider != null)
            {
                allColliders.Add(ownCollider);
            }
        }

        // Asegurar que todos los colliders estén configurados correctamente
        foreach (Collider col in allColliders)
        {
            col.enabled = true;
        }
    }

    void ConfigureAudioSource(AudioSource source)
    {
        source.spatialBlend = 1.0f;
        source.minDistance = 1.0f;
        source.maxDistance = 10.0f;
        source.playOnAwake = false;
    }

    void InitializeRigidbodyState()
    {
        if (startHung)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
            Debug.Log($"{name} inició KINEMÁTICA (colgada)");
        }
        else
        {
            rb.isKinematic = false;
            rb.useGravity = true;
        }
    }

    void Update()
    {
        if (isMovingToTarget)
        {
            MoveToTarget();
        }

        // Verificación de seguridad
        if (hasBeenGrabbed && rb.isKinematic && !isSnapped && !isMovingToTarget)
        {
            ForceDisableKinematic();
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        // IMPORTANTE: Con colliders hijos, la colisión se detecta igual
        if (!isSnapped && !isMovingToTarget && !rb.isKinematic &&
            collision.gameObject == targetPiece)
        {
            Debug.Log($"¡{name} colisionó con su meta! Iniciando snap...");
            StartSnap();
        }
    }

    // También puedes usar OnTriggerEnter si los colliders son triggers
    void OnTriggerEnter(Collider other)
    {
        if (!isSnapped && !isMovingToTarget && !rb.isKinematic &&
            other.gameObject == targetPiece)
        {
            Debug.Log($"¡{name} entró en trigger de su meta! Iniciando snap...");
            StartSnap();
        }
    }

    void OnGrab(SelectEnterEventArgs args)
    {
        Debug.Log($"AGARRE: {name}");

        hasBeenGrabbed = true;
        PlayGrabSound();

        if (!isSnapped)
        {
            ForceDisableKinematic();
        }
    }

    void ForceDisableKinematic()
    {
        rb.isKinematic = false;
        rb.useGravity = true;
        rb.WakeUp();

        Debug.Log($"{name}: KINEMÁTICO DESACTIVADO");
    }

    void StartSnap()
    {
        Debug.Log($"INICIANDO SNAP para {name}");

        isSnapped = true;
        isMovingToTarget = true;

        PlaySnapSound();

        // Desactivar TODOS los colliders (propios e hijos)
        SetAllCollidersEnabled(false);

        if (grabInteractable != null)
        {
            grabInteractable.enabled = false;
        }

        if (PuzzleSequenceManager.Instance != null)
        {
            PuzzleSequenceManager.Instance.PieceSnapped(this);
        }
    }

    void MoveToTarget()
    {
        if (targetPiece == null) return;

        transform.position = Vector3.Lerp(transform.position, targetPosition, Time.deltaTime * snapSpeed);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * snapSpeed);

        float distance = Vector3.Distance(transform.position, targetPosition);

        if (distance < 0.01f)
        {
            SnapComplete();
        }
    }

    void SnapComplete()
    {
        Debug.Log($"SNAP COMPLETADO para {name}");

        transform.position = targetPosition;
        transform.rotation = targetRotation;

        isMovingToTarget = false;
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        Debug.Log($"{name} ahora es KINEMÁTICA en su posición final");
    }

    // === MÉTODOS PARA MANEJAR COLLIDERS MÚLTIPLES ===

    void SetAllCollidersEnabled(bool enabled)
    {
        foreach (Collider col in allColliders)
        {
            if (col != null)
            {
                col.enabled = enabled;
            }
        }
    }

    // Para cuando necesites reactivar colliders específicos
    public void EnableSpecificCollider(int index)
    {
        if (index >= 0 && index < allColliders.Count)
        {
            allColliders[index].enabled = true;
        }
    }

    void PlaySnapSound()
    {
        if (snapSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(snapSound, snapSoundVolume);
        }
    }

    void PlayGrabSound()
    {
        if (grabSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(grabSound, grabSoundVolume);
        }
    }

    public void ActivateForGrabbing()
    {
        isActiveInSequence = true;

        if (grabInteractable != null)
        {
            grabInteractable.enabled = true;
        }

        // Reactivar todos los colliders
        SetAllCollidersEnabled(true);

        if (hasBeenGrabbed && !isSnapped)
        {
            ForceDisableKinematic();
        }

        Debug.Log($"{name} activada para agarre");
    }

    public void DeactivateForGrabbing()
    {
        if (grabInteractable != null)
        {
            grabInteractable.enabled = false;
        }
        isActiveInSequence = false;
    }

    // Método para resetear la pieza
    public void ResetPiece()
    {
        hasBeenGrabbed = false;
        isSnapped = false;
        isMovingToTarget = false;
        isActiveInSequence = false;

        SetAllCollidersEnabled(true);

        if (startHung)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }
        else
        {
            rb.isKinematic = false;
            rb.useGravity = true;
        }

        if (grabInteractable != null)
        {
            grabInteractable.enabled = false;
        }
    }

    [ContextMenu("DEBUG: Encontrar Colliders Automáticamente")]
    public void FindCollidersAutomatically()
    {
        allColliders.Clear();
        Collider[] foundColliders = GetComponentsInChildren<Collider>(true);
        allColliders.AddRange(foundColliders);
        Debug.Log($"Encontrados {allColliders.Count} colliders en {name} y sus hijos");
    }
}