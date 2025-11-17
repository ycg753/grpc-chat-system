# gRPC 기반 채팅 시스템

이 저장소는 `ChatSystem_SDD.md`의 설계를 따라서 `.NET 8` 기반의 gRPC 서버(`ChatServer`)와 WinForms 클라이언트(`ChatClient`)를 구현합니다. 서버는 콘솔로 실행되며, 클라이언트는 WinForms UI를 제공합니다.

## 준비 사항
- .NET SDK 8.0 이상  
- Windows에서 WinForms 클라이언트를 실행할 수 있는 환경

## 빌드
1. 루트에서 솔루션 빌드
   ```bash
   dotnet build ChatSystem.sln
   ```
2. gRPC `.proto` 정의(`Protos/ChatService.proto`)는 `ChatSystem_SDD.md` 5장과 동일하며, 두 프로젝트가 각각 서버/클라이언트 코드를 생성하도록 `{Project}/csproj`에서 포함하였습니다.

## 실행
1. 서버 실행 (SDD 4.2의 `GrpcChatService` 기준)
   ```bash
   dotnet run --project ChatServer/ChatServer.csproj
   ```
   - 서버는 `http://localhost:5000`에서 gRPC 서비스를 노출합니다.
   - 접속/방 생성/종료 이벤트는 콘솔에 로깅됩니다 (`ILogger`).
2. 클라이언트 실행 (SDD 4.3의 Form 흐름)
   ```bash
   dotnet run --project ChatClient/ChatClient.csproj
   ```
   - 로그인 폼에서 닉네임 입력 → `Connect` 호출 → 방 목록 폼 이동
   - 방 목록 폼에서 방 생성, 새로고침, 선택한 방 입장 등을 수행할 수 있습니다.

## 시나리오 검증 (SDD 7장 기준)
각 흐름은 아래 절차를 따라 로그와 UI를 확인하여 검증합니다.

1. **접속 / 종료 (7.1, 7.4)**
   - 클라이언트에서 닉네임 입력 후 `Connect`.
   - 서버 콘솔에서 `새 사용자 접속`, `사용자 접속 종료` 로그를 확인.
   - `Disconnect` 버튼 또는 클라이언트 종료 시 `Disconnect` RPC가 호출되어 세션이 정리됩니다.

2. **채팅방 생성 / 목록 조회 (7.2)**
   - `RoomListForm`의 `방 생성`으로 새로운 방을 등록합니다.
   - 서버 로그에 방 생성 항목이 출력되며, `ListRooms` 버튼으로 확인할 수 있습니다.

3. **채팅방 입장 및 메시지 송수신 (7.3)**
   - 원하는 방 선택 후 `입장`을 누르면 `ChatRoomForm`이 오픈되고 JoinRoom 스트리밍 RPC가 요청됩니다.
   - 메시지 입력 후 `전송` → 서버는 `RoomManager`를 통해 모든 참여자에게 브로드캐스트합니다.
   - 실시간 메시지는 UI 텍스트 박스와 서버 로그(브로드캐스트)에서 확인 가능합니다.

4. **예외 처리 (SDD 8장)**
   - 존재하지 않는 방 ID로 JoinRoom을 시도하면 서버는 `RpcException`을 던지므로 클라이언트에서 연결 실패 메시지를 확인합니다.
   - 서버가 종료되거나 스트림이 끊기면 채팅창에 시스템 메시지가 표시됩니다.

## 참고
- `ChatSystem_SDD.md` 전체를 참고하면 메시지/세션/룸 모델(`6장`)과 시나리오(`7장`)를 코드에 그대로 반영하였습니다.
- 추가로 필요한 개선 사항(인증, DB 저장 등)은 SDD 9장의 확장 목록을 따릅니다.





