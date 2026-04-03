import React, { useEffect, useState } from 'react';
import './index.css';

function App() {
  const [telemetry, setTelemetry] = useState(null);
  const [logs, setLogs] = useState([]);
  const [connected, setConnected] = useState(false);

  useEffect(() => {
    // 백엔드의 SSE 엔드포인트에 접속
    const eventSource = new EventSource('http://localhost:3000/api/stream');

    eventSource.onopen = () => {
      console.log('✅ 백엔드 SSE 서버와 연결되었습니다.');
      setConnected(true);
    };

    // 실시간 텔레메트리 리스너 (커스텀 이벤트 "telemetry")
    eventSource.addEventListener('telemetry', (e) => {
      const data = JSON.parse(e.data);
      setTelemetry(data);
    });

    // 목적지 도착 로그 리스너 (커스텀 이벤트 "log")
    eventSource.addEventListener('log', (e) => {
      const data = JSON.parse(e.data);
      setLogs((prev) => [data, ...prev].slice(0, 50)); // 최근 50개까지만 유지
    });

    eventSource.onerror = (err) => {
      console.error('SSE 에러 발생:', err);
      // 에러 발생 시 재연결 대기 상태로 변경
      if (eventSource.readyState === EventSource.CLOSED) {
        setConnected(false);
      }
    };

    return () => {
      eventSource.close();
    };
  }, []);

  return (
    <div className="dashboard-container">
      <header className="header">
        <h1>자율주행 AI 모니터링 대시보드</h1>
        <p>
          <span className={`status-indicator ${!connected ? 'disconnected' : ''}`} />
          {connected ? '실시간 데이터 수신 중...' : '서버 연결 대기 중...'}
        </p>
      </header>

      <div className="content-grid">
        {/* 왼쪽: 텔레메트리 상태 카드 */}
        <section className="glass-card">
          <h2>🏎️ 실시간 주행 상태 
            {telemetry && <span style={{fontSize: '0.9rem', color: '#94a3b8', marginLeft: 'auto'}}>Agent: {telemetry.agentName || 'Unknown'}</span>}
          </h2>
          {telemetry ? (
            <div className="stat-grid">
              <div className="stat-box">
                <div className="stat-label">이동 속도</div>
                <div className="stat-value">{telemetry.moveSpeed?.toFixed(2) || '0.00'}</div>
              </div>
              <div className="stat-box">
                <div className="stat-label">회전 속도</div>
                <div className="stat-value">{telemetry.turnSpeed?.toFixed(2) || '0.00'}</div>
              </div>
              <div className="stat-box">
                <div className="stat-label">남은 거리</div>
                <div className="stat-value">{telemetry.remainDistance?.toFixed(2) || '0.00'}</div>
              </div>
              <div className="stat-box">
                <div className="stat-label">현재 위치</div>
                <div className="stat-value" style={{fontSize: '1.2rem', marginTop: '0.6rem'}}>
                  {telemetry.position ? `[${telemetry.position.x.toFixed(1)}, ${telemetry.position.y.toFixed(1)}, ${telemetry.position.z.toFixed(1)}]` : '[0, 0, 0]'}
                </div>
              </div>
            </div>
          ) : (
             <div style={{textAlign: 'center', padding: '3rem 1rem', color: '#64748b'}}>
               데이터 수신 대기 중...
             </div>
          )}
        </section>

        {/* 오른쪽: 목적지 도착 로그 리스트 */}
        <section className="glass-card">
          <h2>🏁 목적지 도착 로그 (최근 50건)</h2>
          <div className="log-list">
            {logs.length > 0 ? (
              logs.map((log, index) => (
                <div key={index} className="log-item">
                  <strong>{log.agentName || '알 수 없는 Agent'}</strong> 가 목적지에 도달했습니다! 🎉
                  <br/>
                  <code style={{fontSize: '0.8rem', opacity: 0.7, wordBreak: 'break-all', display: 'block', marginTop: '5px'}}>
                    {JSON.stringify(log)}
                  </code>
                </div>
              ))
            ) : (
              <div style={{textAlign: 'center', padding: '3rem 1rem', color: '#64748b'}}>
                도착 로그 대기 중...
              </div>
            )}
          </div>
        </section>
      </div>
    </div>
  );
}

export default App;
