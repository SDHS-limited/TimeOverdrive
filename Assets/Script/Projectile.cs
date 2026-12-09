using UnityEngine;

public class Projectile : MonoBehaviour
{
    [SerializeField] private float speed = 20f;      // 총알 속도
    [SerializeField] private float lifeTime = 3f;    // 총알 자동 삭제 시간 (초)

    private void Start()
    {
        // 일정 시간 후 총알 오브젝트 파괴 (메모리 관리)
        Destroy(gameObject, lifeTime);
    }

    private void Update()
    {
        // 총알이 회전된 방향(오른쪽 기준)으로 계속 전진
        transform.Translate(Vector2.right * speed * Time.deltaTime);
    }
}
