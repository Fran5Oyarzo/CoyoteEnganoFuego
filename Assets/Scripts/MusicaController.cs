using System.Collections;
using UnityEngine;

[DefaultExecutionOrder(-90)]
public class MusicaController : MonoBehaviour
{
    public static MusicaController Instance { get; private set; }

    [Header("Capas")]
    [SerializeField] private AudioSource[] capas = new AudioSource[5];

    [Header("Efectos")]
    [SerializeField] private AudioSource sfxSource;

    [Header("Transiciones")]
    [SerializeField] private float fadePorDefecto = 0.35f;

    [Header("Singleton")]
    [Tooltip("Si está activo, este MusicaController no se destruye al cargar escenas.")]
    [SerializeField] private bool persistBetweenScenes = true;

    [Tooltip("Si está activo y ya existe otra instancia, reemplaza la instancia previa en lugar de destruirse a sí mismo.")]
    [SerializeField] private bool replaceExisting = false;

    // Coroutines activas de fade por capa para evitar fades simultáneos que compitan.
    private Coroutine[] capaFadeCoroutines;
    // Flags que indican si una capa fue modificada temporalmente por triggers.
    private int[] capaTemporales;
    // Snapshot de flags tomadas al morir para comparar durante la restauración.
    private int[] capaTemporalesSnapshotAlMorir;
    // Flags temporales marcadas por triggers externos (indican cambios temporales controlados por triggers)
    private bool[] capaTempFlags;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            if (replaceExisting)
            {
                // Destruir la instancia previa para ser reemplazada.
                Destroy(Instance.gameObject);
            }
            else
            {
                Destroy(gameObject);
                return;
            }
        }

        Instance = this;

        if (persistBetweenScenes)
        {
            DontDestroyOnLoad(gameObject);
        }

        PrepararFuentes();
    }

    private void Start()
    {
        // Asegurarnos de que, por defecto al iniciar la escena, todas las capas
        // con clip comiencen reproduciéndose en la misma posición y con volumen 0,
        // y que la capa 0 quede en volumen 1.
        PrepararFuentes();

        // Cancelar fades activos.
        if (capaFadeCoroutines != null)
        {
            for (int i = 0; i < capaFadeCoroutines.Length; i++)
            {
                if (capaFadeCoroutines[i] != null)
                {
                    StopCoroutine(capaFadeCoroutines[i]);
                    capaFadeCoroutines[i] = null;
                }
            }
        }

        for (int i = 0; i < capas.Length; i++)
        {
            AudioSource f = capas[i];
            if (f == null) continue;

            if (f.clip != null)
            {
                f.time = 0f;
                f.volume = 0f;
                if (!f.isPlaying) f.Play();
            }
            else
            {
                f.volume = 0f;
            }
        }

        // Hacer audible la capa 0 y mantener las demás en silencio.
        if (capas.Length > 0)
        {
            SetVolumenCapa(0, 1f);
            for (int j = 1; j < capas.Length; j++) SetVolumenCapa(j, 0f);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void EnsureTempFlags()
    {
        if (capaTempFlags == null || capaTempFlags.Length != capas.Length)
        {
            capaTempFlags = new bool[capas != null ? capas.Length : 0];
        }
    }

    // Aplicar configuración de música al iniciar un nivel. Aquí sí se reinician las capas.
    public void ConfigurarNivel(ConfiguracionMusicaNivel configuracion)
    {
        PrepararFuentes();

        // Cancelar fades activos para evitar cambios concurrentes mientras configuramos.
        if (capaFadeCoroutines != null)
        {
            for (int i = 0; i < capaFadeCoroutines.Length; i++)
            {
                if (capaFadeCoroutines[i] != null)
                {
                    StopCoroutine(capaFadeCoroutines[i]);
                    capaFadeCoroutines[i] = null;
                }
            }
        }

        // Si no hay configuración, dejamos las fuentes preparadas y salimos.
        if (configuracion == null || configuracion.Capas == null)
        {
            // Aseguramos que todas las capas estén listas y en silencio.
            for (int i = 0; i < capas.Length; i++)
            {
                AudioSource f = capas[i];
                if (f == null) continue;
                f.volume = 0f;
                if (f.clip != null)
                {
                    f.time = 0f;
                    if (!f.isPlaying) f.Play();
                }
            }

            // Activamos la capa 0 por defecto
            SetVolumenCapa(0, 1f);
            for (int j = 1; j < capas.Length; j++) SetVolumenCapa(j, 0f);
            return;
        }

        // Asignar clips según la configuración y arrancar todas las capas sincronizadas
        CapaMusicaNivel[] capasConfig = configuracion.Capas;

        // Asegurar que el array de `capas` tenga al menos la longitud requerida por la configuración
        if (capasConfig != null)
        {
            int desired = Mathf.Clamp(capasConfig.Length, 5, 8);
            if (capas == null || capas.Length != desired)
            {
                AudioSource[] nuevas = new AudioSource[desired];
                if (capas != null)
                {
                    int copy = Mathf.Min(capas.Length, nuevas.Length);
                    for (int i = 0; i < copy; i++) nuevas[i] = capas[i];
                }
                capas = nuevas;
            }
        }

        int limite = Mathf.Min(capas.Length, capasConfig.Length);

        // Primero, asignar clips y configurar cada fuente sin hacer fades.
        for (int index = 0; index < limite; index++)
        {
            CapaMusicaNivel capaConfig = capasConfig[index];
            AudioSource fuente = capas[index];
            if (fuente == null) continue;

            if (capaConfig != null && capaConfig.activa && capaConfig.clip != null)
            {
                fuente.clip = capaConfig.clip;
                fuente.loop = true;
                fuente.time = 0f;
                fuente.volume = 0f; // arrancamos en silencio
                if (!fuente.isPlaying) fuente.Play();
            }
            else
            {
                // Si no hay clip en la configuración, mantenemos la fuente en silencio.
                fuente.volume = 0f;
            }
        }

        // Si hay más capas en el array que en la configuración, asegurarlas en silencio.
        for (int index = limite; index < capas.Length; index++)
        {
            AudioSource fuente = capas[index];
            if (fuente == null) continue;
            fuente.volume = 0f;
            if (fuente.clip != null)
            {
                fuente.time = 0f;
                if (!fuente.isPlaying) fuente.Play();
            }
        }

        // Finalmente, establecer la capa 0 a volumen 1 y las demás a 0.
        SetVolumenCapa(0, 1f);
        for (int i = 1; i < capas.Length; i++)
        {
            SetVolumenCapa(i, 0f);
        }
    }

    // Activa o ajusta una capa. Durante el mismo nivel no debe reiniciar la reproducción si ya está sonando.
    public void ActivarCapa(int indiceCapa, AudioClip clip = null, float volumen = 1f, bool reiniciarAlActivar = true)
    {
        AudioSource fuente = ObtenerCapa(indiceCapa);
        if (fuente == null)
        {
            return;
        }

        bool tieneClipNuevo = clip != null && fuente.clip != clip;

        if (tieneClipNuevo)
        {
            fuente.clip = clip;
            if (reiniciarAlActivar)
            {
                fuente.time = 0f;
            }
        }
        else if (clip != null && reiniciarAlActivar && !fuente.isPlaying)
        {
            // Solo reiniciamos la posición si la fuente no está ya reproduciéndose.
            fuente.time = 0f;
        }

        if (fuente.clip == null && clip == null)
        {
            return;
        }

        fuente.loop = true;
        float volumenObjetivo = Mathf.Clamp01(volumen);

        // Si no está sonando, arrancamos con volumen 0 y hacemos fade-in a volumenObjetivo.
        if (!fuente.isPlaying && fuente.clip != null)
        {
            fuente.volume = 0f;
            fuente.Play();
            FadeCapa(indiceCapa, volumenObjetivo, fadePorDefecto);
            return;
        }

        // Si ya está sonando, hacemos fade al volumen objetivo.
        FadeCapa(indiceCapa, volumenObjetivo, fadePorDefecto);
    }

    // Marca si una capa fue modificada temporalmente por triggers (1) o no (0).
    public void SetLayerTemporaryFlag(int indiceCapa, bool valor)
    {
        if (indiceCapa < 0) return;
        PrepararFuentes();
        if (capaTemporales == null || capaTemporales.Length != capas.Length)
        {
            capaTemporales = new int[capas.Length];
        }

        int v = valor ? 1 : 0;
        if (indiceCapa >= 0 && indiceCapa < capaTemporales.Length)
        {
            capaTemporales[indiceCapa] = v;
        }
    }

    // Snapshot de flags temporales y limpiado: se llama cuando el jugador muere.
    public void SnapshotAndClearTemporaryFlagsOnDeath()
    {
        PrepararFuentes();
        if (capaTemporales == null || capaTemporales.Length != capas.Length)
        {
            capaTemporales = new int[capas.Length];
        }

        capaTemporalesSnapshotAlMorir = new int[capas.Length];
        for (int i = 0; i < capas.Length; i++)
        {
            capaTemporalesSnapshotAlMorir[i] = capaTemporales[i];
            capaTemporales[i] = 0;
        }
    }

    // Marca o desmarca que una capa fue modificada por triggers (cambios temporales).
    public void SetCapaTempFlag(int indiceCapa, bool value)
    {
        EnsureTempFlags();
        if (capaTempFlags == null) return;
        if (indiceCapa < 0 || indiceCapa >= capaTempFlags.Length) return;
        capaTempFlags[indiceCapa] = value;
    }

    // Devuelve copia de las flags temporales y las limpia (se usan al morir para comparar).
    public bool[] CaptureAndClearTempFlags()
    {
        EnsureTempFlags();
        if (capaTempFlags == null) return null;
        bool[] copy = new bool[capaTempFlags.Length];
        for (int i = 0; i < copy.Length; i++) copy[i] = capaTempFlags[i];
        for (int i = 0; i < capaTempFlags.Length; i++) capaTempFlags[i] = false;
        return copy;
    }

    // Consulta el estado actual de la flag temporal para una capa.
    public bool GetCapaTempFlag(int indiceCapa)
    {
        EnsureTempFlags();
        if (capaTempFlags == null) return false;
        if (indiceCapa < 0 || indiceCapa >= capaTempFlags.Length) return false;
        return capaTempFlags[indiceCapa];
    }

    public void AjustarVolumenCapa(int indiceCapa, float volumen, float duracion = -1f)
    {
        if (duracion > 0f)
        {
            FadeCapa(indiceCapa, volumen, duracion);
            return;
        }

        SetVolumenCapa(indiceCapa, volumen);
    }

    public void DesactivarCapa(int indiceCapa)
    {
        AudioSource fuente = ObtenerCapa(indiceCapa);
        if (fuente == null)
        {
            return;
        }

        // Hacemos un fade-out hacia 0; el coroutine se encargará de mantener la reproducción en silencio.
        FadeCapa(indiceCapa, 0f, fadePorDefecto);
    }

    public void SetVolumenCapa(int indiceCapa, float volumen)
    {
        AudioSource fuente = ObtenerCapa(indiceCapa);
        if (fuente == null)
        {
            return;
        }

        fuente.volume = Mathf.Clamp01(volumen);
    }

    public void FadeCapa(int indiceCapa, float volumenObjetivo, float duracion = -1f)
    {
        PrepararFuentes();
        AudioSource fuente = ObtenerCapa(indiceCapa);
        if (fuente == null)
        {
            return;
        }

        if (capaFadeCoroutines == null || capaFadeCoroutines.Length != capas.Length)
        {
            capaFadeCoroutines = new Coroutine[capas.Length];
        }

        int idx = indiceCapa;
        if (idx >= 0 && idx < capaFadeCoroutines.Length && capaFadeCoroutines[idx] != null)
        {
            StopCoroutine(capaFadeCoroutines[idx]);
            capaFadeCoroutines[idx] = null;
        }

        capaFadeCoroutines[idx] = StartCoroutine(FadeCapaCoroutine(idx, volumenObjetivo, duracion <= 0f ? fadePorDefecto : duracion));
    }

    public void ReproducirEfecto(AudioClip clip, float volumen = 1f)
    {
        if (clip == null || sfxSource == null)
        {
            return;
        }

        sfxSource.PlayOneShot(clip, Mathf.Clamp01(volumen));
    }

    public IEnumerator FadeOutMusica(float duracion = -1f)
    {
        PrepararFuentes();

        // Cancelar fades por capa antes de iniciar el fade global.
        if (capaFadeCoroutines != null)
        {
            for (int i = 0; i < capaFadeCoroutines.Length; i++)
            {
                if (capaFadeCoroutines[i] != null)
                {
                    StopCoroutine(capaFadeCoroutines[i]);
                    capaFadeCoroutines[i] = null;
                }
            }
        }

        float duracionReal = duracion <= 0f ? fadePorDefecto : duracion;
        float[] volumenesIniciales = new float[capas.Length];

        for (int index = 0; index < capas.Length; index++)
        {
            volumenesIniciales[index] = capas[index] != null ? capas[index].volume : 0f;
        }

        if (duracionReal <= 0f)
        {
            DetenerTodasLasCapas();
            yield break;
        }

        float transcurrido = 0f;
        while (transcurrido < duracionReal)
        {
            transcurrido += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(transcurrido / duracionReal);

            for (int index = 0; index < capas.Length; index++)
            {
                AudioSource fuente = capas[index];
                if (fuente == null)
                {
                    continue;
                }

                fuente.volume = Mathf.Lerp(volumenesIniciales[index], 0f, t);
            }

            yield return null;
        }

        DetenerTodasLasCapas();
    }

    public void DetenerTodasLasCapas()
    {
        // Detiene la reproducción de todas las capas y resetea volúmenes.
        // Uso previsto: transición de nivel o reinicio explícito. No se llama durante diálogos normales.
        PrepararFuentes();

        // Cancelar fades activos.
        if (capaFadeCoroutines != null)
        {
            for (int i = 0; i < capaFadeCoroutines.Length; i++)
            {
                if (capaFadeCoroutines[i] != null)
                {
                    StopCoroutine(capaFadeCoroutines[i]);
                    capaFadeCoroutines[i] = null;
                }
            }
        }

        for (int index = 0; index < capas.Length; index++)
        {
            AudioSource fuente = capas[index];
            if (fuente == null)
            {
                continue;
            }

            fuente.Stop();
            fuente.volume = 0f;
        }
    }

    // Exponer cantidad de capas (útil para controladores externos).
    public int CapasCount => capas != null ? capas.Length : 0;

    // Silencia todas las capas sin detener la reproducción (mantiene clips reproduciéndose en silencio).
    public void SilenciarTodasLasCapas()
    {
        PrepararFuentes();

        // Cancelar fades activos.
        if (capaFadeCoroutines != null)
        {
            for (int i = 0; i < capaFadeCoroutines.Length; i++)
            {
                if (capaFadeCoroutines[i] != null)
                {
                    StopCoroutine(capaFadeCoroutines[i]);
                    capaFadeCoroutines[i] = null;
                }
            }
        }

        for (int i = 0; i < capas.Length; i++)
        {
            SetVolumenCapa(i, 0f);
        }
    }

    // Devuelve una copia de los volúmenes actuales de las capas.
    public float[] ObtenerVolumenesCapas()
    {
        PrepararFuentes();
        float[] vols = new float[capas.Length];
        for (int i = 0; i < capas.Length; i++)
        {
            AudioSource f = capas[i];
            vols[i] = f != null ? f.volume : 0f;
        }
        return vols;
    }

    // Restaura los volúmenes de las capas desde un arreglo. Si 'duracion' > 0, usa fade.
    public void RestaurarVolumenesCapas(float[] volumenes, float duracion = 0f)
    {
        if (volumenes == null) return;
        PrepararFuentes();

        int limite = Mathf.Min(capas.Length, volumenes.Length);
        for (int i = 0; i < limite; i++)
        {
            // Si existe un snapshot de flags tomado al morir, y la snapshot indica
            // que la capa estaba marcada como temporal (1), entonces NO restauramos
            // esa capa porque su estado actual proviene de triggers y no debe
            // sobrescribirse automáticamente.
            if (capaTemporalesSnapshotAlMorir != null && i < capaTemporalesSnapshotAlMorir.Length && capaTemporalesSnapshotAlMorir[i] == 1)
            {
                continue;
            }

            float v = Mathf.Clamp01(volumenes[i]);
            if (duracion > 0f)
            {
                FadeCapa(i, v, duracion);
            }
            else
            {
                SetVolumenCapa(i, v);
            }
        }

        // Limpiar snapshot luego de intentar restaurar.
        capaTemporalesSnapshotAlMorir = null;
    }

    private IEnumerator FadeCapaCoroutine(int indice, float volumenObjetivo, float duracion)
    {
        if (capas == null || indice < 0 || indice >= capas.Length)
        {
            yield break;
        }

        AudioSource fuente = capas[indice];
        if (fuente == null)
        {
            yield break;
        }

        float volumenInicial = fuente.volume;
        float tiempo = 0f;

        if (duracion <= 0f)
        {
            fuente.volume = Mathf.Clamp01(volumenObjetivo);
            // Limpiar referencia a coroutine si corresponde.
            if (capaFadeCoroutines != null && indice >= 0 && indice < capaFadeCoroutines.Length)
            {
                capaFadeCoroutines[indice] = null;
            }
            yield break;
        }

        if (fuente.clip != null && !fuente.isPlaying && volumenObjetivo > 0f)
        {
            fuente.Play();
        }

        while (tiempo < duracion)
        {
            tiempo += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(tiempo / duracion);
            fuente.volume = Mathf.Lerp(volumenInicial, Mathf.Clamp01(volumenObjetivo), t);
            yield return null;
        }

        fuente.volume = Mathf.Clamp01(volumenObjetivo);

        // No detenemos la fuente al llegar a 0 de volumen: mantenemos la reproducción en silencio
        // para evitar reinicios al volver a subir el volumen. Si se desea detener completamente,
        // se puede usar `DetenerTodasLasCapas()` o detener la fuente manualmente.

        // Limpiar referencia a coroutine al finalizar.
        if (capaFadeCoroutines != null && indice >= 0 && indice < capaFadeCoroutines.Length)
        {
            capaFadeCoroutines[indice] = null;
        }
    }

    private void PrepararFuentes()
    {
        // Asegurar que el array de capas tenga entre 5 y 8 elementos.
        if (capas == null || capas.Length < 5 || capas.Length > 8)
        {
            int newLen = 5;
            if (capas != null)
            {
                newLen = Mathf.Clamp(capas.Length, 5, 8);
            }

            AudioSource[] nuevasCapas = new AudioSource[newLen];
            if (capas != null)
            {
                int limite = Mathf.Min(capas.Length, nuevasCapas.Length);
                for (int index = 0; index < limite; index++)
                {
                    nuevasCapas[index] = capas[index];
                }
            }

            capas = nuevasCapas;
        }

        for (int index = 0; index < capas.Length; index++)
        {
            if (capas[index] == null)
            {
                capas[index] = CrearFuente("CapaMusica_" + (index + 1), true);
            }

            ConfigurarFuenteMusica(capas[index]);
        }

        if (sfxSource == null)
        {
            sfxSource = CrearFuente("SFX", false);
        }

        ConfigurarFuenteSfx(sfxSource);
    }

    private AudioSource CrearFuente(string nombre, bool enBucle)
    {
        GameObject objetoFuente = new GameObject(nombre);
        objetoFuente.transform.SetParent(transform, false);

        AudioSource fuente = objetoFuente.AddComponent<AudioSource>();
        fuente.playOnAwake = false;
        fuente.loop = enBucle;
        fuente.spatialBlend = 0f;
        return fuente;
    }

    private void ConfigurarFuenteMusica(AudioSource fuente)
    {
        if (fuente == null)
        {
            return;
        }

        fuente.playOnAwake = false;
        fuente.loop = true;
        fuente.spatialBlend = 0f;
    }

    private void ConfigurarFuenteSfx(AudioSource fuente)
    {
        if (fuente == null)
        {
            return;
        }

        fuente.playOnAwake = false;
        fuente.loop = false;
        fuente.spatialBlend = 0f;
    }

    private AudioSource ObtenerCapa(int indiceCapa)
    {
        PrepararFuentes();

        if (indiceCapa < 0 || indiceCapa >= capas.Length)
        {
            return null;
        }

        return capas[indiceCapa];
    }
}
