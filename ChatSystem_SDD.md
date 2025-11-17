# SDD - gRPC 기반 채팅 프로그램  
**(.NET 8.0 / Server: Console / Client: WinForms)**

## 1. 문서 개요

### 1.1 목적
본 문서는 .NET 8.0과 gRPC를 사용하는 간단한 채팅 시스템의 설계 내용을 기술한다.  
서버는 콘솔 애플리케이션, 클라이언트는 WinForms 기반으로 구현하며 다음 기능을 제공한다.

- 클라이언트 접속 / 종료
- 채팅방 생성
- 채팅방 목록 조회
- 채팅 메시지 송수신

### 1.2 범위
- 단일 서버 인스턴스 기준
- 인증/권한 제외
- 데이터는 메모리에 저장 (프로토타입 용도)

### 1.3 용어 정의
| 용어 | 설명 |
|------|------|
| 클라이언트(Client) | WinForms 기반 채팅 UI 프로그램 |
| 서버(Server) | gRPC 서비스를 제공하는 콘솔 애플리케이션 |
| 채팅방(Room) | 여러 사용자가 메시지를 주고받는 논리 공간 |
| 세션(Session) | 서버에 접속한 사용자의 연결 상태 |

## 2. 시스템 개요

### 2.1 구성 요소
- **ChatServer (Console)**  
  gRPC 서버 호스팅, 세션 관리, 채팅방 관리, 메시지 브로드캐스트
- **ChatClient (WinForms)**  
  접속 UI, 채팅방 UI, 메시지 송수신

### 2.2 통신 방식
- Protocol: **gRPC (HTTP/2)**
- Format: **Protocol Buffers**
- 패턴:
  - Connect, Disconnect, CreateRoom, ListRooms → Unary RPC
  - JoinRoom → 양방향 스트리밍

## 3. 요구사항

### 3.1 기능 요구사항

#### 접속/종료
- RQ-F-01: 사용자는 이름을 입력하여 서버에 접속할 수 있다.
- RQ-F-02: 서버는 고유 ClientId를 발급한다.
- RQ-F-03: 클라이언트는 종료 시 Disconnect를 호출한다.
- RQ-F-04: 서버는 세션을 정리한다.

#### 채팅방 관리
- RQ-F-05: 사용자는 채팅방을 생성할 수 있다.
- RQ-F-06: 서버는 채팅방 정보를 메모리로 관리한다.
- RQ-F-07: 사용자는 채팅방 목록을 조회할 수 있다.
- RQ-F-08: 사용자는 채팅방에 입장할 수 있다.

#### 메시지 송수신
- RQ-F-09: 사용자는 채팅방에서 메시지를 전송할 수 있다.
- RQ-F-10: 서버는 참여자에게 메시지를 브로드캐스트한다.
- RQ-F-11: 클라이언트는 실시간 메시지를 수신한다.

### 3.2 비기능 요구사항
- RQ-NF-01: 개발 언어는 C# (.NET 8.0)이다.
- RQ-NF-02: 통신 프로토콜은 gRPC이다.
- RQ-NF-03: 최대 10명의 동시 접속을 지원한다.
- RQ-NF-04: 서버 장애시 복구 없음.
- RQ-NF-05: 단일 서버 기준.

## 4. 아키텍처 설계

### 4.1 전체 구조
- **Client (WinForms UI)**
- **Server**
  - gRPC ChatService
  - SessionManager
  - RoomManager
  - Domain Models

### 4.2 서버 구조

#### 주요 컴포넌트
- **GrpcChatService**
  - Connect / Disconnect
  - CreateRoom / ListRooms
  - JoinRoom (Streaming)

- **SessionManager**
  - ClientId ↔ 세션 매핑
  - 세션 등록/삭제

- **RoomManager**
  - Room 목록 관리
  - 참여자 관리
  - 메시지 브로드캐스트

### 4.3 클라이언트 구조

#### 주요 Form(UI)
- LoginForm  
  접속 정보 입력 → Connect 호출

- RoomListForm  
  방 목록 조회 / 방 생성 / 방 입장

