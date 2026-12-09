using UnityEngine;
using UnityEngine.Events;

// 불 오브젝트에 붙이는 스크립트
// - 소화기 분사에 맞으면(TakeDamage) 체력이 줄고, 체력에 비례해 불이 작아짐
// - 체력이 0이 되면 파티클을 멈춰서 서서히 꺼지게 함
// - useSpread를 켜면 일정 시간 동안 안 꺼질 때 옆/위에 미리 꺼둔 불을 켬
public class cshFire : MonoBehaviour
{
    public float maxHp = 100.0f;           // 최대 체력
    public float minScale = 0.3f;          // 체력이 거의 없을 때 크기 비율 (처음 크기 대비)
    public ParticleSystem[] fireParticles; // 불꽃, 연기 파티클 (자식 오브젝트)

    public bool useSpread = false;         // 번짐 사용 여부 (스테이지 1은 끄기)
    public float spreadTime = 15.0f;       // 이 시간 동안 분사에 안 맞으면 번짐(초)
    public GameObject[] spreadFires;       // 번질 때 켜질 불 (미리 꺼둔 상태로 배치, 이 불의 자식이면 안 됨)

    public UnityEvent onFireOut;           // 불이 꺼질 때 → cshFireTraining.OnFireOut 연결
    public UnityEvent onFireSpread;        // 불이 번질 때 → cshFireTraining.OnFireSpread 연결

    float hp;
    float spreadPassTime = 0.0f;
    int spreadIndex = 0;
    bool isOut = false;
    Vector3 startScale;

    void Start()
    {
        hp = maxHp;
        startScale = transform.localScale;

        // 오브젝트 크기를 줄이면 파티클도 같이 작아지도록 설정
        for (int i = 0; i < fireParticles.Length; i++)
        {
            ParticleSystem.MainModule main = fireParticles[i].main;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        }
    }

    void Update()
    {
        if (isOut || !useSpread)
        {
            return;
        }

        // 더 번질 불이 없으면 종료
        if (spreadIndex >= spreadFires.Length)
        {
            return;
        }

        if (spreadPassTime >= spreadTime)
        {
            spreadFires[spreadIndex].SetActive(true);
            spreadIndex++;
            spreadPassTime = 0.0f;
            onFireSpread.Invoke();
        }
        else
        {
            spreadPassTime += Time.deltaTime;
        }
    }

    // 소화기 분사에 맞았을 때 호출 (cshExtinguisher에서 호출)
    public void TakeDamage(float amount)
    {
        if (isOut)
        {
            return;
        }

        hp = hp - amount;
        spreadPassTime = 0.0f;   // 분사에 맞는 동안은 번지지 않음

        if (hp <= 0.0f)
        {
            hp = 0.0f;
            FireOut();
            return;
        }

        // 체력 비율에 맞춰 크기 줄이기
        float rate = hp / maxHp;
        transform.localScale = startScale * Mathf.Lerp(minScale, 1.0f, rate);
    }

    void FireOut()
    {
        isOut = true;

        // 새 파티클만 멈추고, 이미 나온 불꽃/연기는 자연스럽게 사라지게 함
        for (int i = 0; i < fireParticles.Length; i++)
        {
            fireParticles[i].Stop();
        }

        // 꺼진 불은 더 이상 분사 판정에 걸리지 않게
        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            col.enabled = false;
        }

        onFireOut.Invoke();

        Destroy(gameObject, 3.0f);
    }

    public bool IsOut()
    {
        return isOut;
    }

    // 테스트용: Play 중 Inspector에서 cshFire 컴포넌트 오른쪽 ⋮ 메뉴 → "Test Damage 20"
    // (헤드셋이나 소화기 없이 불 체력 감소/꺼짐/번짐 확인용)
    [ContextMenu("Test Damage 20")]
    void TestDamage()
    {
        TakeDamage(20.0f);
    }
}
