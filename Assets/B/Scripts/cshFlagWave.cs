using UnityEngine;

// 깃발 천을 바람에 펄럭이는 것처럼 흔드는 스크립트
// - 깃대 꼭대기에 둔 빈 오브젝트(FlagPivot)에 붙이고, FlagCloth를 그 자식으로 둔다
// - 천이 깃대에 붙은 쪽(FlagPivot 위치)을 축으로 좌우로 흔들리고 위아래로 살짝 들썩인다
// - wind를 연결하면 Wind Zone의 세기(Main)에 맞춰 흔들림이 커지고 빨라진다
public class cshFlagWave : MonoBehaviour
{
    public WindZone wind;            // 바람 (비워두면 기본 세기로 흔들림)
    public float swingAngle = 12.0f; // 좌우로 흔들리는 최대 각도
    public float tiltAngle = 4.0f;   // 위아래로 들썩이는 최대 각도
    public float speed = 3.0f;       // 펄럭이는 속도

    Quaternion startRotation;

    void Start()
    {
        startRotation = transform.localRotation;
    }

    void Update()
    {
        // 바람 세기에 맞춰 흔들림 크기 조절 (너무 작거나 크지 않게 제한)
        float power = 1.0f;
        if (wind != null)
        {
            power = Mathf.Clamp(wind.windMain, 0.3f, 2.0f);
        }

        float t = Time.time * speed * power;

        // 속도가 다른 사인파 두 개를 섞어서 규칙적으로 보이지 않게
        float swing = (Mathf.Sin(t) + 0.5f * Mathf.Sin(t * 2.3f)) * swingAngle * power;
        float tilt = Mathf.Sin(t * 1.7f) * tiltAngle * power;

        transform.localRotation = startRotation * Quaternion.Euler(tilt, swing, 0.0f);
    }
}