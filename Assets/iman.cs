using UnityEngine;
 
/// <summary>
/// Sistema de atracción magnética que detecta objetos cercanos, los atrae mediante fuerzas físicas
/// y los adhiere cuando están suficientemente cerca.
/// </summary>
public class MagneticSimple : MonoBehaviour 
{
    [Header("Ajustes")]
    [Tooltip("Intensidad máxima de la fuerza de atracción")]
    public float magnetStrength = 25f;
    [Tooltip("Radio del área de detección en unidades de Unity")]
    public float maxDistance = 4f;
    [Tooltip("Distancia a la cual se activa la adherencia física")]
    public float stickRange = 0.5f;
    // Referencia al objeto objetivo actualmente detectado
    private Transform target;
    // Componente de física del objeto magnético
    private Rigidbody rb;
    // Indica si hay un objetivo siendo rastreado
    private bool hasTarget = false;
    // Unión física creada cuando los objetos se adhieren
    private FixedJoint joint;
    /// <summary>
    /// Inicializa el componente y crea el área de detección esférica
    /// </summary>
    void Start()
    {
        rb = GetComponent<Rigidbody>();
        // Crear colisionador esférico para detección (no bloquea físicamente)
        SphereCollider trigger = gameObject.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = maxDistance;
    }
    /// <summary>
    /// Detecta cuando un objeto entra en el área de influencia magnética.
    /// Solo se registra un objetivo a la vez, priorizando el primero detectado.
    /// </summary>
    void OnTriggerEnter(Collider other)
    {
        // Verificar que no tengamos objetivo, que el objeto tenga física, 
        // que no sea nosotros mismos y que no sea otro trigger
        if (!hasTarget && other.attachedRigidbody != null && 
            other.gameObject != gameObject && !other.isTrigger)
        {
            target = other.transform;
            hasTarget = true;
            Debug.Log("Objetivo encontrado: " + other.name);
        }
    }
    /// <summary>
    /// Detecta cuando el objetivo sale del área de detección
    /// y libera el rastreo para permitir nuevos objetivos.
    /// </summary>
    void OnTriggerExit(Collider other)
    {
        if (target == other.transform)
        {
            hasTarget = false;
            target = null;
        }
    }
    /// <summary>
    /// Actualización física que maneja la atracción magnética y la adherencia.
    /// Se ejecuta en pasos fijos para mantener consistencia con el motor de física.
    /// </summary>
    void FixedUpdate()
    {
        // Solo actuar si hay objetivo válido y no estamos ya unidos
        if (hasTarget && target != null && joint == null)
        {
            // Calcular vector dirección y distancia al objetivo
            Vector3 direction = target.position - transform.position;
            float distance = direction.magnitude;
            // Verificar si estamos en rango de adherencia
            if (distance < stickRange)
            {
                // FASE DE ADHERENCIA: Crear unión física permanente
                joint = gameObject.AddComponent<FixedJoint>();
                joint.connectedBody = target.GetComponent<Rigidbody>();
                joint.breakForce = 50f; // Resistencia de la unión
                // Aplicar pequeño impulso contrario para compensar momentum
                Vector3 pushDirection = direction.normalized;
                rb.AddForce(-pushDirection * 2f, ForceMode.Impulse);
            }
            else
            {
                // FASE DE ATRACCIÓN: Aplicar fuerza proporcional a la distancia
                // La fuerza disminuye gradualmente al acercarse (desaceleración natural)
                float force = magnetStrength * (1f - distance / maxDistance);
                rb.AddForce(direction.normalized * force);
                Debug.Log($"Atrayendo: fuerza={force}, distancia={distance}");
            }
        }
    }
    /// <summary>
    /// Evento llamado cuando la unión física se rompe por exceso de fuerza.
    /// Libera ambos objetos y permite detectar nuevos objetivos.
    /// </summary>
    void OnJointBreak(float breakForce)
    {
        joint = null;
        hasTarget = false;
        target = null;
        Debug.Log("Separado!");
    }
    /// <summary>
    /// Dibuja ayudas visuales en el editor para facilitar la configuración.
    /// Esfera azul: área de detección completa
    /// Esfera roja: zona de adherencia
    /// </summary>
    void OnDrawGizmos()
    {
        // Área de detección (azul)
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, maxDistance);
        // Zona de adherencia (rojo)
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, stickRange);
    }
}