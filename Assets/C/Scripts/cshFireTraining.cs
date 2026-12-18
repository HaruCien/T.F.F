using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// 훈련 진행: 단계 체크리스트, 남은 불, 타이머, 팁, 점수, 결과지
// 연결 함수 이름은 회의에서 정한 그대로 (A: 핀, 분사 / B: 불 꺼짐, 번짐 / 누구나: ShowMessage)
// 점수는 조장님 안(시간, 거리, 바람, 번짐) + 내 안(조준, 쓸기, 핀 순서). 수식은 Docs/점수_규칙.md
public class cshFireTraining : MonoBehaviour
{
    private const float SweepSampleDistance = 1f;
    // 소화기 사용 순서대로 진행
    enum Step { GrabExtinguisher, AimAndSpray, Sweep, Result }

    // 화면은 3D 클립보드 위 종이 점검표. 진행 중엔 단계 체크리스트, 끝나면 같은 종이가 결과지로 바뀜
    [Header("UI 연결: 공통 (Inspector에서 드래그)")]
    public TextMeshProUGUI titleText;      // 결과 때 '점검표' → '결과'로 바꿈
    public TextMeshProUGUI dateText;       // 진짜 서류처럼 오늘 날짜

    [Header("UI 연결: 진행 중")]
    public GameObject mainGroup;           // 결과 때 숨김
    [Tooltip("단계 3줄 순서대로 (핀 뽑기, 조준하고 누르기, 쓸기)")]
    public TextMeshProUGUI[] stepLabels;
    public GameObject[] stepHighlights;    // 지금 할 일 형광펜
    public GameObject[] stepChecks;        // 끝난 일 체크 표시
    public TextMeshProUGUI fireCountText;
    public TextMeshProUGUI timerText;
    public GameObject tipPanel;
    public TextMeshProUGUI tipText;
    [Tooltip("팁 메모 왼쪽 그림. 글보다 그림이 VR에서 먼저 눈에 들어옴")]
    public UnityEngine.UI.Image tipIcon;
    public Sprite iconPin, iconAim, iconSweep, iconWind;

    [Header("UI 연결: 결과")]
    public GameObject resultGroup;
    [SerializeField] private Button restartButton;
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI timeText;
    [Tooltip("잘한 것 스티커. 코드로 만들지 않고 미리 놓아둔 칸을 켜고 끔")]
    public GameObject[] goodStickers;
    public TextMeshProUGUI[] goodStickerTexts;
    [Tooltip("다음엔 이것만: 감점 큰 순서대로 이 칸 수만큼 보여줌")]
    public GameObject[] fixRows;
    public TextMeshProUGUI[] fixNameTexts;
    public TextMeshProUGUI[] fixMsgTexts;
    public TextMeshProUGUI[] fixValueTexts;
    public TextMeshProUGUI otherText;      // 나머지 작은 감점 한 줄
    public GameObject passStamp;           // '이수' 도장
    public GameObject retrainStamp;        // '재훈련' 도장

    [Header("소리 (안내판에서 남)")]
    [Tooltip("안내판에 붙은 AudioSource. 3D 소리라 판 쪽에서 들려서 어디를 봐야 할지 알려줌")]
    public AudioSource sfx;
    public AudioClip sndCheck;             // 단계 끝나서 체크될 때
    public AudioClip sndTip;               // 팁 메모 뜰 때
    public AudioClip sndPaper;             // 결과지 줄 하나씩 나올 때
    public AudioClip sndStamp;             // 도장 찍힐 때

    [Header("색")]
    public Color stepTextColor = new Color(0.11f, 0.16f, 0.25f);
    public Color stepDoneTextColor = new Color(0.55f, 0.53f, 0.49f);

    [Header("불")]
    [Tooltip("처음부터 타고 있는 불 개수 (번져서 켜지는 불은 OnFireSpread로 자동 추가)")]
    public int startFireCount = 3;

