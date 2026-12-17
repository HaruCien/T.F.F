using Oculus.Interaction;
using UnityEngine;
using UnityEngine.Events;

[DisallowMultipleComponent]
public class cshSafetyPinTransformer : MonoBehaviour, ITransformer
{
    [SerializeField] private Transform pinSocket;
    [SerializeField] private Grabbable bodyGrabbable;
    [Min(0.001f)] public float pullDistance = 0.06f;
    [SerializeField] private UnityEvent onPinRemoved = new UnityEvent();
    [SerializeField] private UnityEvent onPinPullBlocked = new UnityEvent();

    public bool IsRemoved { get; private set; }

    private IGrabbable grabbable;
    private float? initialHandPosition;
    private Pose freeGrabOffset;

    private bool IsBodyHeld => bodyGrabbable && bodyGrabbable.isActiveAndEnabled
        && bodyGrabbable.GrabPoints.Count > 0;

    // Meta가 움직일 핀과 잡은 손의 포즈를 읽을 수 있도록 Grabbable을 받아둔다.
    public void Initialize(IGrabbable source)
    {
        grabbable = source;
    }

    // 잡기 시작 시 꽂힌 핀은 당기기 기준을, 빠진 핀은 손과의 위치·회전 차이를 저장한다.
    public void BeginTransform()
    {
        Pose hand = grabbable.GrabPoints[0];
        if (IsRemoved)
        {
            RememberFreeGrabOffset(hand);
            return;
        }

        initialHandPosition = null;
        if (!pinSocket)
            return;

        if (IsBodyHeld)
            initialHandPosition = GetHandPositionAlongSocket(hand.position);
        else
            onPinPullBlocked.Invoke();
    }

    // 꽂힌 핀은 소켓 축을 따라서만 움직이고, 완전히 빠진 핀은 손의 위치와 회전을 따른다.
    public void UpdateTransform()
    {
        Pose hand = grabbable.GrabPoints[0];
        Transform pin = grabbable.Transform;
        if (IsRemoved)
        {
            pin.SetPositionAndRotation(
                hand.position + hand.rotation * freeGrabOffset.position,
                hand.rotation * freeGrabOffset.rotation);
            return;
        }

        if (!pinSocket)
            return;

        if (!IsBodyHeld)
        {
            initialHandPosition = null;
            pin.SetPositionAndRotation(pinSocket.position, pinSocket.rotation);
            return;
        }

        float handPosition = GetHandPositionAlongSocket(hand.position);
        initialHandPosition ??= handPosition;
        float requiredDistance = Mathf.Max(0.001f, pullDistance);
        float distance = Mathf.Clamp(handPosition - initialHandPosition.Value, 0f, requiredDistance);
        pin.SetPositionAndRotation(pinSocket.position + pinSocket.right * distance, pinSocket.rotation);

        if (distance >= requiredDistance)
        {
            pin.SetParent(null, true);
            RememberFreeGrabOffset(hand);
            IsRemoved = true;
            onPinRemoved.Invoke();
        }
    }

    // 핀이 빠지기 전에 놓으면 소켓에 다시 꽂는다.
    public void EndTransform()
    {
        if (!IsRemoved && pinSocket)
            grabbable.Transform.SetPositionAndRotation(pinSocket.position, pinSocket.rotation);
    }

    // 소켓을 기준으로 손이 빠지는 축에 얼마나 나와 있는지 월드 거리로 계산한다.
    private float GetHandPositionAlongSocket(Vector3 handPosition)
    {
        return Vector3.Dot(handPosition - pinSocket.position, pinSocket.right);
    }

    // 핀이 분리되거나 다시 잡힐 때 현재 손과 핀의 간격을 저장해 위치가 튀지 않게 한다.
    private void RememberFreeGrabOffset(Pose hand)
    {
        Transform pin = grabbable.Transform;
        Quaternion inverseHandRotation = Quaternion.Inverse(hand.rotation);
        freeGrabOffset = new Pose(
            inverseHandRotation * (pin.position - hand.position),
            inverseHandRotation * pin.rotation);
    }
}
