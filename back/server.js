const express = require("express");
const cors = require("cors");
const app = express();
const port = 3000;

// CORS 설정: 프론트엔드(React)에서 접근 가능하도록 허용
app.use(cors());

// 유니티가 보내는 JSON 데이터를 읽을 수 있게 해주는 마법의 코드
app.use(express.json());

// SSE 클라이언트 목록 (프론트엔드 브라우저 탭들)
let sseClients = [];

// 📡 프론트엔드 실시간 통신을 위한 엔드포인트 세팅 (Server-Sent Events)
app.get("/api/stream", (req, res) => {
  // SSE 연결을 위한 필수 헤더
  res.setHeader("Content-Type", "text/event-stream");
  res.setHeader("Cache-Control", "no-cache");
  res.setHeader("Connection", "keep-alive");
  
  // 클라이언트 목록에 현재 응답 객체 추가
  sseClients.push(res);
  console.log(`[SSE 연결됨] 현재 접속 중인 클라이언트 수: ${sseClients.length}`);

  // 연결이 끊어지면 목록에서 제거
  req.on("close", () => {
    sseClients = sseClients.filter(client => client !== res);
    console.log(`[SSE 연결 끊김] 현재 접속 중인 클라이언트 수: ${sseClients.length}`);
  });
});

// 클라이언트들에게 데이터 뿌리는 헬퍼 함수
const broadcastToFrontend = (eventType, data) => {
  sseClients.forEach(client => {
    // SSE 데이터 포맷 강제 (event: ... \n data: ... \n\n)
    client.write(`event: ${eventType}\n`);
    client.write(`data: ${JSON.stringify(data)}\n\n`);
  });
};

// 🎯 유니티가 'POST' 방식으로 완료 로그 쏘면 여기서 받아먹음!
app.post("/api/log", (req, res) => {
  console.log("====================================");
  console.log("🚀 유니티에서 AI 훈련 데이터가 도착했어!");
  console.log("받은 데이터:", req.body);
  console.log("====================================");

  // 프론트엔드에 도착 로그 실시간 브로드캐스팅!
  broadcastToFrontend("log", req.body);

  // 유니티한테 "잘 받았어!" 라고 답장(응답) 보내기
  res.send("데이터 꿀꺽 잘 먹었습니다! 냠냠😋");
});

// 💡 유니티가 0.5초마다 쏘는 실시간 텔레메트리 받는 곳
app.post("/api/telemetry", (req, res) => {
  // 유니티에서 보낸 이름 그대로 꺼내오기!
  const { agentName, moveSpeed, turnSpeed, remainDistance, position } = req.body;

  // 콘솔 창에 보기 좋게 한 줄로 정렬해서 출력
  console.log(
    `[실시간 상태] 🚗 ${agentName} | 전진: ${moveSpeed.toFixed(2)} | 회전: ${turnSpeed.toFixed(2)} | 남은거리: ${remainDistance.toFixed(2)} | 위치: [${position.x.toFixed(1)}, ${position.y.toFixed(1)}, ${position.z.toFixed(1)}]`,
  );

  // 프론트엔드 대시보드 화면에 실시간 차량 상태 뿌리기!
  broadcastToFrontend("telemetry", req.body);

  res.send("ok");
});

// 서버 켜기
app.listen(port, () => {
  console.log(
    `📡 서버 켜짐! http://localhost:${port} 에서 유니티의 연락을 기다리는 중...`,
  );
});