    [Header("바람")]
    public bool useWind = true;
    [Tooltip("바람이 '불어가는' 방향. B의 바람 연기도 이 값을 쓰도록 맞추기")]
    public Vector3 windDirection = new Vector3(1f, 0f, 0f);
    [Tooltip("분사 방향과 바람 방향의 내적이 이 값보다 작으면 맞바람 (-1 = 완전 반대)")]
    [Range(-1f, 0f)] public float headwindThreshold = -0.3f;
    [Tooltip("켜면 시작할 때마다 바람 방향을 무작위로 정함. 매번 같은 자리에서 뿌리면 외워서 끝나니까")]
    public bool randomizeWind = true;
    [Tooltip("야외 Wind Zone. 무작위로 정한 방향으로 같이 돌려서 연기도 그쪽으로 흐르게 함 (비워도 됨)")]
    public WindZone windZone;
    [Tooltip("깃발 회전축(FlagPivot). 천이 바람 불어가는 쪽으로 펄럭이게 같이 돌림 (비워도 됨)")]
    public Transform windFlag;

    [Header("점수: 조장님 안")]
    public float startScore = 100f;
    [Tooltip("목표 시간(초). 넘기면 감점 시작")]
    public float targetTime = 60f;
    public float timePenaltyPerSec = 1f;
    public float maxTimePenalty = 30f;
    public float minDistance = 1.5f;
    [Tooltip("SphereCast가 3m라 이보다 멀면 아예 안 맞음 → 그때는 '조준'에서 깎임")]
    public float maxDistance = 3f;
    public float distancePenaltyPerSec = 2f;
    public float windPenaltyPerSec = 2f;
    public float spreadPenalty = 10f;

    [Header("점수: 내 안")]
    [Tooltip("명중률 0%일 때 감점 (내 안 조준 배점 20). 명중률만큼 줄어듦")]
    public float aimPenaltyMax = 20f;
    [Tooltip("쓸기 배점 (내 안 10). 0으로 하면 쓸기 점수 끔")]
    public float sweepPenaltyMax = 10f;
    [Tooltip("분사 1초당 필요한 최소 왕복 횟수")]
    [Min(0f)] public float sweepTargetHz = 0.5f;
    [Min(0.01f)] public float sweepMinTravel = 0.1f;
    [Min(0f)] public float sweepReversalTravel = 0.05f;
    [Tooltip("핀 안 뽑고 트리거 누른 적 있으면 감점 (내 안 절차 2점)")]
    public float pinOrderPenalty = 2f;

    [Header("리포트")]
    [Tooltip("이 점수 이상이면 '이수'")]
    public float passScore = 70f;
    [Tooltip("감점이 이 값보다 작으면 '잘한 점'으로 표시")]
    public float goodThreshold = 1f;
    [Tooltip("항목이 하나씩 나타나는 간격(초)")]
    public float rowInterval = 0.25f;
    [Tooltip("총점 숫자가 올라가는 시간(초)")]
    public float countUpTime = 0.8f;

    [Header("팁")]
    public float tipDuration = 4f;
    [Tooltip("같은 팁은 이 시간(초) 안에 다시 안 띄움")]
    public float sameTipInterval = 3f;
    [Tooltip("불에 계속 안 맞고 이 시간(초)이 지나면 조준 팁")]
    public float missTimeBeforeTip = 1.5f;
    [Tooltip("불에 맞히면서 이 시간(초) 동안 안 쓸면 쓸기 팁")]
    public float noSweepTimeBeforeTip = 3f;

    [Header("테스트")]
    [Tooltip("키보드 1~0으로 A, B 호출을 흉내 냄. 최종 빌드 전에 꼭 해제!")]
    public bool debugKeys = true;

    Step step;
    private OVRCameraRig restartCameraRig;
    private Camera restartMouseCamera;
    private bool restartRequested;
    int remainingFires;
    float elapsed;
    float tipHideTime;
    float missTimer;
    int tipCount;

