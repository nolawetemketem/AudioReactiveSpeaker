using UnityEngine;

// Adventure Time music video. Same speaker grid and spectrum as ReactiveSpeaker,
// plus a choreography timed to "Movie Filming Time":
//
//   0.00s  shapes float in a cloud, twisting with the overall amplitude
//   2.75s  cloud explodes outward
//   then   shapes fly in and form the speaker
//   28.8s  speaker breathes apart and back together
//   33.0s  speaker re-forms with rainbow colors until the end (75.5s color freeze)
public class AdventureTimeSpeaker : MonoBehaviour
{
    [Header("Audio")]
    [Tooltip("Where the spectrum comes from. Defaults to a SpectrumSource on this object.")]
    public SpectrumSource source;
    public FrequencyScale frequencyScale = FrequencyScale.Mel;
    public float scale = 10f;
    public float minLogHz = 20f;

    [Header("Visuals")]
    public GameObject prefab;
    public Material shapeMaterial;
    public GameObject parent;
    public int size = 25;

    [Header("Timeline (seconds)")]
    public float explodeAt = 2.75f;
    public float breatheAt = 28.8f;
    public float reformAt = 33f;
    public float freezeColorsAt = 75.5f;

    int rowCount, colCount;
    Vector3[][] floatPositions, speakerPositions, expandTargets, scaleA, scaleB;
    GameObject[][] shapes;
    Renderer[][] shapesRenderers;
    Quaternion[][] rotationA;
    Color[][][] colors;

    Quaternion targetRotation;
    System.Random rand = new System.Random();
    FrequencyMap map;

    bool positionsSet = false;
    bool speakerStart = false, speakerFormed = false, speakerFormed2 = false;
    bool expanded = false, expanded2 = false;
    float speakerStartTime = 0f;
    float time = 0f;

    void Start()
    {
        if (source == null) source = GetComponent<SpectrumSource>();
        if (parent == null) parent = gameObject;
        targetRotation = Quaternion.identity;
        InitShapes();
    }

    void Update()
    {
        time = Time.time;
        map = SpeakerGrid.EnsureMap(map, source, size, minLogHz);

        if (!speakerFormed)
        {
            AudioReactive();
            if (!expanded)
            {
                if (time >= explodeAt) Expand(explodeAt, .147f);
            }
            else
            {
                if (speakerStart)
                {
                    speakerStartTime = time;
                    speakerStart = false;
                }
                FormSpeaker(speakerStartTime, .21f);
            }
        }
        else
        {
            if (time < reformAt)
            {
                if (time < breatheAt) AnimateSpeaker();
                else Expand2(breatheAt, .15f);
            }
            else
            {
                if (!speakerFormed2) FormSpeaker(reformAt, 1f);
                else AnimateSpeaker();
            }
        }
    }

    void InitShapes()
    {
        rowCount = SpeakerGrid.RowCount(size);
        colCount = SpeakerGrid.ColCount(size);

        shapes = new GameObject[rowCount][];
        shapesRenderers = new Renderer[rowCount][];
        speakerPositions = new Vector3[rowCount][];
        colors = new Color[rowCount][][];
        floatPositions = new Vector3[rowCount][];
        rotationA = new Quaternion[rowCount][];
        scaleA = new Vector3[rowCount][];
        scaleB = new Vector3[rowCount][];
        expandTargets = new Vector3[rowCount][];

        for (int row = 0; row < rowCount; row++)
        {
            shapes[row] = new GameObject[colCount];
            shapesRenderers[row] = new Renderer[colCount];
            speakerPositions[row] = new Vector3[colCount];
            colors[row] = new Color[colCount][];
            floatPositions[row] = new Vector3[colCount];
            rotationA[row] = new Quaternion[colCount];
            scaleA[row] = new Vector3[colCount];
            scaleB[row] = new Vector3[colCount];
            expandTargets[row] = new Vector3[colCount];

            for (int col = 0; col < colCount; col++)
            {
                shapes[row][col] = Instantiate(prefab);

                // Random colors double as a random position / rotation / scale.
                colors[row][col] = new Color[4];
                for (int k = 0; k < 4; k++)
                    colors[row][col][k] = new Color((float)rand.NextDouble(), (float)rand.NextDouble(), (float)rand.NextDouble(), (float)rand.NextDouble());

                Color c0 = colors[row][col][0], c1 = colors[row][col][1], c3 = colors[row][col][3];
                shapes[row][col].transform.position = new Vector3(5f * (c0.r - 0.5f), 5f * (c0.g - 0.5f), 5f * (c0.b - 0.5f));
                shapes[row][col].transform.rotation = Quaternion.Euler(720 * c1.r - 360, 720 * c1.g - 360, 720 * c1.b - 360);
                shapes[row][col].transform.localScale = new Vector3(0.75f * (c3.r + 0.5f), 0.75f * (c3.g + 0.2f), 0.75f * c3.b + .5f);

                float radius = SpeakerGrid.Radius(SpeakerGrid.Cell(row, col, rowCount, colCount));
                float colorHue = Mathf.Sin(radius * (2 * Mathf.PI / (size * 1.2f)) - Mathf.PI / 2) + 2f;
                colors[row][col][2] = Color.HSVToRGB(colorHue, 100f, colorHue);

                shapes[row][col].transform.parent = parent.transform;
                shapesRenderers[row][col] = shapes[row][col].GetComponent<Renderer>();
                shapesRenderers[row][col].material = shapeMaterial;
                shapesRenderers[row][col].material.color = colors[row][col][2];
            }
        }
    }

