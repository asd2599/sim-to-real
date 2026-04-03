using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;

public class CarAgent : Agent
{
    public Transform startPos;
    public Transform target; // 목적지
    public float moveSpeed = 5f;
    public float turnSpeed = 100f;
    public float smoothTime = 5f; // 부드러워지는 정도 (숫자가 작을수록 미끄러짐)

    private float currentMoveSpeed = 0f;
    private float currentTurnSpeed = 0f;
    private float lastDistance; // 이전 프레임의 거리 (가이드용)
    private float initialDistance; // 시작 때 거리 (시간 보상용)
    private float timeElapsed = 0f; // 걸린 시간
    private float telemetryTimer = 0f;
    private float telemetryInterval = 0.5f;
    private float currentMoveInput = 0f;
    private float currentTurnInput = 0f;
    
    private Vector3 lastPosition; // 이전 위치 (속도 계산용)

    private Rigidbody rb; // 물리 엔진 통제용
    private ApiManager apiManager;

    // 시작할 때 한 번만 Rigidbody 가져오기
    public override void Initialize()
    {
        rb = GetComponent<Rigidbody>();
        apiManager = GetComponent<ApiManager>();
    }

    public override void OnEpisodeBegin()
    {
        // 1. 관성(가속도) 완벽하게 초기화! (이거 없으면 바닥 뚫고 감)
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        transform.localPosition = startPos.localPosition;
        transform.localRotation = startPos.localRotation;
        lastPosition = transform.localPosition; // 초기 위치 저장
        //target.localPosition = new Vector3(Random.Range(-10f, 10f), 0.5f, Random.Range(-4f, 4f));
        // 시작할 때의 타겟과의 거리를 저장해둠
        initialDistance = Vector3.Distance(transform.localPosition, target.localPosition);
        lastDistance = initialDistance;
        timeElapsed = 0f;
    }

    public override void CollectObservations(VectorSensor sensor)
    {
        // 타겟이 내 기준 어디에 있는지(방향 벡터) 계산
        Vector3 dirToTarget = (target.localPosition - transform.localPosition).normalized;

        sensor.AddObservation(dirToTarget); // 타겟의 방향 (3개)
        // 거리를 더 큰 값으로 정규화하여 안정화 (맵 크기에 따라 조정)
        sensor.AddObservation(Vector3.Distance(transform.localPosition, target.localPosition) / 100f); 
        sensor.AddObservation(transform.forward); // 내가 바라보는 방향 (3개)
        // 현재 속도 정보 추가 (AI가 상태를 더 잘 파악하게 함)
        sensor.AddObservation(currentMoveSpeed / moveSpeed);
        sensor.AddObservation(currentTurnSpeed / turnSpeed);
    }

    public override void OnActionReceived(ActionBuffers actions)
    {
        currentMoveInput = actions.ContinuousActions[0];
        currentTurnInput = actions.ContinuousActions[1];

        // 1. 이동 처리
        ProcessMovement();

        // 타겟과의 현재 거리 계산 (다른 함수들에서 공통으로 쓰임)
        float currentDistance = Vector3.Distance(transform.localPosition, target.localPosition);

        // 2. 보상 계산
        CalculateRewards(currentDistance);

        // 3. 실시간 서버 통신 (0.5초마다)
        HandleTelemetry(currentDistance);

        // 4. 에피소드 종료 조건 확인
        CheckEpisodeEnd(currentDistance);
    }

    // ==========================================
    // 🛠️ 아래부터는 분리해낸 깔끔한 헬퍼 함수들
    // ==========================================

    // 🚗 1. 차를 움직이는 역할만 전담!
    private void ProcessMovement()
    {
        float targetMove = currentMoveInput * moveSpeed;
        float targetTurn = currentTurnInput * turnSpeed;

        currentMoveSpeed = Mathf.Lerp(currentMoveSpeed, targetMove, Time.deltaTime * smoothTime);
        currentTurnSpeed = Mathf.Lerp(currentTurnSpeed, targetTurn, Time.deltaTime * smoothTime);

        transform.Translate(Vector3.forward * currentMoveSpeed * Time.deltaTime);
        transform.Rotate(Vector3.up * currentTurnSpeed * Time.deltaTime);

        timeElapsed += Time.deltaTime;
    }