    // 감점 재료
    float distanceTime;         // 불에 맞았는데 적정 거리 밖이던 시간
    float headwindTime;
    int spreadCount;
    bool pinOrderMiss;
    float sprayTime, hitTime;   // 명중률 = hitTime / sprayTime
    int sweepRoundTrips;
    float noSweepTimer;

    // 쓸기 판정용: 처음 각도 기준으로 좌우 몇 도인지 추적
    bool hasSweepReference;
    bool swingCounted;
    int pendingSweepDirection;
    Vector3 sweepReferencePoint, sweepRight;
    float swingStart, swingExtreme;
    int swingDir;               // 1 오른쪽, -1 왼쪽, 0 아직 모름

    readonly Dictionary<string, float> lastTipTime = new Dictionary<string, float>();

    // 다른 스크립트(바람 줄기, 깃발 흔들기)가 Start에서 값을 읽기 전에 방향을 먼저 정해야 해서 Awake에서 함
    void Awake()
    {
        if (!useWind || !randomizeWind) return;

        windDirection = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;

        if (windZone) windZone.transform.rotation = Quaternion.LookRotation(windDirection);

        if (windFlag)
        {
            // 천이 지금 뻗어 있는 방향을 재서, 그 방향이 바람 불어가는 쪽이 되도록 깃발만 돌림
            Renderer cloth = windFlag.GetComponentInChildren<Renderer>();
            if (cloth)
            {
                Vector3 clothDir = cloth.bounds.center - windFlag.position;
                clothDir.y = 0f;
                if (clothDir.sqrMagnitude > 0.0001f)
                    windFlag.rotation = Quaternion.FromToRotation(clothDir.normalized, windDirection) * windFlag.rotation;
            }
        }
    }

    void Start()
    {
        remainingFires = startFireCount;
        dateText.text = System.DateTime.Now.ToString("yyyy. MM. dd");
        tipPanel.SetActive(false);
        resultGroup.SetActive(false);
        mainGroup.SetActive(true);
        UpdateFireCount();
        SetStep(Step.GrabExtinguisher);
    }

    void Update()
    {
        if (step == Step.Result)
        {
            UpdateRestartButton();
            return;
        }

        elapsed += Time.deltaTime;
        timerText.text = "경과 " + MinSec(elapsed);
        if (tipPanel.activeSelf && Time.time >= tipHideTime)
            tipPanel.SetActive(false);

        if (debugKeys) HandleDebugKeys();
    }

    // ---- 연결 함수 ----

    // [A] 안전핀이 뽑혔을 때
    public void OnPinRemoved()
    {
        if (step == Step.GrabExtinguisher) SetStep(Step.AimAndSpray);
    }

    public void OnPinPullBlocked()
    {
        if (step == Step.GrabExtinguisher)
            ShowTip("몸통을 잡고 핀을 분리하세요", null, false, iconPin);
    }

    // [A] 트리거를 누를 때마다. 핀을 안 뽑았어도 불러줘야 핀 순서 감점이 됨
    public void OnSprayStart()
    {
        if (step == Step.GrabExtinguisher)
        {
            pinOrderMiss = true;
            ShowTip("안전핀을 먼저 뽑으세요", "핀이 꽂혀 있으면 손잡이가 안 눌려요", false, iconPin);
            return;
        }
        missTimer = 0f;
        hasSweepReference = false;
        if (step == Step.AimAndSpray) SetStep(Step.Sweep);
    }

    // [A] 분사 중 매 프레임. 안 맞으면 distance = -1
    public void OnSpraying(Vector3 sprayDir, bool hitFire, float distance)
    {
        OnSpraying(sprayDir, hitFire, distance, Vector3.zero);
    }

