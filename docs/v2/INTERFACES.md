# 계층 사이 인터페이스 (초안)

계층 L1~L6은 이 문서의 경계로만 맞닿는다. 계층 명세서가 이 문서와 다르면 **이 문서를 먼저 고친다**. 계층 명세서에서 이 문서를 바꿔야 할 일이 생기면 그 명세서 끝의 "인터페이스 변경 요청"에 적는다. 그 요청을 모아 이 문서를 확정한다.

이 문서에서 "있음"은 지금 저장소 코드에 있는 것이고, "새로"는 만들 것이다. 수치(시간, 거리, 횟수)는 코드에 쓰지 않는다. 폰 쪽 수치는 `Config/*.json`, 서버 쪽 수치는 `server/app/settings.py`에 둔다. 이 문서에서는 설정 키 이름만 적는다.

## 0. 한눈에

```
 [외부 스캔기] --I1--> L1 맵 제작 --I3--> L2 서버 <--I5-- L3 IoT 버튼
                        (I2 내부)          |  ^  ^
                                           |  |  +--I10, I11-- L6 웹 화면
                                   I4, I6  |  | I8, I9, I12
                                           v  |
                                         L4 폰 앱 --I7, I13--> L5 훈련 핵심
                                                  <--I8, I9---
```

| 경계 | 만드는 쪽 → 받는 쪽 | 전송 | 형식 정의 | 상태 |
| --- | --- | --- | --- | --- |
| I1 스캔 파일 | 스캔기 → L1 | 파일 | 스캔기 형식 (L1이 문서화) | 새로 |
| I2 맵 초안 | L1 변환기 → L1 편집기 | 파일/JSON | `floor_map_draft.schema.json` | 새로 |
| I3 맵 올리기·검사 | L1 → L2 | HTTP | `map_bundle.schema.json` | 새로 |
| I4 맵 목록·내려받기 | L2 → L4, L6 | HTTP | `map_bundle.schema.json` + 버튼 짝 | 새로 |
| I5 버튼 신호 | L3 → L2 | HTTP | `button_press.schema.json` | 새로 |
| I6 기물 작동 | L2 → L4 | WebSocket | `WsObjectUsed` | 새로 (연결은 있음) |
| I7 의도 | L4 → L5 | C# 인터페이스 | `Intent`, `IInteractionSource` | 있음, 칸 추가 |
| I8 이벤트 로그 | L5 → L4 → L2 | C# 이벤트 / HTTP | `log_event.schema.json` | 있음, 칸 추가 |
| I9 평가 결과 | L5 → L4 → L2 | C# / HTTP | `evaluation_result.schema.json` | 있음 |
| I10 레포트 조회 | L2 → L6 | HTTP | `report_view.schema.json` | 새로 |
| I11 교관 명령·상태 | L6 ↔ L2 | HTTP | `server/app/schemas.py` | 일부 있음 |
| I12 훈련 세션 | L4 ↔ L2 | HTTP + WebSocket | `server/app/schemas.py` | 있음, 칸 추가 |
| I13 공간·몸·분사 | L4 → L5 | C# 인터페이스 | `ISpaceProvider`, `IPlayerRig`, `IContinuousSprayInput` | 있음 |

공통 규칙은 다음과 같다.
- **ID 형식**은 지금 스키마를 따른다. 구역 `z_`, 문·통로 `e_`, 기물 `o_`, NPC `npc_`, 맵 `fm_`. 새로 버튼 `btn_[a-z0-9_]+`를 둔다.
- **좌표**는 건물 좌표(m, y 위, A 원점, B는 +Z 위)다. I2만 예외로 스캔 좌표를 쓴다.
- **시각**:
  - 훈련 안의 시각은 run 시작부터 잰 초(`t`)다.
  - 장치 사이의 시각은 서버가 받은 ISO 8601 시각이다.
  - 버튼의 시계는 믿지 않는다.
- **인증**:
  - 폰과 웹 화면은 기존 기기 토큰(`DEVICE_TOKENS`)을 쓴다.
  - 버튼은 버튼마다 토큰을 둔다(`BUTTON_TOKENS`).