    // Floating cloud: twist and stretch with the overall loudness.
    void AudioReactive()
    {
        float amp = source != null && source.HasData ? source.Amplitude : 0f;

        for (int row = 0; row < rowCount; row++)
        {
            for (int col = 0; col < colCount; col++)
            {
                Transform t = shapes[row][col].transform;
                t.localScale = new Vector3(1f + amp, t.localScale.y, t.localScale.z);
                t.rotation *= Quaternion.Euler(amp, 1f, 1f);
            }
        }
    }

    // Explode outward to random far-away points.
    void Expand(float expandStartTime, float speed)
    {
        float lerpFraction = Mathf.Clamp01((time - expandStartTime) * speed);
        LerpToRandomTargets(lerpFraction);

        if (lerpFraction >= .95f && !expanded)
        {
            expanded = true;
            positionsSet = false;
            speakerStart = true;
        }
    }

    // Breathe apart and back together (sine in / out).
    void Expand2(float expandStartTime, float speed)
    {
        float lerpFraction = .5f * Mathf.Sin((time - expandStartTime) * speed) + .5f;
        LerpToRandomTargets(lerpFraction);

        if (lerpFraction < 0 && !expanded2)
        {
            expanded2 = true;
            positionsSet = false;
        }
    }

    void LerpToRandomTargets(float lerpFraction)
    {
        for (int row = 0; row < rowCount; row++)
        {
            for (int col = 0; col < colCount; col++)
            {
                if (!positionsSet)
                {
                    floatPositions[row][col] = shapes[row][col].transform.position;
                    expandTargets[row][col] = new Vector3(50f * Random.Range(-1f, 1f), 50f * Random.Range(-1f, 1f), 50f * Random.Range(-1f, 1f));
                }
                shapes[row][col].transform.position = Vector3.Lerp(floatPositions[row][col], expandTargets[row][col], lerpFraction);
            }
        }
        positionsSet = true;
    }

    // Fly every shape into its spot on the speaker grid.
    void FormSpeaker(float toSpeakerTime, float speed)
    {
        float lerpFraction = .5f * Mathf.Sin((time - toSpeakerTime) * speed) + .5f;

        for (int row = 0; row < rowCount; row++)
        {
            for (int col = 0; col < colCount; col++)
            {
                if (!positionsSet)
                {
                    floatPositions[row][col] = shapes[row][col].transform.position;
                    rotationA[row][col] = shapes[row][col].transform.rotation;

                    Vector2Int cell = SpeakerGrid.Cell(row, col, rowCount, colCount);
                    speakerPositions[row][col] = new Vector3(cell.x, cell.y, 10f);

                    float radius = SpeakerGrid.Radius(cell);
                    float scaleOfShape = 4f * (Mathf.Sin(radius * (2 * Mathf.PI / (size * 1.2f)) - Mathf.PI / 2) + 1) + 1.5f;

                    scaleA[row][col] = shapes[row][col].transform.localScale;
                    scaleB[row][col] = new Vector3(scaleOfShape * .3f, scaleOfShape * .3f, .1f);
                }
                shapes[row][col].transform.localScale = Vector3.Lerp(scaleA[row][col], scaleB[row][col], lerpFraction);
                shapes[row][col].transform.position = Vector3.Lerp(floatPositions[row][col], speakerPositions[row][col], lerpFraction);
                shapes[row][col].transform.rotation = Quaternion.Slerp(rotationA[row][col], targetRotation, lerpFraction);
            }
        }
        positionsSet = true;

        if (lerpFraction >= .99f)
        {
            if (!speakerFormed)
            {
                speakerFormed = true;
                positionsSet = false;
            }
            else if (!speakerFormed2)
            {
                speakerFormed2 = true;
                positionsSet = false;
            }
        }
    }

    void AnimateSpeaker()
    {
        for (int row = 0; row < rowCount; row++)
        {
            for (int col = 0; col < colCount; col++)
            {
                Vector2Int cell = SpeakerGrid.Cell(row, col, rowCount, colCount);
                float radius = SpeakerGrid.Radius(cell);

                float z = 10f;
                if (map != null) z -= SpeakerGrid.Displacement(source, map, frequencyScale, radius, scale);
                shapes[row][col].transform.position = new Vector3(cell.x, cell.y, z);

                float scaleOfRotation = 15 * (Mathf.Sin(time + radius * (2 * Mathf.PI / (size * 1.2f)) - Mathf.PI / 2) + 1) + 1.5f;
                shapes[row][col].transform.rotation = Quaternion.Euler(time * scaleOfRotation, 0, Time.time * scaleOfRotation);

                if (time < freezeColorsAt)
                {
                    float colorHue = !speakerFormed2
                        ? (radius / size) * Mathf.Sin(Mathf.PI / 2 * Time.time) + .05f
                        : Mathf.Sin(Time.time + radius * (2 * Mathf.PI / (size * 1.2f)) - Mathf.PI / 2) + 2f;

                    colors[row][col][2] = Color.HSVToRGB(colorHue, 100f, colorHue);
                    shapesRenderers[row][col].material.color = colors[row][col][2];
                }
            }
        }
    }
}
