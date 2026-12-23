using UnityEngine;

public sealed class MasterDoorwayPath : MonoBehaviour
{
    [SerializeField] Transform masterPath;
    [SerializeField] Transform startPoint;
    [SerializeField] Transform doorFront;
    [SerializeField] Transform outside;
    [SerializeField] Transform hinge;
    [SerializeField, Range(0, 90)] float minimumOpening = 75f;

    public void Sample(MasterDoorwayStep step, float progress)
    {
        Vector3 position = doorFront.position;
        float t = Mathf.SmoothStep(0, 1, progress);
        if (step == MasterDoorwayStep.Approach)
            position = Vector3.Lerp(startPoint.position, doorFront.position, t);
        else if (step == MasterDoorwayStep.Outside) position = outside.position;
        else if (step == MasterDoorwayStep.Exit)
        {
            Vector3 next = Vector3.Lerp(doorFront.position, outside.position, t);
            float angle = Mathf.Abs(Mathf.DeltaAngle(0, hinge.localEulerAngles.y));
            if (angle >= minimumOpening)
                position = next;
        }
        masterPath.position = position;
    }
}