- **오류 응답**: 기존 `ErrorResponse {error: {code, message}}`를 쓴다. 검사 실패는 `issues` 목록을 붙인다(I3).
- **스키마 버전**: 모든 JSON에 `schema_version`을 둔다. 바꾸면 올린다.

---

## I1 스캔 파일 (스캔기 → L1)

- 형식은 고른 스캔기가 정한다(D1). L1 명세서가 기종, 내보내기 방법, 파일 형식을 적는다.
- L1 변환기가 I1에서 반드시 얻어야 하는 것은 다음과 같다. 못 얻으면 그 기종은 쓸 수 없다.
  - 단위 m, 한 좌표계로 이어진 훈련 경로 전체(출발 교실 → 복도 → 계단·출구)
  - 벽 선분, 방(공간) 윤곽
  - 문·통로: 위치, 폭, 높이, 문짝 유무
  - 바닥 높이. 계단은 층 사이 연결로만 쓴다.
- 얻으면 좋은 것: 천장 높이, 창, 방 종류 추정.

## I2 맵 초안 (L1 변환기 → L1 편집기)

L1 안의 경계다. 그래도 스키마로 고정한다. 스캔기를 바꿔도 편집기를 고치지 않기 위해서다.

- 새 스키마 `floor_map_draft.schema.json`을 둔다. `floor_map`과 같은 모양이고, 다른 점은 다음과 같다.
  - `frame: "scan"`: 좌표가 스캔기 좌표(m, y 위)다. `anchors`가 없다.
  - `zones[].type`에 `"unknown"`을 허용한다. `name`은 비어도 된다.
  - `edges[].from/to`는 변환기가 기하로 정한다. 문이 한 공간에만 닿으면(바깥 문) `to: null`을 허용한다. 편집기에서 출구 구역을 만들어 잇는다.
  - `edges[].handle`, `side_from_handle`은 비어도 된다.
  - `objects`, `npcs`, `fire`, `checks`는 비어 있다.
  - `source: {scanner, file, scanned_at}`
- 편집기는 사람이 A·B를 고르는 순간 모든 좌표를 건물 좌표로 바꾼다. 바꾼 결과는 `floor_map` 모양이 된다.
  - 맞추는 변환은 수평 회전과 평행 이동뿐이다. 크기는 바꾸지 않는다.
  - A·B는 스캔에 찍힌 바닥 모서리(벽과 바닥이 만나는 꼭짓점)에서만 고른다.
  - A와 B 사이 거리는 `anchors.min_baseline_m` 이상이어야 한다.

## I3 맵 올리기·검사 (L1 → L2)

**맵 묶음(map bundle)**: 새 스키마 `map_bundle.schema.json`.

```
{
  "schema_version": 1,
  "floor_map": { ...floor_map.schema.json... },
  "scenarios": [ { ...scenario.schema.json... } ],   // 1개 이상
  "files": ["a.jpg", "b.jpg"]                        // anchors 안내 사진 이름
}
```

- 맵과 시나리오를 한 묶음으로 올린다. 시나리오는 그 맵의 구역·문·기물 ID를 가리킨다(불 위치, 처음 문 상태, 막힌 통로, NPC, 단서, 제한 시간). 그래서 맵 없이 따로 존재할 수 없다.
- `floor_map.anchors`의 키는 `A`/`B`로 통일한다. 폰이 `a`/`b`로 쓰던 불일치(12/08)는 L4에서 고친다.

**API (새로)**
| 요청 | 하는 일 | 응답 |
| --- | --- | --- |
| `POST /maps/validate` | 묶음 검사만 하고 저장하지 않음 | `{ok, issues: [...]}` |
| `POST /maps` (multipart: `bundle` JSON + 사진 파일) | 검사 통과 시 새 버전으로 저장 | `{floor_map_id, version}` 또는 422 + `issues` |