- ChatRoomForm  
  스트리밍 메시지 송수신

#### 서비스
- GrpcChatClient  
  gRPC 호출 래퍼

## 5. gRPC 인터페이스 (.proto)

```proto
syntax = "proto3";

option csharp_namespace = "Chat.Grpc";

package chat;

message ConnectRequest {
  string user_name = 1;
}

message ConnectResponse {
  string client_id = 1;
  string message = 2;
  bool success = 3;
}

message DisconnectRequest {
  string client_id = 1;
}

message DisconnectResponse {
  bool success = 1;
}

message CreateRoomRequest {
  string client_id = 1;
  string room_name = 2;
}

message CreateRoomResponse {
  bool success = 1;
  string room_id = 2;
  string message = 3;
}

message ListRoomsRequest {}

message RoomInfo {
  string room_id = 1;
  string room_name = 2;
  string owner_client_id = 3;
}

message ListRoomsResponse {
  repeated RoomInfo rooms = 1;
}

message JoinRoomRequest {
  string room_id = 1;
  string client_id = 2;
  string user_name = 3;
  string content = 4;
  bool is_system = 5;
}

message JoinRoomResponse {
  string room_id = 1;
  string client_id = 2;
  string user_name = 3;
  string content = 4;
  int64 sent_time = 5;
  bool is_system = 6;
}

service ChatService {
  rpc Connect(ConnectRequest) returns (ConnectResponse);
  rpc Disconnect(DisconnectRequest) returns (DisconnectResponse);

  rpc CreateRoom(CreateRoomRequest) returns (CreateRoomResponse);
  rpc ListRooms(ListRoomsRequest) returns (ListRoomsResponse);

  rpc JoinRoom(stream JoinRoomRequest) returns (stream JoinRoomResponse);
}
```

## 6. 데이터 모델 설계

### 6.1 ChatSession
| 필드 | 타입 | 설명 |
|------|------|------|
| ClientId | string | 고유 ID |
| UserName | string | 사용자명 |
| ConnectedAt | DateTime | 접속 시각 |
| Streams | List\<stream\> | 방 스트림 목록 |

### 6.2 ChatRoom
| 필드 | 타입 | 설명 |
|------|------|------|
| RoomId | string | 방 ID |
| RoomName | string | 방 이름 |
| OwnerClientId | string | 생성자 ID |
| Participants | List\<ClientId\> | 참여자 목록 |

### 6.3 ChatMessage
| 필드 | 타입 | 설명 |
|------|------|------|
| MessageId | string | 메시지 ID |
| RoomId | string | 방 ID |
| SenderId | string | 보낸 사람 |
| SenderName | string | 보낸 사람 이름 |
| Content | string | 내용 |
| SentTime | DateTime | 전송 시간 |

## 7. 주요 시나리오

### 7.1 접속
1. LoginForm → Connect RPC 호출  
2. 서버가 ClientId 발급  
3. RoomListForm 이동

### 7.2 채팅방 생성
1. RoomListForm에서 CreateRoom 호출  
2. 서버가 RoomId 생성  
3. 방 목록 갱신

### 7.3 채팅방 입장 + 메시지 송수신
1. JoinRoom(Streaming) 호출  
2. 서버에서 스트림 등록  
3. 메시지 전송 → 서버 브로드캐스트  
4. 클라이언트 UI에 표시

### 7.4 종료
1. Disconnect RPC 호출  
2. 서버가 세션 및 Room 참가자 정리  
3. 클라이언트 종료

## 8. 예외 처리

### 서버
- 존재하지 않는 RoomId → Error
- 유효하지 않은 ClientId → Error
- 예기치 못한 오류 → 로그 후 ErrorMessage 반환

### 클라이언트
- 서버 연결 실패 → 재시도
- 스트림 끊김 → UI 알림
- 메시지 실패 → 사용자에게 메시지 표시

## 9. 향후 확장
- 사용자 인증 추가
- DB 저장
- 파일 전송
- 채팅 로그 조회
- 웹/WPF 클라이언트 추가
- 서버 확장 및 메시지 브로커 연결