    public void OnSpraying(Vector3 sprayDir, bool hitFire, float distance, Vector3 sprayOrigin)
    {
        if (step == Step.Result || step == Step.GrabExtinguisher) return;
        float dt = Time.deltaTime;
        sprayTime += dt;
        bool hasFireContact = hitFire && distance >= 0f;
        TrackSweep(sprayOrigin, sprayDir);

        // 팁은 한 번에 하나만. 떠 있는 동안 새 분사 팁을 안 띄워야 여러 조건이 겹쳐도 번갈아 보임
        if (hasFireContact)
        {
            hitTime += dt;
            missTimer = 0f;
            if (distance < minDistance)
            {
                distanceTime += dt;
                ShowTip("조금 뒤로 물러나세요", "너무 가까우면 화상 위험이 있어요", true);
            }
            else if (distance > maxDistance)
            {
                distanceTime += dt;
                ShowTip("조금 더 다가가세요", "약제가 불까지 잘 안 닿아요", true);
            }

            // 쓸기는 불에 맞히는 중일 때만 셈 (허공에 흔드는 건 의미 없음)
            noSweepTimer += dt;
            if (noSweepTimer >= noSweepTimeBeforeTip)
                ShowTip("빗자루로 쓸듯이 좌우로", "한 점만 뿌리면 옆에서 다시 번져요", true, iconSweep);
        }
        else
        {
            missTimer += dt;
            if (missTimer >= missTimeBeforeTip)
                ShowTip("불꽃 아래, 불의 뿌리를 노리세요", "뿌리를 덮어야 산소가 막혀서 꺼져요", true, iconAim);
        }

        if (IsHeadwind(sprayDir))
        {
            headwindTime += dt;
            ShowTip("바람을 등지세요", "맞바람이면 약제가 나한테 날아와요", true, iconWind);
        }
    }

    // [B] 불 하나가 꺼졌을 때
    public void OnFireOut()
    {
        if (step == Step.Result || remainingFires <= 0) return;   // 중복 호출 방지

        remainingFires--;
        UpdateFireCount();
        if (remainingFires == 0) ShowResult();
    }

    // [B] 불이 번져서 새 불이 켜졌을 때
    public void OnFireSpread()
    {
        if (step == Step.Result) return;

        remainingFires++;
        spreadCount++;
        UpdateFireCount();
        ShowTip("불이 번졌습니다! 빨리 진화하세요", null);
    }

    // [누구나] 팁 패널에 잠깐 문구 띄우기
    public void ShowMessage(string msg) => ShowTip(msg, null);

    // why: 작은 글씨로 붙는 이유 한 줄 (교육용이라 '왜'까지 알려주기)
    // onlyIfFree: 다른 팁이 떠 있으면 안 띄움 (분사 중 팁끼리 덮어쓰지 않게)
    // icon: 동작을 그림으로 같이 보여줌. 없으면 그림 칸을 숨기고 글을 왼쪽 끝부터
    void ShowTip(string msg, string why, bool onlyIfFree = false, Sprite icon = null)
    {
        if (onlyIfFree && tipPanel.activeSelf) return;
        if (lastTipTime.TryGetValue(msg, out float last) && Time.time - last < sameTipInterval)
            return;

        lastTipTime[msg] = Time.time;
        tipText.text = why == null ? msg : $"{msg}\n<size=70%><color=#6A5A2E>{why}</color></size>";
        tipIcon.sprite = icon;
        tipIcon.gameObject.SetActive(icon != null);
        // 글 칸은 그대로 두고 왼쪽 여백만 바꿈 (그림 있을 때만 그림 폭만큼 비움)
        tipText.margin = new Vector4(icon != null ? 100f : 0f, 0f, 0f, 0f);
        tipPanel.SetActive(true);
        tipHideTime = Time.time + tipDuration;
        tipCount++;             // 팁은 감점 없이 받은 개수만 리포트에 표시
        Play(sndTip);
    }

    // ---- 판정 ----