- **검사 함수는 서버 하나다.** `contracts/tools/ref_floor_map.py`의 `check`, `check_scenario`, `anchor_clearance`를 서버가 부른다. 편집기는 검사 규칙을 따로 구현하지 않는다. `POST /maps/validate`를 불러 같은 결과를 받는다. 그래서 편집기와 서버의 판단이 어긋날 수 없다.
- `issues[]`: `{path, code, message_ko, target}`
  - `path`: JSON 경로
  - `code`: 영문 고정 코드. 예: `edge_same_zone`, `edge_side_missing`, `zone_unreachable`, `no_exit`
  - `message_ko`: 사람이 읽는 한국어 문장
  - `target`: 문제가 된 `z_`/`e_`/`o_` ID. 편집기가 맵 위에 표시하는 데 쓴다.
- **버전**:
  - `floor_map_id`는 층마다 하나로 유지한다.
  - 올릴 때마다 서버가 `version`을 1씩 올린다. 클라이언트가 보낸 `version`은 무시한다.
  - 저장한 버전은 바꾸지 않는다.

## I4 맵 목록·내려받기 (L2 → L4, L6)

| 요청 | 응답 |
| --- | --- |
| `GET /maps` | `[{floor_map_id, building_id, name, latest_version, updated_at}]` |
| `GET /maps/{fm}/versions/{v}` (`v`=`latest` 허용) | 아래 묶음 |
| `GET /maps/{fm}/versions/{v}/files/{name}` | 안내 사진 |

```
{
  "schema_version": 1,
  "floor_map": {...}, "scenarios": [...],
  "zone_graph": {...},            // 서버가 ref_floor_map.to_zone_graph로 만든 것
  "buttons": [ {"button_id": "btn_ext1", "target_id": "o_ext_1", "label": "소화기1"} ]
}
```

- `zone_graph`는 서버가 만들어 같이 준다. 폰도 Core로 같은 변환을 할 수 있다. 둘이 다르면 계약 시험이 실패한다(지금의 표준 로그 비교와 같은 방식).
- `buttons`는 맵 버전 밖의 **버튼 짝 표**(I11)에서 그 버전에 있는 대상만 골라 붙인 것이다. 폰은 이 표로 "어떤 기물에 버튼이 있는지"를 알고 화면에 표시한다.
- 폰은 마지막으로 받은 묶음을 저장해 둔다. 서버에 닿지 않아도 그 맵으로 정렬할 수 있다. 다만 훈련 시작(I12)에는 서버가 필요하다.

## I5 버튼 신호 (L3 → L2)

버튼은 서버에 HTTP로 직접 보낸다. 중계 브로커(MQTT 등)는 두지 않는다. 망은 훈련용 공유기 하나다(D4).

| 요청 | 본문 | 응답 |
| --- | --- | --- |
| `POST /buttons/{button_id}/press` | `{schema_version, seq, held_ms, battery_pct, fw}` | `{accepted, routed}` |
| `POST /buttons/{button_id}/heartbeat` | `{schema_version, battery_pct, rssi, fw}` | `{ok}` |

- 헤더 `X-Button-Token`: 버튼마다 다른 토큰이다. 서버 `.env`의 `BUTTON_TOKENS`에 둔다.
- `seq`: 버튼이 켜진 뒤 누를 때마다 1씩 오르는 번호다. 서버는 `(button_id, seq)`가 같은 요청을 한 번만 처리한다. 그래서 망이 불안해 버튼이 다시 보내도 괜찮다.
- `held_ms`: 누르고 있던 시간이다. 손잡이 확인처럼 "누르고 있기"가 필요한 기물에 쓴다.
- **연타 무시**: 같은 버튼의 다음 press는 `buttons.debounce_s` 안이면 받되 넘기지 않는다(`accepted: true, routed: false`).
- `routed`: 서버가 I6으로 폰에 넘겼는가. 넘기지 않는 경우는 다음과 같다.
  - 짝이 없는 버튼
  - 그 맵에 진행 중인 run이 없음
  - 연타
- **지연 목표**: 누름 → 폰 반영은 `buttons.max_latency_ms` 이하다(목표 500ms). L2 명세가 측정 방법을 적는다.
- **heartbeat**: `buttons.heartbeat_s`마다 보낸다. 서버는 마지막 수신 시각과 배터리를 교관 화면(I11)에 보여 준다.

