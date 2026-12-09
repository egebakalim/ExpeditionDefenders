using UnityEngine;

[CreateAssetMenu(fileName = "ET_NewTheme", menuName = "Expedition Defenders/Environment Theme")]
public sealed class EnvironmentTheme : ScriptableObject
{
    [SerializeField] private string displayName;
    [SerializeField] private Material groundMaterial;
    [SerializeField] private Material roadMaterial;
    [SerializeField] private Material boundaryMaterial;
    [SerializeField] private Color roadEdgeColor = new Color(.8f, .8f, .8f);
    [SerializeField, Range(0, .2f)] private float terrainVariation = .07f;
    [Header("Collider-free art; obstacle footprints belong to the map generator")]
    [SerializeField] private GameObject[] blockingVisuals;
    [SerializeField] private GameObject[] decorations;
    [SerializeField] private GameObject[] framingVisuals;
    [SerializeField, Range(0, 800)] private int decorationCount = 280;
    [SerializeField] private Vector2 decorationScale = new Vector2(.7f, 1.25f);
    [SerializeField, Range(0, 100)] private int framingCount = 52;
    [SerializeField] private Vector2 framingScale = new Vector2(2, 3.5f);
    [Header("Presentation")]
    [SerializeField] private Color ambientSky = new Color(.7f, .8f, .8f);
    [SerializeField] private Color ambientEquator = new Color(.5f, .6f, .55f);
    [SerializeField] private Color ambientGround = new Color(.3f, .35f, .3f);
    [SerializeField] private Color sunlight = new Color(1, .96f, .86f);
    [SerializeField] private Color background = new Color(.6f, .75f, .8f);
    [SerializeField] private Color masonryTint = Color.white;
    [SerializeField] private GameObject endpointDressing;
    [SerializeField] private ParticleSystem atmosphere;
    [SerializeField] private float atmosphereHeight = 7;

    public string DisplayName => displayName;
    public Material GroundMaterial => groundMaterial;
    public Material RoadMaterial => roadMaterial;
    public Material BoundaryMaterial => boundaryMaterial;
    public Color RoadEdgeColor => roadEdgeColor;
    public float TerrainVariation => terrainVariation;
    public GameObject[] BlockingVisuals => blockingVisuals;
    public GameObject[] Decorations => decorations;
    public GameObject[] FramingVisuals => framingVisuals;
    public int DecorationCount => Mathf.Clamp(decorationCount, 0, 800);
    public Vector2 DecorationScale => decorationScale;
    public int FramingCount => Mathf.Clamp(framingCount, 0, 100);
    public Vector2 FramingScale => framingScale;
    public Color AmbientSky => ambientSky;
    public Color AmbientEquator => ambientEquator;
    public Color AmbientGround => ambientGround;
    public Color Sunlight => sunlight;
    public Color Background => background;
    public Color MasonryTint => masonryTint;
    public GameObject EndpointDressing => endpointDressing;
    public ParticleSystem Atmosphere => atmosphere;
    public float AtmosphereHeight => atmosphereHeight;
}
