using UnityEngine;
using UnityEngine.Networking;
using System.Collections;

// 💡 서버로 보낼 JSON 데이터 껍데기
[System.Serializable]
public class AgentLogData
{
    public string agentName;
    public string eventType;
    public int stepCount;
}

[System.Serializable]
public class TelemetryData
{
    public string agentName;
    public float moveSpeed;           // 속도
    public float turnSpeed;
    public float remainDistance;  // 남은 거리
    public Vector3 position;      // 현재 위치
}

public class ApiManager : MonoBehaviour
{
    private string serverUrl = "http://localhost:3000/api/log";
    private string telemetryUrl = "http://localhost:3000/api/telemetry";

    // 외부(CarAgent)에서 편하게 호출할 수 있는 공개 함수
    public void SendLog(string agentName, string eventType, int steps)
    {
        StartCoroutine(SendLogCoroutine(agentName, eventType, steps));
    }

    // 실제 비동기 통신이 일어나는 곳
    private IEnumerator SendLogCoroutine(string agentName, string eventType, int steps)
    {
        AgentLogData logData = new AgentLogData
        {
            agentName = agentName,
            eventType = eventType,
            stepCount = steps
        };

        string jsonData = JsonUtility.ToJson(logData);

        using (UnityWebRequest request = new UnityWebRequest(serverUrl, "POST"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.ConnectionError || request.result == UnityWebRequest.Result.ProtocolError)
            {
                Debug.Log($"[API 전송 실패] 서버가 닫혀있나 봐요: {request.error}");
            }
            else
            {
                Debug.Log($"[API 전송 성공!] 서버 응답: {request.downloadHandler.text}");
            }
        }
    }

    public void SendTelemetry(TelemetryData data)
    {
        StartCoroutine(SendTelemetryCoroutine(data));
    }

    private IEnumerator SendTelemetryCoroutine(TelemetryData data)
    {
        string jsonData = JsonUtility.ToJson(data);
        using (UnityWebRequest request = new UnityWebRequest(telemetryUrl, "POST"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            // 주의🚨: 0.5초마다 쏘는 거라 여기에 Debug.Log 찍으면 유니티 렉 걸려!
            // 그래서 성공/실패 로그는 쿨하게 생략하는 게 좋아.
        }
    }
}