    // 🎁 2. 당근과 채찍(보상/감점) 역할만 전담!
    private void CalculateRewards(float currentDistance)
    {
        if (currentMoveInput < 0f)
        {
            AddReward(-0.05f); // 후진 감점
        }

        // 💡 타겟을 향해 똑바로 고개를 돌리고 있는지 확인 (내적 사용)
        Vector3 dirToTarget = (target.localPosition - transform.localPosition).normalized;
        float facingDot = Vector3.Dot(transform.forward, dirToTarget);

        // 정면(1.0)에 가까울수록, 그리고 엑셀을 밟고 있을 때 보상을 줌
        if (facingDot > 0.7f && currentMoveSpeed > 0.1f)
        {
            AddReward(facingDot * 0.01f); // 올바른 방향으로 전진할 때 폭풍 칭찬!
        }

        Vector3 velocity = (transform.localPosition - lastPosition) / Time.deltaTime; // 이전 위치 저장 필요
        float movingTowardsTarget = Vector3.Dot(velocity.normalized, dirToTarget);

        if (movingTowardsTarget > 0)
        {
            AddReward(0.01f * movingTowardsTarget); // 타겟 방향으로 '움직이면' 보상
        }

        // 제자리에서 뱅글뱅글 도는 것 방지 (임계값 상향 및 감점 완화)
        if (Mathf.Abs(currentTurnInput) > 0.8f && Mathf.Abs(currentMoveInput) < 0.1f)
        {
            AddReward(-0.001f);
        }

        // 입력은 강한데 실제 속도가 현저히 낮을 때만 감점 (벽 충돌 감지)
        float actualSpeed = velocity.magnitude;
        if (Mathf.Abs(currentMoveInput) > 0.5f && Mathf.Abs(currentMoveSpeed) > 0.5f && actualSpeed < Mathf.Abs(currentMoveSpeed) * 0.1f)
        {
            AddReward(-0.005f);
        }

        // 기존 거리 단축 보상
        if (currentDistance < lastDistance)
        {
            AddReward(0.005f); // 방향 보상이 세졌으니 거리 보상은 살짝 줄임
        }

        lastDistance = currentDistance; // 다음 프레임 비교를 위해 업데이트
        lastPosition = transform.localPosition; // 다음 프레임 속도 계산을 위해 업데이트

        // 시간 끌기 방지용 미세 감점 (너무 높으면 차가 포기해버리니 조심!)
        AddReward(-0.001f);
    }

    // 📡 3. 0.5초마다 통신병에게 데이터를 넘기는 역할 전담!
    private void HandleTelemetry(float currentDistance)
    {
        telemetryTimer += Time.deltaTime;
        if (telemetryTimer >= telemetryInterval)
        {
            telemetryTimer = 0f; // 타이머 초기화

            if (apiManager != null)
            {
                TelemetryData tData = new TelemetryData
                {
                    agentName = gameObject.name,                    
                    moveSpeed = currentMoveSpeed,
                    turnSpeed = currentTurnSpeed,
                    remainDistance = currentDistance,
                    position = transform.localPosition
                };
                apiManager.SendTelemetry(tData);
            }
        }
    }

    // 🏁 4. 도착하거나 떨어졌는지 확인하고 에피소드 끝내는 역할 전담!
    private void CheckEpisodeEnd(float currentDistance)
    {
        // 타겟 도착!
        if (currentDistance < 1.0f)
        {
            if (apiManager != null)
            {
                apiManager.SendLog(gameObject.name, "Success", StepCount);
            }

            float averageSpeed = timeElapsed > 0.01f ? (initialDistance / timeElapsed) : 0f;
            SetReward(1.0f + (averageSpeed * 0.1f));

            EndEpisode();
        }

        // 낭떠러지로 추락!
        if (transform.localPosition.y < -1)
        {
            SetReward(-1.0f);
            EndEpisode();
        }
    }

    public override void Heuristic(in ActionBuffers actionsOut)
    {
        var continuousActions = actionsOut.ContinuousActions;
        continuousActions[0] = Input.GetAxis("Vertical");
        continuousActions[1] = Input.GetAxis("Horizontal");
    }
}