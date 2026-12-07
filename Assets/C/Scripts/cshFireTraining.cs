using UnityEngine;

/// <summary>
/// [빈 버전] 훈련 진행 담당 스크립트.
/// A·B 코드가 컴파일되도록 연결 약속 함수 7개만 먼저 만들어 둔 것.
/// 호출되면 Console에 로그만 찍는다. 실제 기능은 나중에 완성 버전으로 교체.
/// </summary>
public class cshFireTraining : MonoBehaviour
{
    /// <summary>[A 호출] 안전핀이 뽑혔을 때</summary>
    public void OnPinRemoved()
    {
        Debug.Log("[Training] OnPinRemoved 호출됨");
    }

    /// <summary>[A 호출] 분사를 시작했을 때</summary>
    public void OnSprayStart()
    {
        Debug.Log("[Training] OnSprayStart 호출됨");
    }

    /// <summary>
    /// [A 호출] 분사 중 매 프레임.
    /// sprayDir: 분사 방향 / hitFire: 불에 맞았는지 / distance: 불까지 거리 (안 맞으면 -1)
    /// </summary>
    public void OnSpraying(Vector3 sprayDir, bool hitFire, float distance)
    {
        // 매 프레임 호출이라 로그를 찍으면 Console이 넘쳐서 생략
    }

    /// <summary>[B 호출] 불 하나가 꺼졌을 때</summary>
    public void OnFireOut()
    {
        Debug.Log("[Training] OnFireOut 호출됨");
    }

    /// <summary>[B 호출] 불이 번져서 새 불이 켜졌을 때</summary>
    public void OnFireSpread()
    {
        Debug.Log("[Training] OnFireSpread 호출됨");
    }

    /// <summary>[누구나 호출] 안내 문구 띄우기</summary>
    public void ShowMessage(string msg)
    {
        Debug.Log($"[Training] ShowMessage: {msg}");
    }
}