## I6 기물 작동 (L2 → L4)

기존 WebSocket `/ws/device/{device_id}`에 메시지 종류를 하나 더한다.

```
{ "type": "object_used",
  "run_id": "...", "press_id": "p_...", "target_id": "o_ext_1",
  "source": "button" | "staff",
  "held_s": 0.6,
  "server_time": "2026-12-11T10:00:00.123+09:00" }
```

- **보낼 곳**: 버튼 짝 표로 `(floor_map_id, target_id)`를 찾는다. 그 맵에서 진행 중인 run(I12)의 기기로만 보낸다. 한 맵에는 진행 중인 run이 하나뿐이다.
- 폰은 받으면 `{"type": "object_used_ack", "press_id": ...}`를 돌려보낸다. 서버는 ack 여부를 교관 화면에 "반영됨/안 됨"으로 보여 준다.
  - 서버는 다시 보내지 않는다. 늦게 도착한 조작이 엉뚱한 때 반영되는 것보다, 교관이 보고 대신 누르는 편이 안전하다.
- 폰은 같은 `press_id`를 두 번 처리하지 않는다.
- 폰의 상태가 훈련 중(Fire, PreFire)이 아니면 받기만 하고 무시한다. ack에 `ignored: true`를 붙인다.

## I7 의도 (L4 → L5)

있는 계약 `Runtime/Contracts/PlatformContracts.cs`의 `Intent`와 `IInteractionSource`를 쓴다.

- **바뀌는 점**: `Intent`에 출처 칸을 더한다. `InputSource { Local, Button, Staff }`. `Local`은 볼륨 키와 시선 선택이다. L5는 이 값을 I8 이벤트의 `data.source`에 그대로 남긴다. 평가는 출처를 보지 않는다.
- 버튼으로 들어온 의도는 **거리 검사를 하지 않는다**. 실제 버튼을 누르려면 그 자리에 있어야 하고, 대신 누르기는 원래 멀리서 누르는 것이다. 대신 L5는 그때 머리와 대상 사이 거리를 `data.dist_m`에 남긴다. 레포트에서 이상한 경우를 찾는 데 쓴다.
- **기물 종류 → 의도** 변환은 L4 입력 어댑터가 한다. 표는 다음과 같다. L5가 같은 결과(아래 "남는 이벤트")를 내는지 L5 명세가 확인한다.

| 대상 | 버튼 한 번 | 남는 이벤트 (I8) |
| --- | --- | --- |
| `alarm` | `Use(o_)` | ALARM_PRESSED |
| `elevator_button` | `Use(o_)` | ELEVATOR_CALL |
| `extinguisher` | `Grab(o_)` | PICKUP. 이후 분사는 I13 |
| `towel` | `Grab(o_)` 뒤 `TowelToggle` | PICKUP, TOWEL_EQUIP |
| `faucet` | `Use(o_, HoldSeconds = 수도 설정 시간)` | TOWEL_WET (수건을 들고 있을 때) |
| `phone`, `document`, `bag` | `Grab(o_)` | PICKUP (essential은 시나리오가 정함) |
| 문 손잡이 (`e_`) | `HandleCheck(e_, HoldSeconds = 손잡이 설정 시간)` | HANDLE_CHECK |
| `window` | 쓰지 않음 (범위 밖) | — |

- 볼륨 키와 시선 선택(있음)으로 내는 의도: NPC에게 말하기(`TalkTo`), 소지품 내려놓기(`Drop`), 중단(`Abort`).
- 쓰지 않는 의도: `ToggleDoor`. 실제 문은 학생이 실제로 연다. 문을 지나간 것은 L5가 위치로 판단한다(I8의 DOOR_OPEN).
- 손 인식으로 내던 의도와 손 관련 인터페이스(`IAimSource`의 손 광선)는 폰에서 쓰지 않는다. `SprayAim`은 손이 없으면 화면 중앙으로 간다. 이 동작은 지금 코드에 있다.

## I8 이벤트 로그 (L5 → L4 → L2)

