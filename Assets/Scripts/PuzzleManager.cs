using UnityEngine;
using System.Collections.Generic;

public class PuzzleSequenceManager : MonoBehaviour
{
    public static PuzzleSequenceManager Instance;

    [Header("CONFIGURACIÓN IMPORTANTE")]
    [Tooltip("Lista de TODAS las piezas móviles (las que agarra el jugador)")]
    public List<PieceSnap> movablePieces = new List<PieceSnap>();

    [Header("Orden de la Secuencia")]
    [Tooltip("La primera pieza que el jugador puede agarrar")]
    public PieceSnap firstMovablePiece;

    [Header("EFECTOS DE SONIDO")]
    public AudioClip puzzleCompleteSound; // Sonido cuando se completa TODO el puzzle
    public AudioClip piecePlacedSound;    // Sonido general cuando cualquier pieza se coloca
    public AudioSource globalAudioSource; // AudioSource para sonidos globales
    public float completeSoundVolume = 1.0f;
    public float piecePlacedVolume = 0.8f;
    public AudioSource backgroundMusic; // Música de fondo para detener al ganar

    [Header("Efectos Visuales (Opcional)")]
    public ParticleSystem completionParticles;
    public Light completionLight;
    public GameObject celebrationEffect;

    [Header("Estado")]
    private int currentPieceIndex = 0;
    private int snappedPiecesCount = 0;
    private HashSet<PieceSnap> snappedPieces = new HashSet<PieceSnap>();
    private bool puzzleCompleted = false;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        ValidateConfiguration();
        SetupAudioSource();
        StartCoroutine(InitializePuzzleWithDelay());
    }

    void ValidateConfiguration()
    {
        if (movablePieces.Count == 0)
        {
            Debug.LogError("¡No hay piezas móviles asignadas!");
            return;
        }

        if (firstMovablePiece == null)
        {
            Debug.LogWarning("FirstMovablePiece no asignado. Usando la primera de la lista.");
            firstMovablePiece = movablePieces[0];
        }

        // Verificar que cada pieza móvil tenga su target asignado
        foreach (PieceSnap piece in movablePieces)
        {
            if (piece.targetPiece == null)
            {
                Debug.LogError($"La pieza {piece.name} no tiene target asignado!");
            }
        }
    }

    void SetupAudioSource()
    {
        // Crear AudioSource si no existe
        if (globalAudioSource == null)
        {
            globalAudioSource = gameObject.GetComponent<AudioSource>();
            if (globalAudioSource == null)
            {
                globalAudioSource = gameObject.AddComponent<AudioSource>();
                globalAudioSource.spatialBlend = 0f; // Sonido 2D (global)
                globalAudioSource.playOnAwake = false;
            }
        }
    }

    System.Collections.IEnumerator InitializePuzzleWithDelay()
    {
        // Esperar un frame para que todas las piezas ejecuten su Start()
        yield return null;

        Debug.Log("=== INICIALIZANDO PUZZLE ===");

        // PASO 1: Desactivar TODAS las piezas inicialmente
        foreach (PieceSnap piece in movablePieces)
        {
            piece.DeactivateForGrabbing();

            // Asegurar que el collider esté activo para interacción
            Collider col = piece.GetComponent<Collider>();
            if (col != null)
            {
                col.enabled = true;
            }
        }

        // PASO 2: Activar SOLO la primera pieza
        if (firstMovablePiece != null)
        {
            // Pequeño delay para asegurar que todo esté inicializado
            yield return new WaitForSeconds(0.1f);

            firstMovablePiece.ActivateForGrabbing();
            currentPieceIndex = movablePieces.IndexOf(firstMovablePiece);
            Debug.Log($"Activada primera pieza: {firstMovablePiece.name}");
        }

        Debug.Log($"=== PUZZLE LISTO - {movablePieces.Count} piezas ===");
    }

    public void PieceSnapped(PieceSnap snappedPiece)
    {
        if (puzzleCompleted) return;

        // Evitar contar la misma pieza dos veces
        if (snappedPieces.Contains(snappedPiece))
        {
            Debug.LogWarning($"⚠️ La pieza {snappedPiece.name} ya fue registrada. Ignorando duplicado.");
            return;
        }

        snappedPieces.Add(snappedPiece);
        snappedPiecesCount = snappedPieces.Count;

        // Reproducir sonido de pieza colocada
        PlayPiecePlacedSound();

        Debug.Log($"✅ Pieza colocada: {snappedPiece.name} ({snappedPiecesCount}/{movablePieces.Count})");

        // Verificar si completó el puzzle
        if (snappedPiecesCount >= movablePieces.Count)
        {
            CompletePuzzle();
            return;
        }

        // Activar la siguiente pieza en la lista
        ActivateNextPiece();
    }

    void ActivateNextPiece()
    {
        // Buscar siguiente pieza que no esté encajada y no esté ya activa
        for (int i = 0; i < movablePieces.Count; i++)
        {
            if (!movablePieces[i].isSnapped && !movablePieces[i].isActiveInSequence)
            {
                // Pequeño delay antes de activar la siguiente
                StartCoroutine(ActivatePieceWithDelay(movablePieces[i], i));
                return;
            }
        }

        Debug.LogWarning("No se encontró siguiente pieza para activar");
    }

    System.Collections.IEnumerator ActivatePieceWithDelay(PieceSnap piece, int index)
    {
        // Pequeño delay para feedback visual
        yield return new WaitForSeconds(0.5f);

        piece.ActivateForGrabbing();
        currentPieceIndex = index;
        Debug.Log($"➡️ Siguiente pieza activada: {piece.name}");
    }

    void CompletePuzzle()
    {
        puzzleCompleted = true;

        // Detener música de fondo
        if (backgroundMusic != null && backgroundMusic.isPlaying)
        {
            backgroundMusic.Stop();
            Debug.Log("🔇 Música de fondo detenida");
        }

        // Reproducir sonido de completado
        PlayPuzzleCompleteSound();

        // Activar efectos visuales
        PlayCompletionEffects();

        Debug.Log("==========================================");
        Debug.Log("🎉 ¡¡¡PUZZLE COMPLETADO CON ÉXITO!!! 🎉");
        Debug.Log($"Total de piezas colocadas: {snappedPiecesCount}/{movablePieces.Count}");
        Debug.Log("==========================================");

        // Desactivar cualquier pieza restante
        foreach (PieceSnap piece in movablePieces)
        {
            piece.DeactivateForGrabbing();
        }
    }

    // === MÉTODOS DE SONIDO ===

    void PlayPuzzleCompleteSound()
    {
        if (puzzleCompleteSound != null && globalAudioSource != null)
        {
            globalAudioSource.PlayOneShot(puzzleCompleteSound, completeSoundVolume);
            Debug.Log("🎵 Sonido de puzzle completado reproducido");
        }
        else if (puzzleCompleteSound != null)
        {
            Debug.LogWarning("AudioSource faltante para sonido de completado");
        }
    }

    void PlayPiecePlacedSound()
    {
        if (piecePlacedSound != null && globalAudioSource != null)
        {
            globalAudioSource.PlayOneShot(piecePlacedSound, piecePlacedVolume);
        }
    }

    // === EFECTOS VISUALES ===

    void PlayCompletionEffects()
    {
        // Partículas
        if (completionParticles != null)
        {
            completionParticles.Play();
            Debug.Log("✨ Partículas de completado activadas");
        }

        // Luz
        if (completionLight != null)
        {
            completionLight.enabled = true;
            StartCoroutine(FadeLight());
        }

        // Efecto de celebración
        if (celebrationEffect != null)
        {
            celebrationEffect.SetActive(true);
        }

        // También se puede activar un temporizador para desactivar efectos
        StartCoroutine(CleanupEffects());
    }

    System.Collections.IEnumerator FadeLight()
    {
        float duration = 3f;
        float elapsed = 0f;
        float startIntensity = completionLight.intensity;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            completionLight.intensity = Mathf.Lerp(startIntensity, 0, t);
            yield return null;
        }

        completionLight.enabled = false;
        completionLight.intensity = startIntensity;
    }

    System.Collections.IEnumerator CleanupEffects()
    {
        yield return new WaitForSeconds(5f);

        if (celebrationEffect != null)
        {
            celebrationEffect.SetActive(false);
        }
    }

    // === MÉTODOS DE DEBUG Y UTILIDAD ===

    [ContextMenu("DEBUG: Ver estado actual")]
    void DebugStatus()
    {
        Debug.Log("=== ESTADO ACTUAL DEL PUZZLE ===");
        Debug.Log($"Completado: {puzzleCompleted}");
        Debug.Log($"Piezas colocadas: {snappedPiecesCount}/{movablePieces.Count}");
        Debug.Log($"Pieza actual activa: {(currentPieceIndex < movablePieces.Count ? movablePieces[currentPieceIndex].name : "Ninguna")}");

        foreach (PieceSnap piece in movablePieces)
        {
            Rigidbody rb = piece.GetComponent<Rigidbody>();
            string status = piece.isSnapped ? "✅ Colocada" :
                           piece.isActiveInSequence ? "🟡 Activa" : "🔴 Inactiva";
            string kinematic = rb != null ? $" Kinematic: {rb.isKinematic}" : "";
            Debug.Log($"{piece.name}: {status}{kinematic} | Grab: {piece.grabInteractable?.enabled}");
        }
    }

    [ContextMenu("DEBUG: Probar sonido de completado")]
    public void TestCompleteSound()
    {
        PlayPuzzleCompleteSound();
    }

    [ContextMenu("DEBUG: Probar sonido de pieza colocada")]
    public void TestPiecePlacedSound()
    {
        PlayPiecePlacedSound();
    }

    [ContextMenu("DEBUG: Completar puzzle inmediatamente")]
    public void DebugCompletePuzzle()
    {
        if (!puzzleCompleted)
        {
            snappedPiecesCount = movablePieces.Count;
            CompletePuzzle();
        }
    }

    [ContextMenu("Reiniciar Puzzle")]
    public void ResetPuzzle()
    {
        Debug.Log("🔄 Reiniciando puzzle...");

        currentPieceIndex = 0;
        snappedPieces.Clear();
        snappedPiecesCount = 0;
        puzzleCompleted = false;

        // Detener efectos visuales
        if (completionParticles != null && completionParticles.isPlaying)
        {
            completionParticles.Stop();
        }

        if (completionLight != null)
        {
            completionLight.enabled = false;
        }

        if (celebrationEffect != null)
        {
            celebrationEffect.SetActive(false);
        }

        // Resetear cada pieza móvil
        foreach (PieceSnap piece in movablePieces)
        {
            if (piece != null)
            {
                // Reset manual
                piece.isSnapped = false;
                piece.isMovingToTarget = false;
                piece.isActiveInSequence = false;

                // Reactivar componentes
                Collider col = piece.GetComponent<Collider>();
                if (col != null) col.enabled = true;

                Rigidbody rb = piece.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    // Volver a estado inicial
                    if (piece.startHung)
                    {
                        rb.isKinematic = true;
                        rb.useGravity = false;
                    }
                    else
                    {
                        rb.isKinematic = false;
                        rb.useGravity = true;
                    }
                    rb.velocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }

                // Desactivar grab
                piece.DeactivateForGrabbing();
            }
        }

        // Pequeño delay antes de reactivar la primera pieza
        StartCoroutine(ReactivateFirstPieceAfterDelay());
    }

    System.Collections.IEnumerator ReactivateFirstPieceAfterDelay()
    {
        yield return new WaitForSeconds(0.5f);

        // Volver a activar la primera pieza
        if (firstMovablePiece != null)
        {
            firstMovablePiece.ActivateForGrabbing();
            currentPieceIndex = movablePieces.IndexOf(firstMovablePiece);
        }
        else if (movablePieces.Count > 0)
        {
            movablePieces[0].ActivateForGrabbing();
            currentPieceIndex = 0;
        }

        Debug.Log("✅ Puzzle reiniciado");
    }
}