    // 수평 방향만 비교 (불은 아래로 뿌리니까 위아래는 빼야 바람 방향과 제대로 비교됨)
    public bool IsHeadwind(Vector3 sprayDir)
    {
        if (!useWind) return false;

        Vector3 spray = new Vector3(sprayDir.x, 0f, sprayDir.z);
        Vector3 wind = new Vector3(windDirection.x, 0f, windDirection.z);
        if (spray.sqrMagnitude < 0.0001f || wind.sqrMagnitude < 0.0001f) return false;

        return Vector3.Dot(spray.normalized, wind.normalized) < headwindThreshold;
    }

    void TrackSweep(Vector3 sprayOrigin, Vector3 sprayDir)
    {
        Vector3 aimPoint = sprayOrigin + sprayDir * SweepSampleDistance;
        if (!hasSweepReference)
        {
            Vector3 right = Vector3.Cross(Vector3.up, sprayDir);
            sweepRight = right.sqrMagnitude >= 0.0001f ? right.normalized : Vector3.right;
            sweepReferencePoint = aimPoint;
            hasSweepReference = true;
            swingStart = swingExtreme = 0f;
            swingDir = 0;
            swingCounted = false;
            pendingSweepDirection = 0;
            return;
        }
        float lateralTravel = Vector3.Dot(aimPoint - sweepReferencePoint, sweepRight);

        if (swingDir == 0)
        {
            if (Mathf.Abs(lateralTravel - swingStart) > sweepReversalTravel)
            {
                swingDir = lateralTravel > swingStart ? 1 : -1;
                swingExtreme = lateralTravel;
            }
        }
        else if ((lateralTravel - swingExtreme) * swingDir > 0)
        {
            swingExtreme = lateralTravel;                       // 같은 방향으로 더 감
        }
        else if ((swingExtreme - lateralTravel) * swingDir > sweepReversalTravel)
        {
            swingStart = swingExtreme;
            swingExtreme = lateralTravel;
            swingDir = -swingDir;
            swingCounted = false;
        }

        if (!swingCounted && Mathf.Abs(swingExtreme - swingStart) >= sweepMinTravel)
        {
            swingCounted = true;
            noSweepTimer = 0f;
            if (pendingSweepDirection != -swingDir)
            {
                pendingSweepDirection = swingDir;
                return;
            }

            pendingSweepDirection = 0;
            sweepRoundTrips++;
            if (sweepRoundTrips == 1)
            {
                SetStep(step);
                Play(sndCheck);
            }
        }
    }

    void SetStep(Step s)
    {
        if ((int)s > (int)step) Play(sndCheck);   // 앞 단계로 넘어갈 때만 (처음 시작할 땐 소리 없음)
        step = s;
        // 지난 단계는 체크 + 흐린 글씨, 지금 단계는 형광펜. 결과(3)면 전부 체크
        int now = (int)s;
        for (int i = 0; i < stepLabels.Length; i++)
        {
            bool completed = i == (int)Step.Sweep ? sweepRoundTrips > 0 : i < now;
            stepChecks[i].SetActive(completed);
            stepHighlights[i].SetActive(i == now && !completed);
            stepLabels[i].color = completed ? stepDoneTextColor : stepTextColor;
        }
    }

    // ---- 결과 (같은 종이가 결과지로 바뀜) ----

    // good: 잘했을 때 스티커 문구 (짧게) / fix: 고칠 점 한 줄
    struct Row { public string name, good, fix; public float penalty; public bool showReason; }

