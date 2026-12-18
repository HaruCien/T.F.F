using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 골프 게임의 바람 카드처럼, 안내판 옆에서 바람이 "내가 보는 방향 기준으로" 어디로 부는지 보여 줌
// - 화살표는 바람이 불어가는 쪽을 가리킴. 몸을 돌리면 화살표도 같이 돌아감
// - 바람을 마주 보면 빨강, 등지면 초록이라 "바람을 등지세요" 팁과 바로 이어짐
// - 참조는 전부 Inspector에서 연결 (코드로 찾지 않음)
public class cshWindIndicator : MonoBehaviour
{
    [Header("연결 (Inspector에서 드래그)")]
    [Tooltip("바람 방향을 가진 훈련 스크립트")]
    public cshFireTraining training;
    [Tooltip("플레이어 머리 카메라 (CenterEyeAnchor). 이 방향 기준으로 화살표를 돌림")]
    public Transform viewer;
    [Tooltip("돌아가는 화살표 (위쪽을 가리키게 그린 그림)")]
    public RectTransform arrow;
    public Image arrowImage;
    public TextMeshProUGUI speedText;
    public TextMeshProUGUI stateText;
    [Tooltip("세기를 읽을 Wind Zone (비우면 아래 기본 세기 표시)")]
    public WindZone windZone;

    [Header("표시")]
    [Tooltip("Wind Zone이 없을 때 보여 줄 세기(m/s). Wind Zone Main 1 = 이 값")]
    public float speedPerWindMain = 3f;
    public Color goodColor = new Color(0.16f, 0.55f, 0.33f);
    public Color badColor = new Color(0.80f, 0.20f, 0.17f);
    public Color sideColor = new Color(0.16f, 0.25f, 0.42f);
    [Tooltip("화살표가 너무 휙휙 돌지 않게 따라가는 속도")]
    public float turnSpeed = 8f;

    float shownAngle;

    void Update()
    {
        if (!training || !viewer || !arrow) return;

        Vector3 wind = training.windDirection; wind.y = 0f;
        Vector3 look = viewer.forward; look.y = 0f;
        if (wind.sqrMagnitude < 0.0001f || look.sqrMagnitude < 0.0001f || !training.useWind)
        {
            if (stateText) stateText.text = "바람 없음";
            return;
        }
        wind.Normalize(); look.Normalize();

        // 위쪽 = 내가 보는 방향. 바람이 오른쪽으로 불면 화살표가 오른쪽을 가리키게
        float target = -Vector3.SignedAngle(look, wind, Vector3.up);
        shownAngle = Mathf.LerpAngle(shownAngle, target, 1f - Mathf.Exp(-turnSpeed * Time.deltaTime));
        arrow.localEulerAngles = new Vector3(0f, 0f, shownAngle);

        // 내가 보는 방향과 바람이 반대면 맞바람 (점수 판정과 같은 기준을 써서 팁과 어긋나지 않게)
        float dot = Vector3.Dot(look, wind);
        Color c; string state;
        if (dot < training.headwindThreshold) { c = badColor; state = "맞바람"; }
        else if (dot > -training.headwindThreshold) { c = goodColor; state = "바람 등짐"; }
        else { c = sideColor; state = "옆바람"; }
        if (arrowImage) arrowImage.color = c;
        if (stateText) { stateText.text = state; stateText.color = c; }

        if (speedText)
        {
            float speed = windZone ? windZone.windMain * speedPerWindMain : speedPerWindMain;
            speedText.text = speed.ToString("0.0") + "m/s";
        }
    }
}
