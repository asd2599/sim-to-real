using UnityEngine;

public class FollowCamera : MonoBehaviour
{
    public Transform target;      // 따라갈 타겟 (예: 플레이어)
    public Vector3 offset;       // 타겟과의 거리 간격
    public float smoothSpeed = 0.125f; // 따라가는 부드러움 정도 (0~1)

    void LateUpdate()
    {
        if (target == null) return;

        // 목표 위치 계산
        Vector3 desiredPosition = target.position + offset;
        
        // Lerp를 사용하여 부드러운 이동 구현
        Vector3 smoothedPosition = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed);
        
        // 카메라 위치 업데이트
        transform.position = smoothedPosition;

        // 카메라가 타겟을 항상 바라보게 설정 (선택 사항)
        transform.LookAt(target);
    }
}