    void ShowResult()
    {
        SetStep(Step.Result);

        var follow = GetComponent<cshLazyFollow>();
        if (follow != null)
            follow.enabled = false;

        // Detach from the player while preserving the current world pose.
        transform.SetParent(null, true);
        tipPanel.SetActive(false);

        float accuracy = sprayTime > 0f ? hitTime / sprayTime : 0f;

        var rows = new List<Row>
        {
            new Row { name = "시간", penalty = Mathf.Min(maxTimePenalty, Mathf.Max(0f, elapsed - targetTime) * timePenaltyPerSec),
                      good = "목표 시간 안에", fix = "빨리 끌수록 덜 번져요" },
            new Row { name = "거리", penalty = distanceTime * distancePenaltyPerSec,
                      good = "거리 잘 지킴", fix = $"{minDistance:0.#}~{maxDistance:0.#}m에서 뿌리세요" },
        };
        if (useWind)
            rows.Add(new Row { name = "바람", penalty = headwindTime * windPenaltyPerSec,
                               good = "바람 등지기", fix = "바람을 등지고 서세요" });
        rows.Add(new Row { name = $"번짐 {spreadCount}개", penalty = spreadCount * spreadPenalty,
                           good = "번지기 전에 진화", fix = "불이 번지기 전에 더 빨리" });
        rows.Add(new Row { name = $"조준 {accuracy * 100f:F0}%", penalty = aimPenaltyMax * (1f - accuracy),
                           good = "정확한 조준", fix = "불꽃 아래 뿌리를 노리세요" });
        if (sweepPenaltyMax > 0f && sweepTargetHz > 0f)
        {
            int targetRoundTrips = sprayTime >= 1f ? Mathf.Max(1, Mathf.FloorToInt(sprayTime * sweepTargetHz)) : 0;
            int missingRoundTrips = Mathf.Max(0, targetRoundTrips - sweepRoundTrips);
            float penalty = targetRoundTrips > 0 ? sweepPenaltyMax * missingRoundTrips / targetRoundTrips : 0f;
            rows.Add(new Row
            {
                name = "쓸기",
                penalty = penalty,
                good = sweepRoundTrips > 0 ? "좌우로 잘 쓸기" : null,
                fix = $"쓸기 부족 (왕복 {sweepRoundTrips}/{targetRoundTrips}회)",
                showReason = missingRoundTrips > 0
            });
        }
        rows.Add(new Row { name = "핀 순서", penalty = pinOrderMiss ? pinOrderPenalty : 0f,
                           good = "핀 먼저 뽑기", fix = "핀부터 뽑아야 해요" });

        float total = startScore;
        foreach (var r in rows) total -= r.penalty;
        total = Mathf.Clamp(total, 0f, startScore);

        StartCoroutine(PlayReport(rows, total));
    }