있는 `log_event.schema.json`과 `POST /runs/{rid}/events`를 쓴다. 기존 규칙도 그대로다: `seq`는 1부터 빠짐없이, 서버는 `last_seq`를 돌려주고, 폰은 그 다음부터 다시 보낸다.

바뀌는 점은 다음과 같다(모두 `data` 안이라 스키마의 공통 칸은 그대로다).
- `RUN_START.data`에 `floor_map_id`, `floor_map_version`, `scenario_id`를 더한다. 학생 번호는 넣지 않는다. 학생 번호는 서버 session에만 있다(D6).
- 조작 이벤트(ALARM_PRESSED, ELEVATOR_CALL, PICKUP, USE, TOWEL_EQUIP, TOWEL_WET, HANDLE_CHECK, EXTINGUISH)의 `data`에 다음을 더한다.
  - `source`
  - 버튼이면 `press_id`
  - `dist_m`
- **DOOR_OPEN**: 처음에 닫혀 있던 문(`door_open: false`)의 문틀을 머리가 처음 지나갈 때 L5가 남긴다. `data.checked_before`의 뜻(같은 문의 HANDLE_CHECK가 `door_check.check_window` 안에 있었나)은 그대로다. 손잡이 버튼이 없는 문은 `data.checkable: false`를 남기고 평가에서 뺀다(D2, D3).
- **ABORT**: `data.by`(`trainee`, `staff`, `system`)와 `data.reason`(`trainee_request`, `staff_request`, `tracking_lost`, `network`)을 둔다. 추적 상실은 이어 하지 않고 ABORT로 끝낸다(D7).

## I9 평가 결과 (L5 → L4 → L2)

- 있는 `evaluation_result.schema.json`, `POST /runs/{rid}/finish`를 그대로 쓴다.
- **정본은 폰의 결과다.** 서버는 받은 이벤트로 `ref_eval.py`를 다시 돌려 비교만 한다. 결과는 `server_check: {match, diff}`로 run에 붙여 레포트 조회(I10)에 보여 준다.
- 레포트 문장(`POST /runs/{rid}/report`, LLM)은 있는 그대로다. LLM은 문장만 쓰고 점수는 만들지 않는다.

## I10 레포트 조회 (L2 → L6)

| 요청 | 응답 |
| --- | --- |
| `GET /reports?participant=2-3-&floor_map_id=&from=&to=` | `[{run_id, participant_code, floor_map_id, floor_map_version, started_at, outcome, total_pct}]`. `participant`는 앞부분 일치로 거른다(반 단위 보기) |
| `GET /reports/{run_id}` | `{run, evaluation, report_text, path, staff_inputs, server_check}` |
| `GET /reports/summary?participant=&floor_map_id=` | 항목별 평균 점수, 가장 많이 놓친 항목, 결과별 인원 |

- `path`: SAMPLE 이벤트의 `[t, x, z, zone]` 목록이다. 뷰어는 그 run의 맵 버전(I4)을 받아 그 위에 그린다.
- `staff_inputs`: `source: staff`인 조작의 목록이다.
- 인증은 기기 토큰이다. 학생 로그인은 없다(D8).

## I11 교관 명령·상태 (L6 ↔ L2)

| 요청 | 하는 일 | 상태 |
| --- | --- | --- |
| `GET /staff/devices` | 폰 연결·진행 상태 | 있음 |
| `POST /staff/abort/{device_id}` | 훈련 중단 → 폰에 `abort` | 있음 |
| `GET /staff/runs/active` | 맵별 진행 중인 run | 새로 |
| `GET /staff/buttons` | 버튼마다 짝, 마지막 신호 시각, 배터리, 마지막 press와 ack | 새로 |
| `PUT /maps/{fm}/buttons/{button_id}` `{target_id, label}` | 버튼 짝 정하기·바꾸기 (맵 버전이 바뀌지 않음) | 새로 |
| `DELETE /maps/{fm}/buttons/{button_id}` | 짝 풀기 | 새로 |
| `POST /staff/press` `{floor_map_id, target_id}` | 대신 누르기. I5와 같은 길을 `source: staff`로 탄다 | 새로 |

