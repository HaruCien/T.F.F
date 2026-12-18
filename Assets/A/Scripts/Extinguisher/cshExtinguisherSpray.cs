using Oculus.Interaction;
using UnityEngine;

[DisallowMultipleComponent]
public class cshExtinguisherSpray : MonoBehaviour
{
    [SerializeField] private Transform leftInteractors;
    [SerializeField] private Transform rightInteractors;
    [SerializeField] private ParticleSystem sprayEffect;
    [SerializeField] private Transform nozzle;
    [SerializeField] private cshFireTraining trainingUi;
    [SerializeField] private cshSafetyPinTransformer safetyPin;

    [Min(0.001f)] public float sprayRadius = 0.07f;
    [SerializeField, Range(0f, 25f)] private float sprayHalfAngle = 6.5f;
    [Min(0f)] public float sprayRange = 3f;
    [SerializeField, Range(0.1f, 1f)] private float headwindRangeMultiplier = 0.65f;
    [Min(0f)] public float damagePerSecond = 40f;

    private static readonly Vector2[] SpreadDirections =
    {
        Vector2.right, new Vector2(0.7071f, 0.7071f), Vector2.up, new Vector2(-0.7071f, 0.7071f),
        Vector2.left, new Vector2(-0.7071f, -0.7071f), Vector2.down, new Vector2(0.7071f, -0.7071f)
    };

    private enum HeldHand { None, Left, Right }

    private IInteractor[] leftInteractorComponents;
    private IInteractor[] rightInteractorComponents;
    private HeldHand heldHand;
    private int heldInteractorId;
    private bool spraying;
    private float normalParticleLifetimeMultiplier;

    // 시작할 때 좌우 리그 아래의 인터랙터를 각각 찾아둔다.
    private void Awake()
    {
        if (!leftInteractors || !rightInteractors || !sprayEffect)
        {
            Debug.LogWarning("Assign both interactor roots and the spray effect.", this);
            return;
        }

        leftInteractorComponents = leftInteractors.GetComponentsInChildren<IInteractor>(true);
        rightInteractorComponents = rightInteractors.GetComponentsInChildren<IInteractor>(true);
        normalParticleLifetimeMultiplier = sprayEffect.main.startLifetimeMultiplier;
    }

    // 컴포넌트가 비활성화되면 잡은 손을 초기화하고 분사를 멈춘다.
    private void OnDisable()
    {
        heldHand = HeldHand.None;
        SetSpraying(false);
    }

    // 든 손의 트리거 입력을 UI에 전달하고, 핀이 빠진 뒤 새로 누른 입력부터 분사한다.
    private void Update()
    {
        if (heldHand == HeldHand.None)
            return;

        bool heldInLeftHand = heldHand == HeldHand.Left;
        OVRInput.RawButton trigger = heldInLeftHand ? OVRInput.RawButton.LIndexTrigger : OVRInput.RawButton.RIndexTrigger;
        OVRInput.Controller controller = heldInLeftHand ? OVRInput.Controller.LTouch : OVRInput.Controller.RTouch;

        bool triggerPressed = OVRInput.GetDown(trigger, controller);
        if (trainingUi && triggerPressed)
            trainingUi.OnSprayStart();

        bool triggerHeld = OVRInput.Get(trigger, controller);
        bool canSpray = !safetyPin || (safetyPin.IsRemoved && (triggerPressed || spraying));
        if (!triggerHeld || !canSpray)
        {
            SetSpraying(false);
            return;
        }

        float rangeMultiplier = nozzle && trainingUi && trainingUi.IsHeadwind(nozzle.forward)
            ? headwindRangeMultiplier
            : 1f;
        if (sprayEffect)
        {
            ParticleSystem.MainModule particleSettings = sprayEffect.main;
            particleSettings.startLifetimeMultiplier = normalParticleLifetimeMultiplier * rangeMultiplier;
        }
        SetSpraying(true);

        if (nozzle)
            ApplySpray(sprayRange * rangeMultiplier);
    }