    IEnumerator PlayReport(List<Row> rows, float total)
    {
        mainGroup.SetActive(false);
        resultGroup.SetActive(true);
        titleText.text = "소화기 훈련 결과";
        timeText.text = MinSec(elapsed);
        scoreText.text = "0.0";
        foreach (var g in goodStickers) g.SetActive(false);
        foreach (var f in fixRows) f.SetActive(false);
        passStamp.SetActive(false);
        retrainStamp.SetActive(false);

        // 칭찬부터 (감점만 나열하면 실패한 느낌이라)
        var goods = rows.FindAll(r => r.good != null && !r.showReason && r.penalty < goodThreshold);
        var fixes = rows.FindAll(r => r.showReason || r.penalty >= goodThreshold);
        fixes.Sort((a, b) => a.showReason == b.showReason
            ? b.penalty.CompareTo(a.penalty)
            : b.showReason.CompareTo(a.showReason));

        for (int i = 0; i < goods.Count && i < goodStickers.Length; i++)
        {
            yield return new WaitForSeconds(rowInterval);
            goodStickerTexts[i].text = goods[i].good;
            goodStickers[i].SetActive(true);
            Play(sndPaper);
        }
        // 고칠 점은 큰 것 몇 개만. 나머지는 한 줄로 몰아서 작게
        for (int i = 0; i < fixes.Count && i < fixRows.Length; i++)
        {
            yield return new WaitForSeconds(rowInterval);
            fixNameTexts[i].text = fixes[i].name;
            fixMsgTexts[i].text = fixes[i].fix;
            fixValueTexts[i].text = $"-{fixes[i].penalty:F1}";
            fixRows[i].SetActive(true);
            Play(sndPaper);
        }
        var rest = new List<string>();
        for (int i = fixRows.Length; i < fixes.Count; i++) rest.Add($"{fixes[i].name} -{fixes[i].penalty:0.#}");
        otherText.text = rest.Count > 0 ? "그 외 감점: " + string.Join(" · ", rest) : $"받은 팁 {tipCount}개";

        // 총점 카운트업: ease-out cubic (처음엔 빠르게, 끝에서 천천히 멈춤)
        for (float t = 0f; t < countUpTime; t += Time.deltaTime)
        {
            float k = 1f - Mathf.Pow(1f - t / countUpTime, 3f);
            scoreText.text = $"{total * k:F1}";
            yield return null;
        }
        scoreText.text = $"{total:F1}";

        // 도장: 크게 나타났다가 줄어들며 찍히는 느낌
        var stamp = total >= passScore ? passStamp : retrainStamp;
        stamp.SetActive(true);
        Play(sndStamp);
        Vector3 baseScale = stamp.transform.localScale;
        for (float t = 0f; t < 0.15f; t += Time.deltaTime)
        {
            stamp.transform.localScale = baseScale * Mathf.Lerp(1.6f, 1f, t / 0.15f);
            yield return null;
        }
        stamp.transform.localScale = baseScale;

        if (restartButton)
        {
            restartCameraRig = FindFirstObjectByType<OVRCameraRig>();
            restartMouseCamera = Camera.main;
            restartButton.gameObject.SetActive(true);
        }
    }

    // 소리는 꾸밈이라 칸이 비어 있어도 훈련은 그대로 돌게 함
    void Play(AudioClip clip)
    {
        if (sfx != null && clip != null) sfx.PlayOneShot(clip);
    }

    static string MinSec(float sec) => $"{(int)sec / 60:00}:{(int)sec % 60:00}";

    private void UpdateRestartButton()
    {
        if (!restartButton || !restartButton.isActiveAndEnabled || restartRequested)
            return;

        bool leftAimed = restartCameraRig && OVRInput.GetControllerOrientationTracked(OVRInput.Controller.LTouch)
            && PointsAtRestartButton(new Ray(restartCameraRig.leftControllerAnchor.position, restartCameraRig.leftControllerAnchor.forward));
        bool rightAimed = restartCameraRig && OVRInput.GetControllerOrientationTracked(OVRInput.Controller.RTouch)
            && PointsAtRestartButton(new Ray(restartCameraRig.rightControllerAnchor.position, restartCameraRig.rightControllerAnchor.forward));
        bool pressed = (leftAimed && OVRInput.GetDown(OVRInput.RawButton.LIndexTrigger, OVRInput.Controller.LTouch))
            || (rightAimed && OVRInput.GetDown(OVRInput.RawButton.RIndexTrigger, OVRInput.Controller.RTouch));

        bool mouseAimed = false;
#if ENABLE_INPUT_SYSTEM
        if (restartMouseCamera && Mouse.current != null)
        {
            mouseAimed = PointsAtRestartButton(restartMouseCamera.ScreenPointToRay(Mouse.current.position.ReadValue()));
            pressed |= mouseAimed && Mouse.current.leftButton.wasPressedThisFrame;
        }
#else
        if (restartMouseCamera)
        {
            mouseAimed = PointsAtRestartButton(restartMouseCamera.ScreenPointToRay(Input.mousePosition));
            pressed |= mouseAimed && Input.GetMouseButtonDown(0);
        }
#endif

        restartButton.targetGraphic.color = leftAimed || rightAimed || mouseAimed
            ? restartButton.colors.highlightedColor
            : restartButton.colors.normalColor;
        if (pressed)
            restartButton.onClick.Invoke();
    }

