using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Manager de narración basado en zonas de proximidad.
/// NOTA: Este script se mantiene por compatibilidad. Para la escena BlackHole_Core,
/// usa EducationalMessageSystem que integra directamente con BlackHoleGravity.
/// </summary>
public class NarrationManager : MonoBehaviour
{
    [System.Serializable]
    public class NarrationZone
    {
        public string titulo;
        [TextArea] public string subtitulo;
        public AudioClip audio;
        public string tituloIngles;
        [TextArea] public string subtituloIngles;
        public AudioClip audioIngles;
        public float distanciaActivacion = 50f;
        [HideInInspector] public bool reproducido = false;
    }

    [Header("Zonas de narración")]
    public NarrationZone[] zonas = new NarrationZone[4];

    [Header("Referencias")]
    public GameObject panelSubtitulos;
    public TextMeshProUGUI textoTitulo;
    public TextMeshProUGUI textoSubtitulo;
    public AudioSource audioSource;
    public Transform[] posicionesZona;
    public Transform jugador;

    [Header("Configuración")]
    public float tiempoMostrar = 12f;
    public bool activacionManual;
    private bool ingles;
    private bool subtitulos = true;
    private bool presentacionPausada;
    public int UltimaZona { get; private set; } = -1;

    private float temporizador = 0f;
    private bool mostrando = false;

    void Start()
    {
        if (jugador == null && !activacionManual)
            Debug.LogWarning("[NarrationManager] Jugador no asignado. Intentando buscar XR Origin...");

        if (panelSubtitulos != null && !mostrando)
            panelSubtitulos.SetActive(false);
    }

    void Update()
    {
        if (presentacionPausada) return;
        if (!activacionManual && jugador != null)
        for (int i = 0; i < zonas.Length; i++)
        {
            if (zonas[i].reproducido) continue;
            if (i >= posicionesZona.Length || posicionesZona[i] == null) continue;

            float distancia = Vector3.Distance(jugador.position, posicionesZona[i].position);

            if (distancia < zonas[i].distanciaActivacion)
            {
                ActivarZona(i);
                break;
            }
        }

        if (mostrando)
        {
            temporizador -= activacionManual ? Time.unscaledDeltaTime : Time.deltaTime;
            if (temporizador <= 0f)
            {
                panelSubtitulos.SetActive(false);
                mostrando = false;
            }
        }
    }

    void ActivarZona(int indice)
    {
        NarrationZone zona = zonas[indice];
        zona.reproducido = true;
        UltimaZona = indice;
        bool usarIngles = ingles && !string.IsNullOrWhiteSpace(zona.subtituloIngles);
        AudioClip clip = usarIngles && zona.audioIngles != null ? zona.audioIngles : zona.audio;

        if (textoTitulo != null)
            textoTitulo.text = usarIngles ? zona.tituloIngles : zona.titulo;

        if (textoSubtitulo != null)
            textoSubtitulo.text = usarIngles ? zona.subtituloIngles : zona.subtitulo;

        if (panelSubtitulos != null)
        {
            panelSubtitulos.SetActive(subtitulos);
            mostrando = true;
            temporizador = activacionManual && clip != null ? clip.length + .4f : tiempoMostrar;
        }

        Debug.Log("[NarrationManager] Zona activada: " + indice + " - " + zona.titulo);

        if (clip != null && audioSource != null)
            audioSource.PlayOneShot(clip);
    }

    public void ReproducirZona(int indice)
    {
        if (!activacionManual || indice < 0 || indice >= zonas.Length) return;
        DetenerNarracion();
        ActivarZona(indice);
    }

    public void DetenerNarracion()
    {
        if (audioSource != null) audioSource.Stop();
        mostrando = false;
        if (panelSubtitulos != null) panelSubtitulos.SetActive(false);
    }

    public void SeleccionarIngles(bool valor) => ingles = valor;

    public void MostrarSubtitulos(bool valor)
    {
        subtitulos = valor;
        if (panelSubtitulos != null) panelSubtitulos.SetActive(valor && mostrando);
    }

    public void PausarPresentacion(bool valor)
    {
        presentacionPausada = valor;
        if (audioSource == null) return;
        if (valor) audioSource.Pause();
        else audioSource.UnPause();
    }
}
