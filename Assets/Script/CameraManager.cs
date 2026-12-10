using UnityEngine;

[RequireComponent(typeof(Camera))]
[DefaultExecutionOrder(100)]
public class CameraManager : MonoBehaviour
{
    [SerializeField, Min(0.01f)] float orthographicSize = 6f;

    [Header("카메라 흔들림")]
    [SerializeField, Min(0f)] float shakeStrength = 0.12f;
    [SerializeField, Min(0f)] float shakeDuration = 0.1f;

    Vector3 basePosition;
    float shakeTimeLeft;

    private void Awake()
    {
        GetComponent<Camera>().orthographicSize = orthographicSize;
        basePosition = transform.position;
    }

    public void SetBasePosition(Vector3 position)
    {
        basePosition = position;
        if (!isActiveAndEnabled || shakeTimeLeft <= 0f)
            transform.position = basePosition;
    }

    public void Shake()
    {
        if (isActiveAndEnabled)
            shakeTimeLeft = shakeDuration;
    }

    private void LateUpdate()
    {
        Vector2 offset = Vector2.zero;
        if (shakeTimeLeft > 0f && shakeDuration > 0f)
        {
            // 방을 따라가는 위치 위에 흔들림을 얹고, 시간이 지나면 강도를 줄인다.
            float strength = shakeStrength * (shakeTimeLeft / shakeDuration);
            offset = Random.insideUnitCircle * strength;
            shakeTimeLeft = Mathf.Max(0f, shakeTimeLeft - Time.deltaTime);
        }

        transform.position = basePosition + (Vector3)offset;
    }

    private void OnDisable()
    {
        shakeTimeLeft = 0f;
        transform.position = basePosition;
    }
}