    private bool PointsAtRestartButton(Ray ray)
    {
        RectTransform buttonRect = (RectTransform)restartButton.transform;
        Plane plane = new Plane(-buttonRect.forward, buttonRect.position);
        return Vector3.Dot(plane.normal, ray.direction) < 0f
            && plane.Raycast(ray, out float distance)
            && buttonRect.rect.Contains(buttonRect.InverseTransformPoint(ray.GetPoint(distance)));
    }

    public void RestartTraining()
    {
        if (step != Step.Result || !restartButton || !restartButton.isActiveAndEnabled || restartRequested)
            return;

        Scene scene = gameObject.scene;
        if (scene.buildIndex >= 0)
        {
            restartRequested = true;
            SceneManager.LoadScene(scene.buildIndex);
            return;
        }

#if UNITY_EDITOR
        if (!string.IsNullOrEmpty(scene.path))
        {
            restartRequested = true;
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                scene.path, new LoadSceneParameters(LoadSceneMode.Single));
            return;
        }
#endif
        Debug.LogWarning("[Training] 이 씬이 Build Profiles의 Scene List에 없어서 재시작을 못 합니다.");
    }

    void UpdateFireCount() => fireCountText.text = remainingFires.ToString();

    // ---- 혼자 테스트용 키보드 (최종 빌드 전 debugKeys 해제) ----
    // 1 핀 / 2 분사 시작 / 3 불 꺼짐 / 4 팁 / 9 번짐
    // 누르고 있기: 5 그냥 뿌리기 / 6 맞바람 / 7 안 맞음 / 8 너무 멂 / 0 좌우로 쓸기(1초에 1왕복)
    void HandleDebugKeys()
    {
        Vector3 withWind = windDirection;
        Vector3 againstWind = -windDirection;
        Vector3 sweeping = Quaternion.Euler(0f, Mathf.Sin(Time.time * 2f * Mathf.PI * sweepTargetHz) * 25f, 0f) * withWind;

#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb == null) return;
        if (kb.digit1Key.wasPressedThisFrame) OnPinRemoved();
        if (kb.digit2Key.wasPressedThisFrame) OnSprayStart();
        if (kb.digit3Key.wasPressedThisFrame) OnFireOut();
        if (kb.digit4Key.wasPressedThisFrame) ShowMessage("안전핀을 먼저 뽑으세요");
        if (kb.digit9Key.wasPressedThisFrame) OnFireSpread();
        if (kb.digit5Key.isPressed) OnSpraying(withWind, true, 2f);
        if (kb.digit6Key.isPressed) OnSpraying(againstWind, true, 2f);
        if (kb.digit7Key.isPressed) OnSpraying(withWind, false, -1f);
        if (kb.digit8Key.isPressed) OnSpraying(withWind, true, 5f);
        if (kb.digit0Key.isPressed) OnSpraying(sweeping, true, 2f);
#else
        if (Input.GetKeyDown(KeyCode.Alpha1)) OnPinRemoved();
        if (Input.GetKeyDown(KeyCode.Alpha2)) OnSprayStart();
        if (Input.GetKeyDown(KeyCode.Alpha3)) OnFireOut();
        if (Input.GetKeyDown(KeyCode.Alpha4)) ShowMessage("안전핀을 먼저 뽑으세요");
        if (Input.GetKeyDown(KeyCode.Alpha9)) OnFireSpread();
        if (Input.GetKey(KeyCode.Alpha5)) OnSpraying(withWind, true, 2f);
        if (Input.GetKey(KeyCode.Alpha6)) OnSpraying(againstWind, true, 2f);
        if (Input.GetKey(KeyCode.Alpha7)) OnSpraying(withWind, false, -1f);
        if (Input.GetKey(KeyCode.Alpha8)) OnSpraying(withWind, true, 5f);
        if (Input.GetKey(KeyCode.Alpha0)) OnSpraying(sweeping, true, 2f);
#endif
    }
}