- 버튼 짝 표는 `(floor_map_id, button_id) → target_id`다. 한 버튼은 한 맵에서 한 대상에만 묶인다. 한 대상에 여러 버튼을 묶어도 된다.
- 설치 확인(흐름 3a)은 교관 화면의 버튼 목록에서 버튼을 눌러 "방금 눌림"이 뜨는지 보는 것으로 한다. 진행 중인 run이 없으면 `routed: false`라 폰에는 가지 않는다.

## I12 훈련 세션 (L4 ↔ L2)

| 요청 | 바뀌는 점 |
| --- | --- |
| `POST /sessions` | `building_id` 대신 `floor_map_id`, `floor_map_version`을 받는다. `participant_code`는 학년-반-번호 형식이다(예 `2-3-15`, 정규식은 L2 명세). `device_id`는 그대로 |
| `POST /sessions/{sid}/runs` | `scenario_id`가 그 맵 버전의 시나리오인지 확인한다. **그 맵에 진행 중인 run이 있으면 409 `map_busy`** |
| `POST /runs/{rid}/finish` | run을 끝냄 → 그 맵이 비어 다음 run 가능 |
| WebSocket `status` (있음) | 진행 상태. `runs.stale_s` 동안 status·events가 없으면 서버가 run을 `aborted(network)`로 닫는다 |
| WebSocket `abort` (있음) | 교관 중단 |

- 폰은 착용 전에 run을 만든다(흐름 6). 그래야 착용·브리핑 중에도 버튼 신호가 갈 곳이 정해진다. 다만 브리핑 중의 `object_used`는 I6 규칙대로 무시한다.

## I13 공간·몸·분사 (L4 → L5)

있는 인터페이스를 그대로 쓴다.
- `ISpaceProvider { Ready, BuildingToWorld }`: L4의 A·B 정렬이 만든다. 이 값이 있어야 맵을 실제 공간에 겹칠 수 있다.
- `IPlayerRig { Head, Forward, StandingHeight }`: 폰 카메라 위치가 머리다. `StandingHeight`는 착용 후 서 있는 자세에서 잰다(있음).
- `IContinuousSprayInput { SprayHeld }`: 소화기를 든 동안 볼륨 키를 누르고 있으면 분사한다. 방향은 화면 중앙이다(`SprayAim` 폴백).

**추적 상실 규칙 (D7)**
- 훈련 중 `ISpaceProvider.Ready`가 `tracking.lost_grace_s` 넘게 false이면 L5가 `ABORT(by: system, reason: tracking_lost)`로 run을 끝낸다.
- 그보다 짧게 끊겼다 돌아오면 이어 간다. 끊긴 동안의 SAMPLE은 남기지 않는다.
- L4는 끊긴 동안 화면에 "멈추세요"를 띄운다.

---

## 계층별 책임 요약

| 계층 | 만드는 경계 | 받는 경계 |
| --- | --- | --- |
| L1 맵 제작 | I2, I3 | I1, I3 응답(issues) |
| L2 서버 | I4, I6, I10, I11 응답, I12 응답 | I3, I5, I8, I9, I11, I12 |
| L3 IoT 버튼 | I5 | I5 응답 |
| L4 폰 앱 | I7, I13, I8·I9 전송, I12 요청 | I4, I6, I12 응답, I8·I9(L5에서) |
| L5 훈련 핵심 | I8, I9 | I7, I13 |
| L6 웹 화면 | I11 요청 | I4, I10, I11 응답 |

## 설정 키 (새로)

| 키 | 위치 | 뜻 |
| --- | --- | --- |
| `buttons.debounce_s` | 서버 | 같은 버튼 연타 무시 시간 |
| `buttons.heartbeat_s` | 서버·버튼 | 버튼 생존 신호 간격 |
| `buttons.max_latency_ms` | 서버 (시험 기준) | 누름 → 폰 반영 목표 |
| `runs.stale_s` | 서버 | 신호 없는 run을 닫는 시간 |
| `anchors.min_baseline_m` | 서버(검사) | A·B 최소 거리 |
| `tracking.lost_grace_s` | 폰 | 추적 상실을 기다려 주는 시간 |
