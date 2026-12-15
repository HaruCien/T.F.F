using UnityEngine;

// 안내판이 플레이어 쪽으로 천천히 돌게 함 (자리는 그대로, 좌우 방향만)
// 룸스케일이라 걸어 다니면 판이 비스듬히 보여서 글씨가 안 읽힘. 바로 돌면 어지러워서 천천히 따라감
public class cshLazyFollow : MonoBehaviour
{
    [Tooltip("플레이어 머리 카메라 (XR Origin > Camera Offset > Main Camera). 비워 두면 안 돌고 고정")]
    public Transform target;
    [Tooltip("따라 도는 빠르기. 클수록 빨리 따라옴")]
    public float turnSpeed = 2f;
    [Tooltip("이 각도(도)보다 작게 어긋나면 안 돌림 (고개 조금 움직일 때마다 흔들리지 않게)")]
    public float deadAngle = 10f;
    [Tooltip("돌기 시작하면 이 각도(도)까지 맞춘 뒤 멈춤")]
    public float stopAngle = 1f;

    bool turning;

    void LateUpdate()
    {
        if (target == null) return;

        // 글씨가 보이는 면이 -Z라서, +Z가 플레이어 반대쪽을 보게 돌림. 위아래 기울기는 뺌
        Vector3 away = transform.position - target.position;
        away.y = 0f;
        if (away.sqrMagnitude < 0.01f) return;

        Quaternion goal = Quaternion.LookRotation(away);
        // deadAngle 넘게 어긋나면 돌기 시작, stopAngle 안쪽까지 맞추면 멈춤 (중간에 멈추면 늘 10도 비뚤어져 있음)
        float diff = Quaternion.Angle(transform.rotation, goal);
        if (diff > deadAngle) turning = true;
        else if (diff < stopAngle) turning = false;
        if (!turning) return;

        transform.rotation = Quaternion.Slerp(transform.rotation, goal, turnSpeed * Time.deltaTime);
    }
}
