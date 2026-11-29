using UnityEngine;

namespace LightSwitch
{

    /// <summary>Turns an object towards the camera around the vertical axis only (text and icons never tilt).</summary>
    public class BenchBillboard : MonoBehaviour
    {
        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 away = transform.position - cam.transform.position; away.y = 0f;
            if (away.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(away.normalized, Vector3.up);
        }
    }
}
