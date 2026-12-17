using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
public class cshWindStreaks : MonoBehaviour
{
    [SerializeField] private cshFireTraining trainingUi;
    [SerializeField] private Transform viewAnchor;
    [SerializeField] private Material lineMaterial;

    [Min(1)] public int maxStreaks = 8;
    [Min(0.02f)] public float spawnInterval = 0.23f;
    [Min(0f)] public float windSpeed = 2.1f;
    [Min(0.001f)] public float lineWidth = 0.013f;
    public Vector2 spawnDepth = new Vector2(2.4f, 5f);
    public Vector2 streakLength = new Vector2(0.4f, 1f);
    public Vector2 streakLifetime = new Vector2(0.9f, 1.35f);
    public Color streakColor = new Color(0.89f, 0.96f, 1f, 0.38f);

    private const int LinePointCount = 7;
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private readonly Vector3[] linePoints = new Vector3[LinePointCount];
    private Streak[] streaks;
    private MaterialPropertyBlock lineProperties;
    private float spawnTimer;

    private struct Streak
    {
        public LineRenderer Line;
        public Vector3 Head;
        public float Age;
        public float Lifetime;
        public float Length;
        public float Bend;
    }

    // 씬 시작 때 바람 선에 재사용할 렌더러와 투명도 설정을 준비한다.
    private void Awake()
    {
        if (!lineMaterial)
            return;

        lineProperties = new MaterialPropertyBlock();
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(1f, 0.62f),
                new GradientAlphaKey(0f, 1f)
            });

        streaks = new Streak[Mathf.Max(1, maxStreaks)];
        for (int i = 0; i < streaks.Length; i++)
        {
            GameObject streakObject = new GameObject("Wind Streak");
            streakObject.transform.SetParent(transform, false);
            LineRenderer line = streakObject.AddComponent<LineRenderer>();
            line.enabled = false;
            line.sharedMaterial = lineMaterial;
            line.useWorldSpace = true;
            line.alignment = LineAlignment.View;
            line.positionCount = LinePointCount;
            line.widthMultiplier = lineWidth;
            line.colorGradient = gradient;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            streaks[i].Line = line;
        }
    }

    // 현재 월드 바람 방향으로 선을 이동시키고 시야 앞에 새 선을 만든다.
    private void LateUpdate()
    {
        if (streaks == null)
            return;

        Vector3 wind = trainingUi ? trainingUi.windDirection : Vector3.zero;
        wind.y = 0f;
        if (!trainingUi || !trainingUi.useWind || !viewAnchor || wind.sqrMagnitude < 0.0001f)
        {
            if (spawnTimer > 0f)
                ClearStreaks();
            return;
        }

        Vector3 direction = wind.normalized;
        float deltaTime = Time.deltaTime;
        for (int i = 0; i < streaks.Length; i++)
            AdvanceStreak(ref streaks[i], direction, deltaTime);

        spawnTimer -= deltaTime;
        if (spawnTimer > 0f)
            return;

        for (int i = 0; i < streaks.Length; i++)
        {
            if (streaks[i].Line.enabled)
                continue;

            SpawnStreak(ref streaks[i], direction);
            break;
        }

        spawnTimer = spawnInterval * Random.Range(0.75f, 1.25f);
    }

    // 효과가 비활성화되면 남아 있는 선을 바로 숨긴다.
    private void OnDisable()
    {
        if (streaks != null)
            ClearStreaks();
    }

    // 시야 앞의 서로 다른 깊이·높이에 선을 만들고 길이와 곡률을 정한다.
    private void SpawnStreak(ref Streak streak, Vector3 direction)
    {
        float depth = Random.Range(spawnDepth.x, spawnDepth.y);
        float side = Random.Range(0.24f, 0.76f) * (Random.value < 0.5f ? -1f : 1f);
        float height = Random.Range(-0.32f, 0.34f);
        streak.Head = viewAnchor.position + viewAnchor.forward * depth
            + viewAnchor.right * (depth * side) + viewAnchor.up * (depth * height);
        streak.Length = Random.Range(streakLength.x, streakLength.y);
        streak.Bend = Random.Range(-0.085f, 0.085f);
        streak.Lifetime = Mathf.Max(0.01f, Random.Range(streakLifetime.x, streakLifetime.y));
        streak.Age = 0f;
        DrawStreak(streak, direction, 0f);
        streak.Line.enabled = true;
    }

    // 선을 월드 바람 방향으로 전진시키고 수명에 따라 서서히 나타나고 사라지게 한다.
    private void AdvanceStreak(ref Streak streak, Vector3 direction, float deltaTime)
    {
        if (!streak.Line.enabled)
            return;

        streak.Age += deltaTime;
        if (streak.Age >= streak.Lifetime)
        {
            streak.Line.enabled = false;
            return;
        }

        streak.Head += direction * (windSpeed * deltaTime);
        float progress = streak.Age / streak.Lifetime;
        float opacity = Mathf.Clamp01(progress / 0.18f) * Mathf.Clamp01((1f - progress) / 0.28f);
        DrawStreak(streak, direction, opacity);
    }

    // 한 줄의 점들을 배치해 꼬리만 살짝 휘게 하고 현재 투명도를 적용한다.
    private void DrawStreak(Streak streak, Vector3 direction, float opacity)
    {
        for (int i = 0; i < linePoints.Length; i++)
        {
            float tail = 1f - i / (float)(linePoints.Length - 1);
            linePoints[i] = streak.Head - direction * (streak.Length * tail)
                + Vector3.up * (streak.Bend * tail * tail);
        }

        streak.Line.SetPositions(linePoints);
        Color color = streakColor;
        color.a *= opacity;
        lineProperties.SetColor(BaseColorId, color);
        streak.Line.SetPropertyBlock(lineProperties);
    }

    // 선을 모두 숨기고 바람이 다시 켜지면 곧바로 생성할 수 있게 한다.
    private void ClearStreaks()
    {
        foreach (Streak streak in streaks)
            streak.Line.enabled = false;

        spawnTimer = 0f;
    }
}