    // 손잡이를 잡은 인터랙터의 ID를 비교해 왼손인지 오른손인지 기록한다.
    public void OnHandleSelected(PointerEvent grabEvent)
    {
        if (!isActiveAndEnabled || leftInteractorComponents == null || rightInteractorComponents == null)
            return;

        if (ContainsInteractor(leftInteractorComponents, grabEvent.Identifier))
            heldHand = HeldHand.Left;
        else if (ContainsInteractor(rightInteractorComponents, grabEvent.Identifier))
            heldHand = HeldHand.Right;
        else
            return;

        heldInteractorId = grabEvent.Identifier;
    }

    // 현재 손잡이를 든 손이 놓거나 잡기를 취소하면 분사를 멈춘다.
    public void OnHandleReleased(PointerEvent grabEvent)
    {
        if (heldHand == HeldHand.None || grabEvent.Identifier != heldInteractorId)
            return;

        heldHand = HeldHand.None;
        SetSpraying(false);
    }

    // 한쪽 리그에서 활성 인터랙터의 ID만 확인해 초기화 전 컴포넌트를 건너뛴다.
    private static bool ContainsInteractor(IInteractor[] interactors, int identifier)
    {
        foreach (IInteractor interactor in interactors)
        {
            if (interactor is Behaviour behaviour && behaviour && behaviour.isActiveAndEnabled
                && interactor.Identifier == identifier)
                return true;
        }

        return false;
    }

    // 노즐 앞의 첫 충돌을 검사하고 명중을 UI에 기록한 뒤 불에 데미지를 준다.
    private void ApplySpray(float range)
    {
        Vector3 direction = nozzle.forward;
        bool hitFire = TryHitFire(direction, range, out cshFire fire, out float distance);
        if (!hitFire && sprayHalfAngle > 0f)
            hitFire = TryHitFireInSpread(direction, range, out fire, out distance);

        if (trainingUi)
            trainingUi.OnSpraying(direction, hitFire, distance, nozzle.position);

        if (hitFire && damagePerSecond > 0f)
            fire.TakeDamage(damagePerSecond * Time.deltaTime);
    }

    private bool TryHitFireInSpread(Vector3 forward, float range, out cshFire fire, out float distance)
    {
        fire = null;
        distance = -1f;
        float spread = Mathf.Tan(sprayHalfAngle * Mathf.Deg2Rad);
        Vector3 right = nozzle.right * spread;
        Vector3 up = nozzle.up * spread;

        // Sample two rings so the sphere casts cover the center and edges of the spray.
        foreach (Vector2 direction in SpreadDirections)
        {
            Vector3 offset = right * direction.x + up * direction.y;
            for (int ring = 1; ring <= 2; ring++)
            {
                Vector3 castDirection = (forward + offset * (ring * 0.5f)).normalized;
                if (TryHitFire(castDirection, range, out cshFire candidate, out float hitDistance)
                    && (!fire || hitDistance < distance))
                {
                    fire = candidate;
                    distance = hitDistance;
                }
            }
        }

        return fire != null;
    }

    private bool TryHitFire(Vector3 direction, float range, out cshFire fire, out float distance)
    {
        fire = null;
        distance = -1f;
        if (Physics.SphereCast(nozzle.position, sprayRadius, direction, out RaycastHit hit,
            range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            fire = hit.collider.GetComponentInParent<cshFire>();
            if (fire && !fire.IsOut())
            {
                distance = hit.distance;
                return true;
            }
        }

        return false;
    }

    // 분사 상태가 바뀔 때만 파티클 재생을 시작하거나 멈춘다.
    private void SetSpraying(bool shouldSpray)
    {
        if (spraying == shouldSpray)
            return;

        spraying = shouldSpray;
        if (!sprayEffect)
            return;

        if (spraying)
            sprayEffect.Play(true);
        else
            sprayEffect.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }
}
