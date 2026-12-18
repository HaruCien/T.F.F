using UnityEngine;

[DisallowMultipleComponent]
public class cshHoseCylinder : MonoBehaviour
{
    public Transform bodyAnchor;
    public Transform hoseTipAnchor;

    private const float CylinderHeight = 2f;

    private void LateUpdate()
    {
        if (!bodyAnchor || !hoseTipAnchor)
            return;

        Transform parent = transform.parent;
        Vector3 start = parent ? parent.InverseTransformPoint(bodyAnchor.position) : bodyAnchor.position;
        Vector3 end = parent ? parent.InverseTransformPoint(hoseTipAnchor.position) : hoseTipAnchor.position;
        Vector3 direction = end - start;
        float length = direction.magnitude;
        Quaternion rotation = length > 0f
            ? Quaternion.FromToRotation(Vector3.up, direction / length)
            : transform.localRotation;

        transform.SetLocalPositionAndRotation((start + end) * 0.5f, rotation);

        Vector3 scale = transform.localScale;
        scale.y = length / CylinderHeight;
        transform.localScale = scale;
    }
}
