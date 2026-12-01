using UnityEngine;

// A grid of shapes shaped like a speaker cone. Each ring reacts to one
// frequency band of the SpectrumSource: the center plays the highs, the
// outside plays the lows. Works with any source (a song or live input).
public class ReactiveSpeaker : MonoBehaviour
{
    [Header("Audio")]
    [Tooltip("Where the spectrum comes from. Defaults to a SpectrumSource on this object.")]
    public SpectrumSource source;
    public FrequencyScale frequencyScale = FrequencyScale.Mel;
    [Tooltip("How strongly the spectrum pushes shapes toward the camera.")]
    public float scale = 10f;
    [Tooltip("Lowest frequency used for the log-scale mapping.")]
    public float minLogHz = 20f;

    [Header("Visuals")]
    public GameObject prefab;
    public Material shapeMaterial;
    public GameObject parent;
    [Tooltip("Size of the grid (number of shapes from center to edge).")]
    public int size = 25;
    public float depth = 10f;

    int rowCount, colCount;
    GameObject[][] shapes;
    FrequencyMap map;

    void Start()
    {
        if (source == null) source = GetComponent<SpectrumSource>();
        if (parent == null) parent = gameObject;
        InitShapes();
    }

    void Update()
    {
        map = SpeakerGrid.EnsureMap(map, source, size, minLogHz);
        AnimateSpeaker();
    }

    void InitShapes()
    {
        rowCount = SpeakerGrid.RowCount(size);
        colCount = SpeakerGrid.ColCount(size);
        shapes = new GameObject[rowCount][];

        for (int row = 0; row < rowCount; row++)
        {
            shapes[row] = new GameObject[colCount];

            for (int col = 0; col < colCount; col++)
            {
                Vector2Int cell = SpeakerGrid.Cell(row, col, rowCount, colCount);
                float radius = SpeakerGrid.Radius(cell);

                // Rings of larger and smaller shapes radiating from the center.
                float scaleOfShape = 1.5f * Mathf.Sin(radius * (2 * Mathf.PI / (size * 2f)) - Mathf.PI / 4) + 1.5f;
                float colorHue = Mathf.Sin(radius * (2 * Mathf.PI / (size * 1.2f)) - Mathf.PI / 2) + 2f;

                GameObject shape = Instantiate(prefab);
                shape.transform.position = new Vector3(cell.x, cell.y, depth);
                shape.transform.localScale = new Vector3(scaleOfShape * .3f, scaleOfShape * .3f, .05f);
                shape.transform.parent = parent.transform;

                Renderer shapeRenderer = shape.GetComponent<Renderer>();
                shapeRenderer.material = shapeMaterial;
                shapeRenderer.material.color = Color.HSVToRGB(colorHue, 1f, 1f);

                shapes[row][col] = shape;
            }
        }
    }

    void AnimateSpeaker()
    {
        if (map == null) return;

        for (int row = 0; row < rowCount; row++)
        {
            for (int col = 0; col < colCount; col++)
            {
                Vector2Int cell = SpeakerGrid.Cell(row, col, rowCount, colCount);
                float radius = SpeakerGrid.Radius(cell);

                float z = depth - SpeakerGrid.Displacement(source, map, frequencyScale, radius, scale);

                // A wave of rotation speed that travels outward over time.
                float scaleOfRotation = 15 * (Mathf.Sin(Time.time + radius * (2 * Mathf.PI / (size * 1.2f)) - Mathf.PI / 2) + 1) + 1.5f;

                Transform t = shapes[row][col].transform;
                t.position = new Vector3(cell.x, cell.y, z);
                t.rotation = Quaternion.Euler(Time.time * scaleOfRotation, 0, Time.time * scaleOfRotation);
            }
        }
    }
}
