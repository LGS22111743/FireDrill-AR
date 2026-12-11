# L2 서버 — 계층 명세서 (초안)

> **상태: 초안 (2026-12-11), 사람 승인 전.** [README.md](README.md)의 결정 D1~D8과 [INTERFACES.md](INTERFACES.md) 초안을 따른다. INTERFACES.md와 다르게 해야 할 점은 11절에만 적었다. 승인 전까지 저장소의 단일 기준은 `docs/SPEC.md`(9장, 14.6)와 `server/app/schemas.py`다.
> 표기: **[제안]**은 이 문서가 처음 정하는 값이다. 사람이 확정할 때까지 임시로 쓴다. 수치는 설정 키 이름으로 적고, 기본값은 5.6절 표에만 둔다.

## 1. 목적과 범위

L2는 시연 노트북에서 도는 FastAPI 서버(`server/`)다. 맵, 버튼, 훈련 기록이 모두 이 서버를 거친다. 다른 계층은 L2의 내부를 몰라도 된다. HTTP와 WebSocket 형식만 지키면 된다.

**하는 것**

| # | 일 | 경계 |
| --- | --- | --- |
| 1 | 맵 저장소: 맵 묶음 검사·저장(불변 버전), 안내 사진 파일, zone_graph 생성, 목록·내려받기 | I3, I4 |
| 2 | 버튼 짝 표: `(floor_map_id, button_id) → target_id`. 맵 버전 밖에 둔다 | I11 |
| 3 | 버튼 신호 받기: 버튼 토큰, `seq` 중복 제거, 연타 무시, heartbeat | I5 |
| 4 | 버튼 → 폰 중계: 한 맵에 진행 중인 run 하나, WebSocket `object_used`와 ack | I6 |
| 5 | 훈련 세션·run: 맵 버전, 학년-반-번호, 409 `map_busy`, 신호 없는 run 닫기 | I12 |
| 6 | 이벤트·평가 받기(있음), 서버 재평가 `server_check` | I8, I9 |
| 7 | 레포트 조회: 목록, 상세, 반 요약 | I10 |
| 8 | 교관 명령: 진행 중 run, 버튼 상태, 짝 정하기, 대신 누르기, 중단 | I11 |
| 9 | LLM 중계(NPC 대사, 레포트 문장): 지금 그대로 | SPEC 8장 |

**하지 않는 것**
- **점수를 정하지 않는다.** 정본은 폰의 평가 결과다(I9). 서버는 같은 규칙(`ref_eval.py`)으로 다시 계산해 비교만 한다.
- **검사 규칙을 따로 만들지 않는다.** 맵 검사는 `contracts/tools/ref_floor_map.py`의 함수를 부른다. L2가 더하는 것은 묶음 수준 검사(사진 파일, 시나리오 여러 개, 기준선 길이)와 문장(코드 → 한국어)뿐이다.
- **웹 화면을 만들지 않는다.** 교관 화면과 레포트 뷰어의 HTML·JS는 L6 몫이다. L2는 API와 정적 파일 제공만 한다.
- **스캔 파일을 변환하지 않는다.** I1 → I2 변환기는 L1이다. 서버에 둘지는 L1이 정한다. 두더라도 L2의 맵 저장소와 따로 둔다.
- **버튼 의미를 해석하지 않는다.** `held_ms`가 충분한지, 기물 종류가 무엇인지는 보지 않는다. 그대로 폰에 넘긴다. 버튼 → 의도 변환은 L4(I7)다.
- **조작을 다시 보내지 않는다.** I6의 ack가 없어도 재전송하지 않는다. 교관 화면에 "안 됨"으로만 보여 준다.
- **이벤트를 지어내지 않는다.** 서버가 run을 닫아도 events에 ABORT를 쓰지 않는다. run 행에 닫은 이유만 남긴다.
- **학생 이름·개별 로그인**: 두지 않는다(D6, D8).
- **여러 서버, 여러 작업자 프로세스**: 두지 않는다. 버튼 상태와 WebSocket 연결이 한 프로세스 메모리에 있다. uvicorn은 작업자 1개로 띄운다.
- **인터넷 밖 공개**: 하지 않는다. 훈련용 공유기 하나(D4) 안에서만 쓴다. HTTPS도 두지 않는다(10절 U5).

## 2. 쓰는 경계

| 경계 | L2가 | 상대 | 전송 | 이 문서의 절 |
| --- | --- | --- | --- | --- |
| I3 맵 올리기·검사 | 받는다 | L1 편집기 | HTTP | 4.1, 5.1 |
| I4 맵 목록·내려받기 | 만든다 | L4 폰, L6 뷰어 | HTTP | 4.1, 5.1 |
| I5 버튼 신호 | 받는다 | L3 버튼 | HTTP | 4.2, 5.2 |
| I6 기물 작동 | 만든다 (ack는 받는다) | L4 폰 | WebSocket | 4.3, 5.3 |
| I8 이벤트 로그 | 받는다 | L4 폰 (L5가 만든 것) | HTTP | 4.5, 5.4 |
| I9 평가 결과 | 받는다 | L4 폰 (L5가 만든 것) | HTTP | 4.5, 5.4 |
| I10 레포트 조회 | 만든다 | L6 뷰어 | HTTP | 4.6, 5.5 |
| I11 교관 명령·상태 | 요청은 받고 응답을 만든다 | L6 교관 화면 | HTTP | 4.7, 5.5 |
| I12 훈련 세션 | 요청은 받고 응답·WS 메시지를 만든다 | L4 폰 | HTTP + WebSocket | 4.4, 5.4 |

L2가 쓰는 저장소 안 계약 파일은 다음과 같다.
- `contracts/schemas/floor_map.schema.json`, `scenario.schema.json`, 새 `map_bundle.schema.json`, `button_press.schema.json`, `report_view.schema.json`
- `contracts/tools/ref_floor_map.py` (`check`, `check_scenario`, `anchor_clearance`, `to_zone_graph`)
- `contracts/tools/ref_eval.py` (`ZoneGraph`, `evaluate`)
- `unity/Assets/FireDrill/Config/evaluation.json`(재평가), `mobile_runtime.json`(정렬 기준값, 11절 R7)

## 3. 구성 요소

`server/app/` 안을 다음처럼 나눈다. 지금 `factory.py` 하나에 모든 경로가 있다. 새 기능은 모듈마다 `APIRouter`를 만들고, `factory.create_app`은 조립만 한다.

| 구성 요소 | 파일 (새로/있음) | 하는 일 | 의존 |
| --- | --- | --- | --- |
| 앱 조립 | `factory.py` (있음, 줄임) | 설정·DB·허브·라우터 조립, 오류 형식, 인증 함수, 시작·종료 작업 | 아래 전부 |
| 설정 | `settings.py` (있음, 키 추가) | 5.6절의 키 | — |
| DB | `db.py` (있음, 표 추가) | 표 정의, `init_db`, 옮기기(`migrate`) | settings |
| 계약 모델 | `schemas.py` (있음, 모델 추가) | 요청·응답·WS 메시지 Pydantic 모델 | — |
| 계약 도구 연결 | `refs.py` (새로) | `contracts/tools`를 불러오는 곳은 여기 하나. `ref_floor_map`, `ref_eval`을 감싼다 | settings |
| 맵 저장소 | `maps.py` (새로) | 묶음 검사, 저장, 목록, 내려받기, 사진 파일 | refs, db |
| 검사 문장 | `issues.py` (새로) | 검사 결과 → `{path, code, severity, message_ko, target}` | refs |
| 버튼 짝 표 | `pairs.py` (새로) | 짝 정하기·풀기·찾기 | db, maps |
| 버튼 신호 | `buttons.py` (새로) | 토큰, 중복 제거, 연타, heartbeat, 누름 기록 | db, pairs, relay |
| 중계 | `relay.py` (새로) | 누름 → 진행 중 run 찾기 → `object_used` 보내기, ack 기록 | runs, devices |
| run 관리 | `runs.py` (새로) | 세션·run 만들기, 맵 잠금, 닫기, 오래된 run 정리 | db, maps |
| 재평가 | `server_check.py` (새로) | 받은 이벤트로 `ref_eval.evaluate` → 폰 결과와 비교 | refs, db |
| 레포트 조회 | `reports.py` (새로) | 목록, 상세, 반 요약 | db |
| 기기 허브 | `devices.py` (있음, 추가) | WebSocket 연결, 상태, `abort`, 새로 `send`, ack 콜백 | — |
| LLM 중계 | `llm.py`, `templates.py` (있음) | 그대로 | — |
| 시계 | `clock.py` (새로) | `now()`(UTC 벽시계)와 `mono()`(단조 시계). 시험에서 가짜 시계로 바꾼다 | — |

**상태를 두는 곳**
- **DB**에 둔다: 맵·버전·파일 목록, 짝 표, 버튼 마지막 상태, 누름 기록, 세션·run, 이벤트, 평가, 재평가, 레포트 문장.
- **메모리**에 둔다: WebSocket 연결, 기기별 마지막 status(지금처럼), run별 마지막 활동 시각(DB에도 주기적으로 쓴다).
- 서버를 다시 켜도 진행 중 run과 맵 잠금은 DB에 남는다. 폰이 다시 붙지 않으면 4.4의 정리 규칙으로 닫힌다.

## 4. 동작

### 4.1 맵 저장소 (I3, I4)

**검사 (`POST /maps/validate`, 저장 전에도 같은 함수)**

순서대로 한다. 앞 단계가 실패해도 뒤 단계를 할 수 있으면 계속해서, 문제를 한 번에 모두 돌려준다. 단, 1단계가 실패하면 2단계 이후는 하지 않는다(모양이 틀린 JSON에 참조 검사를 돌리면 예외가 난다).

| 단계 | 검사 | 근거 | 실패 code 예 |
| --- | --- | --- | --- |
| 1 | JSON 스키마: `map_bundle`, 그 안의 `floor_map`, 각 `scenarios[]` | `jsonschema` (Draft 2020-12) | `schema` |
| 2 | 맵 안 참조 | `ref_floor_map.check(fm)` | `edge_same_zone`, `unknown_zone`, `no_exit`, … |
| 3 | 시나리오마다 맵 참조 | `ref_floor_map.check_scenario(fm, sc)` | `scenario_unknown_edge`, … |
| 4 | 출구까지 이어짐 | zone_graph로 모든 구역에서 출구까지 길이 있는가 | `zone_unreachable` |
| 5 | A·B 기준선 | `anchors.baseline_m` ≥ `alignment.min_baseline_m` | `baseline_short` |
| 6 | A·B 옆 문 (경고) | `ref_floor_map.anchor_clearance(fm, alignment.min_anchor_to_door_m)` | `door_near_anchor` |
| 7 | 묶음 | 시나리오 ID 중복 없음, `files` 이름 형식·중복, `anchors.*.photo`가 `files`에 있음 | `scenario_dup`, `photo_missing` |
| 8 | 같은 층 | 이미 있는 `floor_map_id`면 `building_id`가 같은가 | `building_changed` |
| 9 | 업로드 파일 (저장 때만) | `files`의 이름과 올라온 파일이 정확히 같은가, 크기 | `file_missing`, `file_unlisted`, `file_too_large` |

- `severity`는 `error`와 `warn` 두 가지다. `error`가 하나라도 있으면 `ok: false`이고 저장하지 않는다. `warn`은 저장한다(6단계).
- 4단계는 지금 `test_contracts.py`의 "모든 구역이 출구에 닿는다" 검사와 같은 규칙이다. `ref_floor_map.check`에 없어서 `refs.py`에 둔다. 규칙을 `ref_floor_map.py`로 옮기자는 요청은 11절 R2.
- `issues[]`의 `code`, `message_ko`, `target`을 만드는 법은 4.1.1.

**4.1.1 검사 결과 → issues**
- `ref_floor_map`은 지금 `(path, 영어 문장)`만 돌려준다. INTERFACES I3의 `code`가 없다.
- 그래서 `ref_floor_map`의 함수가 `(path, code, message)`를 돌려주게 바꾸자고 요청한다(11절 R1). C# `FloorMapConverter`도 같은 code를 내야 한다(지금 "같은 path"를 맞추는 것과 같은 방식).
- 바꾸기 전까지 `issues.py`가 영어 문장의 앞부분으로 code를 고른다. 고르지 못하면 `code: "other"`에 영어 문장을 `message_ko`에 그대로 넣는다. 이 임시 방법은 R1이 들어오면 지운다.
- `message_ko`는 `issues.py`의 code → 한국어 문장 표로 만든다. 예: `edge_same_zone` → "문 {target}의 양쪽 구역이 같습니다. 한쪽을 다른 구역으로 바꾸세요."
- `target`은 `path`에서 서버가 찾는다. `$.edges[3].to`면 `floor_map.edges[3].id`, `scenario[1].blocked_edges[0]`이면 그 값(`e_…`)이다. 찾지 못하면 `null`.
- 시나리오 쪽 path는 `ref_floor_map`이 `scenario.…`로 쓴다. 묶음에 시나리오가 여럿이라 서버가 `$.scenarios[i].…`로 바꿔 적는다.

**저장 (`POST /maps`)**
1. multipart를 받는다. `bundle`(JSON 글), `files`(파일 여러 개, 파일 이름 = 묶음의 `files` 이름).
2. 위 검사 1~9를 한다. `error`가 있으면 422 `map_invalid` + `issues`.
3. 서버가 값을 덮어쓴다.
   - `floor_map.version` = 그 `floor_map_id`의 마지막 버전 + 1 (없으면 1). 클라이언트 값은 무시한다.
   - `floor_map.created_at` = 서버 시각.
   - `floor_map.device`는 클라이언트 값 그대로 둔다(편집기는 `"web-editor"` 같은 값을 넣는다, L1이 정함).
4. `zone_graph` = `ref_floor_map.to_zone_graph(floor_map)`. 버전이 덮어써진 뒤에 만든다.
5. 사진을 임시 폴더 `maps.dir/{fm}/.tmp-{uuid}/`에 쓴다.
6. 한 트랜잭션으로 `floor_maps`(없으면 만듦, `latest_version`·`updated_at` 갱신), `floor_map_versions`, `map_files`를 쓴다. `(floor_map_id, version)`이 기본 키라 동시에 두 번 올려도 하나만 들어간다. 충돌하면 3단계부터 한 번 다시 한다.
7. 커밋한 뒤 임시 폴더를 `maps.dir/{fm}/{version}/`으로 바꾼다. 커밋이 실패하면 임시 폴더를 지운다. 서버가 켜질 때 남은 `.tmp-*`를 지운다.
8. `buildings`에 그 `building_id` 행이 없으면 하나 만든다(이름 = building_id). 있으면 건드리지 않는다. 기존 `sessions.building_id` 외래 키를 맞추기 위해서다(6절).
9. 응답 `{floor_map_id, version, issues}`. `issues`에는 `warn`만 남는다.

**불변 규칙**
- 저장한 버전은 고치거나 지우는 API가 없다.
- 사진 파일도 버전 폴더 안에 둔다. 같은 이름의 사진을 다음 버전에서 바꿔도 옛 버전의 사진은 그대로다.
- 파일마다 `sha256`을 `map_files`에 남긴다. 내려줄 때 `ETag`로 쓴다.

**내려받기 (`GET /maps/{fm}/versions/{v}`)**
- `v`는 정수 또는 `latest`.
- 저장된 묶음에 `zone_graph`와 `buttons`를 붙여 준다.
- `buttons`는 짝 표에서 `floor_map_id`가 같고 `target_id`가 **그 버전에** 있는(`objects[].id` 또는 `edges[].id`) 짝만 고른다. 짝 표는 버전 밖이라 내려받을 때마다 지금 짝을 붙인다.
- 그래서 같은 버전이라도 짝을 바꾸면 응답이 달라진다. 폰은 세션을 만들기 직전에 한 번 다시 받는다(L4 몫, 4.4 참고).

**사진 (`GET /maps/{fm}/versions/{v}/files/{name}`)**
- `map_files`에 있는 이름만 준다. 경로를 이름으로 만들지 않고 표의 저장 경로를 쓴다(경로 조작 방지).
- 웹의 `<img src>`는 헤더를 못 붙이므로 `?token=`을 받는다(지금 `/staff`와 같다).

### 4.2 버튼 신호 받기 (I5)

**press 처리 순서** (`POST /buttons/{button_id}/press`)

| 단계 | 하는 일 | 결과 |
| --- | --- | --- |
| 1 | `X-Button-Token`이 `BUTTON_TOKENS`에서 이 `button_id`의 토큰인가 | 아니면 401 `bad_token` |
| 2 | 본문 검사 (`button_press.schema.json`) | 틀리면 422 `invalid` |
| 3 | 받은 시각 `received_at`(벽시계), `received_mono`(단조 시계)를 잰다 | — |
| 4 | 중복: `(button_id, boot, seq)`가 `presses`에 있는가 | 있으면 **처음 응답을 그대로** 돌려준다. 아무것도 다시 하지 않는다 |
| 5 | `button_state` 갱신: 배터리, fw, 마지막 신호 시각 | — |
| 6 | 연타: 이 버튼의 마지막 "센 누름"이 `buttons.debounce_s` 안인가 | 맞으면 `routed: false, reason: debounce`. 센 누름 시각은 바꾸지 않는다 |
| 7 | 중계(4.3) | `routed`와 `reason` |
| 8 | `presses`에 한 행 쓴다 | — |
| 9 | 응답 `{accepted: true, routed, press_id, reason}` | — |

- **중복 키에 `boot`를 넣는다.** I5의 `seq`는 "버튼이 켜진 뒤" 1부터 센다. 버튼이 다시 켜지면 `seq`가 1로 돌아가 `(button_id, seq)`만으로는 새 누름이 중복으로 버려진다. 그래서 버튼이 켜질 때마다 1 오르는 부팅 번호 `boot`를 같이 보내게 한다(11절 R3). L3 명세 초안의 `boot`와 같은 칸이다.
- `boot`는 필수 칸이다. 없으면 422다. 버튼 펌웨어(L3)가 아직 없으니 처음부터 넣는다. "없으면 시간 창으로 대신 판단" 같은 대체 규칙은 두지 않는다(시간 창은 늦게 온 재전송과 재부팅 뒤 새 누름을 가르지 못한다).
- **연타 기준은 "센 누름"이다.** 연타로 무시한 누름은 기준 시각을 늦추지 않는다. 그래서 계속 두드려도 `debounce_s`마다 한 번은 넘어간다.
- 4단계의 "처음 응답 그대로"는 `presses` 행의 `routed`, `reason`, `press_id`로 다시 만든다. 버튼이 응답을 못 받아 다시 보내도 같은 답을 받는다.
- 응답은 폰에 WS를 보낸 **뒤에** 돌려준다. 그래야 `routed`가 사실이다. 보내기는 메모리 작업이라 지연이 거의 없다.

**heartbeat** (`POST /buttons/{button_id}/heartbeat`)
- 토큰 검사는 press와 같다.
- `button_state`의 `last_heartbeat_at`, `battery_pct`, `rssi`, `fw`, `boot`를 갱신한다. 응답 `{ok: true}`.
- 버튼은 `buttons.heartbeat_s`마다 보낸다. 서버는 마지막 신호(heartbeat 또는 press)가 `buttons.offline_after_s`보다 오래되면 교관 화면에 "끊김"으로 보여 준다.
- `boot`가 바뀌면 "다시 켜짐"으로 보고 `button_state.boots`를 1 올린다. 배터리 문제를 찾는 데 쓴다.

### 4.3 버튼 → 폰 중계 (I6)

**보낼 곳 찾기**

| 단계 | 하는 일 | 못 찾으면 `reason` |
| --- | --- | --- |
| 1 | 짝 표에서 이 버튼의 짝 `(floor_map_id, target_id)`를 모두 찾는다 | `unpaired` |
| 2 | 그중 진행 중 run이 있는 맵만 남긴다 | `no_active_run` |
| 3 | 남은 것이 둘 이상이면 보내지 않는다 (한 버튼이 두 층에 묶였고 두 층 모두 훈련 중) | `ambiguous` |
| 4 | `target_id`가 그 run의 맵 **버전**에 있는가 (짝은 버전 밖이라 새 버전에서 기물이 빠졌을 수 있다) | `target_not_in_version` |
| 5 | run의 기기가 WebSocket에 붙어 있는가 | `device_offline` |
| 6 | `object_used`를 보낸다. `sent_at`, `sent_mono`를 남긴다 | 보내다 예외가 나면 `send_failed` |

- 보낸 경우만 `routed: true`다. `reason`은 `null`.
- `held_s` = `held_ms / 1000`. 대신 누르기는 `null`이다. 누르고 있기의 판단은 L4·L5가 한다.
- `server_time` = `received_at`(누름을 받은 시각)이다. 보낸 시각이 아니다.
- `press_id`는 `p_` + 임의 문자열(uuid4 hex 앞 16자) [제안].

**ack**
- 폰이 `{"type": "object_used_ack", "press_id", "ignored"?}`를 보내면 `presses`의 `ack_at`, `ack_mono`, `ack_ignored`를 쓴다.
- 모르는 `press_id`, 다른 기기가 보낸 ack는 무시하고 로그에만 남긴다.
- 같은 `press_id`의 두 번째 ack는 무시한다.
- ack 상태는 다음 넷 중 하나로 교관 화면에 준다.

| 상태 | 조건 |
| --- | --- |
| `none` | `routed: false` |
| `pending` | 보냈고, ack 없음, `buttons.ack_timeout_s` 안 |
| `timeout` | 보냈고, ack 없이 `buttons.ack_timeout_s` 지남 → 화면에 "안 됨" |
| `applied` / `ignored` | ack 받음. `ignored: true`면 폰이 훈련 중이 아니라 무시한 것 |

- **다시 보내지 않는다**(I6 규칙). `timeout`이면 교관이 보고 대신 누른다.

**대신 누르기** (`POST /staff/press`)
- 본문 `{floor_map_id, target_id}`.
- 4.2의 1~6단계(토큰, 중복, 연타)를 건너뛰고 4.3의 2단계부터 탄다. `source: "staff"`, `button_id: null`.
- 연타 무시는 `(floor_map_id, target_id)`마다 `buttons.debounce_s`로 따로 센다. 웹에서 두 번 눌리는 경우를 막는다.
- 대상은 짝이 없어도 된다. 그 run의 맵 버전에 있는 `o_` 기물이나 `e_` 문이면 된다. 없으면 `routed: false, reason: target_not_in_version`.
- 응답 `{press_id, routed, reason}`. 기록은 버튼 누름과 같은 `presses` 표에 남는다.

### 4.4 훈련 세션과 run (I12)

**세션 만들기** (`POST /sessions`)
- 새 형식(`schema_version: 2`, 11절 R5): `{floor_map_id, floor_map_version, participant_code, device_id}`.
  - `floor_map_version`은 정수만 받는다. `latest`를 받지 않는다. 폰이 무엇을 받았는지 서버가 정확히 알아야 한다.
  - 그 버전이 없으면 404.
  - `device_id`는 토큰의 기기와 같아야 한다. 다르면 422. 버튼 신호를 이 `device_id`로 보내기 때문이다.
- 옛 형식(`schema_version: 1`, `building_id`)은 PC 데모가 옮겨 올 때까지 그대로 받는다. 이 세션의 run은 맵 잠금과 버튼 중계에서 빠진다.

**학년-반-번호 (`participant_code`, D6)**
- 받는 모양: `^\s*\d{1,2}\s*-\s*\d{1,2}\s*-\s*\d{1,2}\s*$`
- 서버가 정규화해서 저장한다. 공백을 지우고, 숫자의 앞 0을 지운다. `02-03-07` → `2-3-7`.
- 범위: 학년 1~`participant.max_grade`, 반 1~`participant.max_class`, 번호 1~`participant.max_number`. 벗어나면 422.
- 정규화 결과의 최대 길이는 8자다. 기존 16자 칸에 들어간다.
- 이름은 받지 않는다. 다른 모양(이름 같은 글자)이 오면 422다.
- 옛 형식 세션은 지금처럼 16자 이하 아무 문자열이다.

**run 만들기** (`POST /sessions/{sid}/runs`)
1. `scenario_id`가 그 세션의 맵 버전 묶음의 `scenarios[].id`에 있는가. 없으면 422.
2. 이 기기에 진행 중 run이 있으면 먼저 닫는다(`closed_by: server, close_reason: replaced`). 폰 앱이 죽었다 다시 켜진 경우다.
3. 그 맵에 **다른 기기의** 진행 중 run이 있으면 409 `map_busy`. 응답에 그 run의 `run_id`, `device_id`, `participant_code`, `started_at`을 붙인다(11절 R4).
4. run을 만든다. `runs.active_floor_map_id = floor_map_id`로 잠근다.

**맵 잠금**
- `runs.active_floor_map_id`에 고유 인덱스를 둔다. 진행 중이면 맵 ID, 끝나면 `NULL`이다. SQLite는 `NULL`을 여럿 허용한다. 그래서 "한 맵에 진행 중 run 하나"를 DB가 보장한다. 동시에 두 폰이 만들어도 하나는 고유 키 오류 → 409.
- 잠금은 아래 넷 중 하나로 풀린다.

| 풀림 | 누가 | run에 남는 값 |
| --- | --- | --- |
| `POST /runs/{rid}/finish` | 폰 | `outcome`(폰 값), `ended_at`, `closed_by: device` |
| 신호 없음 `runs.stale_s` | 서버 정리 작업 | `outcome: aborted`, `closed_by: server`, `close_reason: network` |
| 같은 기기가 새 run을 만듦 | 서버 | `outcome: aborted`, `closed_by: server`, `close_reason: replaced` |
| 교관이 강제로 닫음 `POST /staff/runs/{rid}/close` | 교관 | `outcome: aborted`, `closed_by: staff`, `close_reason: staff_close` |

**run 상태**

```
            POST runs
 (없음) ─────────────────> active ──finish──────────────> finished
                             │  └─stale / replaced / staff close─> closed
                             │                                       │
                             └───────────────(finish가 늦게 옴)───────┘──> finished (closed_* 값은 남김)
```

- `active`: `ended_at IS NULL`. 맵 잠금 있음.
- `finished`: 폰이 finish를 보냄. 평가 있음.
- `closed`: 서버나 교관이 닫음. 평가 없음. 잠금 없음.
- `closed` 뒤에 폰의 finish가 오면 받는다. 폰 결과가 정본이라 평가를 저장하고 `outcome`을 폰 값으로 바꾼다. `closed_by`, `close_reason`은 그대로 둔다. 레포트에서 "서버가 먼저 닫음"을 볼 수 있다.
- `finished` 뒤의 finish는 지금처럼 덮어쓴다.
- 끝난 run에 오는 events도 받는다. 폰 큐에 남아 있던 이벤트다.

**신호 없는 run 정리**
- run의 마지막 활동 시각 = 다음 중 가장 늦은 것.
  - run을 만든 시각
  - 그 run 기기의 WebSocket `status` (run_id가 비어도 센다. 착용·브리핑 중에는 run_id가 없을 수 있다)
  - 그 run의 `POST /runs/{rid}/events`
  - 그 기기의 `object_used_ack`
- 서버 시작 때 정리 작업(`asyncio` 작업)을 띄운다. `runs.reap_interval_s`마다 진행 중 run을 보고, 마지막 활동이 `runs.stale_s`보다 오래되면 닫는다.
- 마지막 활동 시각은 메모리에 두고 `runs.activity_flush_s`마다 `runs.last_activity_at`에 쓴다. 서버를 다시 켜면 DB 값에서 시작한다.
- 닫은 run의 기기가 다시 붙어 그 run_id로 `status`를 보내면 `{"type": "abort", "by": "system", "reason": "network"}`을 보낸다(11절 R6). 폰은 그 run을 ABORT로 끝낸다.
- `runs.stale_s`는 폰의 일시정지 규칙(ping 5초, SPEC 14.6)보다 충분히 길어야 한다. 짧으면 잠깐 끊긴 run이 닫힌다.

**교관 중단** (`POST /staff/abort/{device_id}`, 있음)
- 지금처럼 WS `abort`를 보낸다. run은 서버가 닫지 않는다. 폰이 ABORT(by staff)로 끝내고 finish를 보낸다.
- 폰이 붙어 있지 않으면 404다(지금과 같다). 그때 교관은 `POST /staff/runs/{rid}/close`로 맵을 푼다.

### 4.5 이벤트·평가 받기와 재평가 (I8, I9)

**events** (`POST /runs/{rid}/events`, 있음)
- 지금 규칙 그대로다. `(run_id, seq)` 중복 무시, `last_seq` 응답, 최대 500개.
- 더하는 것: run 활동 시각 갱신. 끝난 run이면 재평가를 다시 한다(아래).
- `RUN_START.data.floor_map_id/floor_map_version/scenario_id`가 run과 다르면 받되 경고 로그를 남기고 `server_check.meta_mismatch`에 적는다.

**finish** (`POST /runs/{rid}/finish`, 있음)
- 지금 규칙 그대로 저장한다. 더하는 것: 맵 잠금 풀기, `closed_by: device`, 재평가.

**재평가 (`server_check`)**
1. run의 이벤트를 `seq` 순으로 읽는다.
2. `seq`가 1부터 빠짐없는지 본다. 빠졌으면 `{status: "incomplete", missing_seq: [...]}`로 두고 비교하지 않는다. 빠진 이벤트가 나중에 오면 다시 한다.
3. 입력을 고른다.
   - 새 형식 run: 그 맵 버전의 `zone_graph`, 묶음의 시나리오(`scenario_id`), `config_dir/evaluation.json`.
   - 옛 형식 run: `ref_eval.default_inputs()`와 같다(Config의 zone_graph, scenario).
4. `ref_eval.evaluate(events, ZoneGraph(zone_graph), scenario, cfg)`를 부른다.
5. 폰 결과와 비교한다: `outcome`, `total_pct`, 항목별 `grade`.
6. `evaluations.server_check`에 쓴다.

```
{ "status": "match" | "mismatch" | "incomplete" | "error",
  "match": true | false | null,
  "diff": [ {"item": "door_check", "phone": "good", "server": "poor"} ,
            {"item": "total_pct", "phone": 82, "server": 76} ],
  "checked_last_seq": 412,
  "ref_eval": "sha256 앞 12자",          // 어떤 ref_eval.py로 계산했나
  "meta_mismatch": [] }
```

- 예외가 나면 `status: "error"`와 짧은 메시지만 남긴다. finish 응답은 실패시키지 않는다. 재평가는 검증용이라 폰의 저장을 막으면 안 된다.
- **의존**: D2로 바뀐 규칙(door_check의 `checkable`, 버튼 근거)은 L5가 C# 평가기와 `ref_eval.py`에 같이 넣는다. 그 전에는 새 로그의 `server_check`가 `mismatch`로 나올 수 있다. L2는 `ref_eval.py`를 고치지 않는다.

### 4.6 레포트 조회 (I10)

**목록** (`GET /reports`)
- 거르기: `participant`(앞부분 일치), `floor_map_id`, `from`, `to`(run 시작 시각, ISO 8601), `outcome`, `limit`, `offset`.
- `participant`는 세 모양만 받는다: `G-`, `G-C-`, `G-C-N`(완전 일치). 정규화(앞 0 제거)를 같이 한다. 다른 모양은 422다. `2-1`처럼 끝에 `-`가 없으면 `2-1x` 반이 섞이기 때문이다.
- 옛 형식 run(맵 없음)은 `floor_map_id`를 주면 빠진다.
- 정렬은 최근 시작 순. `limit` 기본값은 `reports.page_size`.
- 항목: `{run_id, participant_code, floor_map_id, floor_map_version, scenario_id, attempt, started_at, ended_at, outcome, total_pct, closed_by, server_check_status}`. 끝나지 않은 run은 `outcome`, `total_pct`가 `null`이다.

**상세** (`GET /reports/{run_id}`)

| 칸 | 만드는 법 |
| --- | --- |
| `run` | 위 목록 항목 + `session_id`, `device_id`, `close_reason` |
| `evaluation` | `evaluations` 행을 `evaluation_result` 모양으로. 없으면 `null` |
| `report_text` | `reports.text`. 없으면 `null` |
| `path` | SAMPLE 이벤트의 `[t, x, z, zone]`. `reports.path_max_points`보다 많으면 고르게 솎는다(처음과 끝은 남김) |
| `staff_inputs` | `data.source == "staff"`인 조작 이벤트: `[{t, type, target, press_id}]` |
| `button_log` | 그 run으로 간 `presses`: `[{press_id, source, button_id, target_id, received_at, routed, reason, ack, latency_ms}]` (11절 R8) |
| `server_check` | 4.5의 값 |

- 뷰어는 `run.floor_map_id/version`으로 I4를 따로 불러 맵을 그린다. 상세에 맵을 넣지 않는다.

**반 요약** (`GET /reports/summary`)
- 거르기: `participant`, `floor_map_id`, `from`, `to`.
- 끝난 run만 센다. **학생마다 가장 최근 run 하나만** 센다(`latest_only`, 기본 `true`). 여러 번 한 학생이 평균을 끌지 않게 한다. `latest_only=false`면 모두 센다.
- 응답:

```
{ "schema_version": 1,
  "runs": 28, "participants": 28,
  "outcomes": {"escaped": 20, "rescued": 3, "failed": 2, "timeout": 1, "aborted": 2},
  "total_pct": {"mean": 71.4, "min": 12, "max": 100},
  "items": [ {"id": "door_check", "mean_ratio": 0.55, "good": 10, "normal": 4, "poor": 12, "na": 2} ],
  "most_missed": ["door_check", "nose_mouth", "alert"] }
```

- `mean_ratio` = 그 항목의 `points / max` 평균(`na` 제외).
- `most_missed` = `poor` 수가 많은 순으로 `reports.summary_top_missed`개.
- `aborted` run은 `outcomes`에만 세고 점수 평균에서는 뺀다 [제안]. 중단한 훈련의 점수는 비교할 수 없다.

### 4.7 교관 명령·상태 (I11)

| 요청 | 동작 |
| --- | --- |
| `GET /staff/devices` | 있음. 그대로 |
| `POST /staff/abort/{device_id}` | 있음. 4.4 |
| `GET /staff/runs/active` | 진행 중 run 목록: `{run_id, floor_map_id, floor_map_version, scenario_id, device_id, participant_code, started_at, last_activity_age_s, device_connected, state}`. `state`는 그 기기의 마지막 WS status |
| `POST /staff/runs/{rid}/close` | 새로(11절 R4). 진행 중 run을 `closed_by: staff`로 닫고 맵을 푼다. 기기가 붙어 있으면 `abort(by: staff)`도 보낸다 |
| `GET /staff/buttons` | 버튼마다 `{button_id, pairs: [{floor_map_id, target_id, label}], online, last_seen_age_s, battery_pct, rssi, fw, boots, last_press: {press_id, received_at, routed, reason, ack}}`. 버튼 목록 = `BUTTON_TOKENS`의 버튼 ∪ 짝 표의 버튼 ∪ 신호를 보낸 버튼 |
| `GET /maps/{fm}/buttons` | 새로(11절 R8). 그 맵의 짝 표 |
| `PUT /maps/{fm}/buttons/{button_id}` | 짝 정하기·바꾸기. 아래 검사 |
| `DELETE /maps/{fm}/buttons/{button_id}` | 짝 풀기. 없으면 404 |
| `POST /staff/press` | 대신 누르기. 4.3 |

**짝 정하기 검사**
- `button_id`가 `^btn_[a-z0-9_]+$`이고 `BUTTON_TOKENS`에 있어야 한다. 토큰 없는 버튼은 신호를 못 보내니 짝을 받지 않는다(422 `unknown_button`).
- `target_id`가 그 맵 **마지막 버전**의 `objects[].id`이거나 `edges[]`의 `type: door`인 `id`여야 한다. 아니면 422 `unknown_target`.
- `label`은 1~20자.
- 진행 중 run이 있어도 바꿀 수 있다. 다음 누름부터 바로 쓴다.
- 짝 표는 바뀐 때(`updated_at`)만 남긴다. 이력 표는 두지 않는다 [제안]. 어떤 누름이 어디로 갔는지는 `presses`에 남는다.

**설치 확인 (흐름 3a)**: 교관이 버튼을 누르면 `GET /staff/buttons`의 `last_press`가 바뀐다. 진행 중 run이 없으면 `reason: no_active_run`으로 보인다. L6가 이 값을 몇 초 간격으로 읽어 "방금 눌림"을 띄운다.

### 4.8 인증

| 호출자 | 헤더 | 확인 |
| --- | --- | --- |
| 폰, 웹 화면, 편집기 | `X-Device-Token` 또는 `?token=` | `DEVICE_TOKENS`에 있는가 (있음) |
| 폰 WebSocket | `?token=` | 토큰의 기기 = 경로의 `device_id` (있음) |
| 버튼 | `X-Button-Token` | `BUTTON_TOKENS`에서 경로의 `button_id`의 토큰인가 (새로) |

- 기기 토큰은 지금처럼 역할을 나누지 않는다. 폰 토큰으로도 맵을 올리고 run을 닫을 수 있다. 역할 분리는 10절 U4.
- 토큰 비교는 `hmac.compare_digest`로 한다.
- 버튼 토큰은 `/buttons/*` 말고는 쓸 수 없다. 기기 토큰은 `/buttons/*`에 쓸 수 없다.

## 5. 데이터 형식과 설정 키

모든 본문에 `schema_version`이 있다. 아래 표에는 그 밖의 칸만 적었다. 오류는 모두 `{error: {code, message}}`이고, 필요하면 같은 깊이에 `issues` 또는 `busy`를 붙인다.

### 5.1 맵 API (I3, I4)

| 요청 | 본문 | 응답 | 오류 |
| --- | --- | --- | --- |
| `POST /maps/validate` | `map_bundle` JSON | `{ok, issues}` | 401, 413 `too_large`, 422 `invalid`(JSON이 아님) |
| `POST /maps` | multipart: `bundle`(JSON 글) + `files`(0개 이상) | `{floor_map_id, version, issues}` | 401, 413, 422 `map_invalid` + `issues` |
| `GET /maps` | — | `{maps: [{floor_map_id, building_id, name, latest_version, updated_at}]}` | 401 |
| `GET /maps/{fm}/versions` | — | `{versions: [{version, created_at, device, scenarios: [id], issues_warn: n}]}` (11절 R8) | 401, 404 |
| `GET /maps/{fm}/versions/{v}` | — | 묶음 + `zone_graph` + `buttons` | 401, 404 |
| `GET /maps/{fm}/versions/{v}/files/{name}` | — | 사진 (`image/jpeg`, `image/png`), `ETag` | 401, 404 |

`issues[]` 한 항목:

| 칸 | 형식 | 뜻 |
| --- | --- | --- |
| `path` | 문자열 | `$.floor_map.edges[3].to`, `$.scenarios[0].blocked_edges[1]`, `$.files[2]` |
| `code` | `^[a-z_]+$` | 고정 영문 코드. `issues.py`의 표가 목록이다 |
| `severity` | `error` \| `warn` | 11절 R2 |
| `message_ko` | 문자열 | 사람이 읽는 문장 |
| `target` | `z_`/`e_`/`o_`/`npc_` ID 또는 `null` | 편집기가 맵 위에 표시 |

- `name`(목록의 맵 이름)은 묶음의 새 칸 `name`에서 온다(11절 R2). 없으면 `floor_map_id`를 쓴다.
- 묶음 전체 크기는 `maps.max_bundle_bytes`, 사진 하나는 `maps.max_file_bytes`, 사진 수는 `maps.max_files` 이하.
- 사진 이름은 `floor_map.anchors.*.photo`의 패턴(`^[A-Za-z0-9_.-]+\.(jpg|png)$`)을 따른다.

### 5.2 버튼 API (I5)

| 요청 | 본문 | 응답 | 오류 |
| --- | --- | --- | --- |
| `POST /buttons/{button_id}/press` | `{seq, boot, held_ms, battery_pct, fw, age_ms?, prev_rtt_ms?}` | `{accepted, routed, press_id, reason}` | 401 `bad_token`, 422 `invalid` |
| `POST /buttons/{button_id}/heartbeat` | `{boot, battery_pct, rssi, fw}` | `{ok}` | 401, 422 |

| 칸 | 형식 |
| --- | --- |
| `seq` | 정수 ≥ 1. 같은 `boot` 안에서 누름마다 1씩 오른다 |
| `boot` | 정수 ≥ 1, 필수. 버튼이 켜질 때마다 1 오르는 부팅 번호 (11절 R3) |
| `held_ms` | 정수 ≥ 0 |
| `age_ms` | 정수 ≥ 0, 없어도 됨. 뗀 순간 → 이번 전송 (11절 R3) |
| `prev_rtt_ms` | 정수 ≥ 0, 없어도 됨. 직전 요청의 왕복 (11절 R3) |
| `battery_pct` | 정수 0~100 또는 `null` |
| `rssi` | 정수(dBm) 또는 `null` |
| `fw` | 문자열 ≤ 32자 |
| `reason` | `null`, `debounce`, `unpaired`, `no_active_run`, `ambiguous`, `target_not_in_version`, `device_offline`, `send_failed` |

- 버튼 쪽은 응답이 2xx면 성공이다. 4xx는 다시 보내지 않는다. 5xx와 시간 초과는 같은 `seq`로 다시 보낸다(L3 몫).
- 응답 본문은 짧게 둔다. 버튼 펌웨어가 읽는 것은 상태 코드와 `routed`뿐이다(LED 표시용).

### 5.3 WebSocket 메시지 (I6, I12)

| 방향 | 메시지 | 비고 |
| --- | --- | --- |
| 서버 → 폰 | `{type: "object_used", run_id, press_id, target_id, source, held_s, server_time}` | 새로 |
| 폰 → 서버 | `{type: "object_used_ack", press_id, ignored?}` | 새로 |
| 폰 → 서버 | `{type: "status", run_id, state, t, zone, fed, stage}` | 있음. run 활동 시각에 쓴다 |
| 서버 → 폰 | `{type: "abort", by, reason?}` | 있음. `reason` 추가(11절 R6) |
| 서버 → 폰 | `{type: "ping"}` | 있음 |

- 잘못된 메시지는 지금처럼 무시하고 로그에 남긴다. 연결은 끊지 않는다.
- 한 기기에 보내는 메시지는 지금의 `DeviceConn.lock`으로 순서를 지킨다.

### 5.4 세션·run·기록 API (I8, I9, I12)

| 요청 | 본문 | 응답 | 바뀌는 점 |
| --- | --- | --- | --- |
| `POST /sessions` | v2: `{floor_map_id, floor_map_version, participant_code, device_id}` / v1: `{building_id, participant_code, device_id}` | `{session_id}` | 새 형식, 정규화한 `participant_code`를 응답에도 넣는다 |
| `POST /sessions/{sid}/runs` | `{scenario_id, attempt}` | `{run_id}` | 시나리오 확인, 409 `map_busy` + `busy` |
| `POST /runs/{rid}/events` | 있음 | 있음 | 활동 시각, 재평가 |
| `POST /runs/{rid}/finish` | 있음 | 있음 | 잠금 풀기, 재평가 |
| `POST /runs/{rid}/report` | 있음 | 있음 | 없음 |
| `GET /runs/{rid}/export` | 있음 | CSV | 없음 |

409 응답:

```
{ "error": {"code": "map_busy", "message": "fm_main_3f에서 2-3-15 학생이 훈련 중입니다"},
  "busy": {"run_id": "...", "device_id": "phone-02", "participant_code": "2-3-15", "started_at": "..."} }
```

### 5.5 레포트·교관 API (I10, I11)

4.6, 4.7의 표가 형식이다. 응답 모양은 새 `report_view.schema.json`에 고정한다(INTERFACES I10). 교관 API 응답은 `schemas.py`에 둔다.

### 5.6 설정 키

서버 수치는 `server/app/settings.py`에 둔다. 점 이름(`buttons.debounce_s`)은 문서용이다. 코드에서는 `buttons_debounce_s`, 환경 변수는 `BUTTONS_DEBOUNCE_S`다.

| 키 | 기본값 [제안] | 뜻 |
| --- | --- | --- |
| `BUTTON_TOKENS` | `""` | `btn_id:token,…`. `DEVICE_TOKENS`와 같은 모양. `.env`에만 둔다 |
| `buttons.debounce_s` | 1.0 | 같은 버튼(대신 누르기는 같은 대상) 연타 무시 시간 |
| `buttons.heartbeat_s` | 30 | 버튼 생존 신호 간격. 버튼 펌웨어 설정과 같은 값을 쓴다 |
| `buttons.offline_after_s` | 75 | 마지막 신호가 이보다 오래되면 "끊김" |
| `buttons.ack_timeout_s` | 2.0 | `object_used`를 보낸 뒤 ack를 기다리는 시간. 지나면 "안 됨" |
| `buttons.max_latency_ms` | 500 | 누름 → 폰 반영 목표. 시험 기준으로만 쓴다(9절) |
| `latency.samples` | 20 | 영상 지연 측정 횟수. 시험 기준으로만 쓴다(8절) |
| `runs.stale_s` | 60 | 활동 없는 run을 닫는 시간 |
| `runs.reap_interval_s` | 5 | 정리 작업 주기 |
| `runs.activity_flush_s` | 10 | 메모리의 활동 시각을 DB에 쓰는 주기 |
| `participant.max_grade` | 3 | 학년 상한 |
| `participant.max_class` | 20 | 반 상한 |
| `participant.max_number` | 60 | 번호 상한 |
| `maps.dir` | `server/data/maps` | 사진 파일 폴더. 상대 경로는 `server/` 기준 |
| `maps.max_bundle_bytes` | 5 MB | 묶음 JSON 크기 상한 |
| `maps.max_file_bytes` | 5 MB | 사진 하나 크기 상한 |
| `maps.max_files` | 10 | 사진 수 상한 |
| `reports.page_size` | 50 | 목록 기본 개수 |
| `reports.path_max_points` | 2000 | 상세의 경로 점 상한 |
| `reports.summary_top_missed` | 3 | 요약의 "가장 많이 놓친 항목" 수 |
| `contracts_tools_dir` | `<repo>/contracts/tools` | `ref_floor_map.py`, `ref_eval.py`를 불러오는 곳 |

폰과 함께 쓰는 값은 서버에 두 번 적지 않는다. 서버가 `config_dir/mobile_runtime.json`을 읽는다(11절 R7).

| 키 | 파일 | 서버에서 쓰는 곳 |
| --- | --- | --- |
| `alignment.min_baseline_m` | `mobile_runtime.json` (있음) | 검사 5단계. INTERFACES의 `anchors.min_baseline_m` |
| `alignment.min_anchor_to_door_m` | `mobile_runtime.json` (새로) | 검사 6단계 |

### 5.7 DB 표

SQLModel + SQLite(지금과 같다). **굵게**는 새 표나 새 칸이다.

| 표 | 칸 | 키·인덱스 | 비고 |
| --- | --- | --- | --- |
| `buildings` | id, name, zone_graph, version | PK id | 있음. PC 데모 Config 씨앗. 맵 저장 때 없으면 행만 만든다 |
| **`floor_maps`** | floor_map_id, building_id, name, latest_version, created_at, updated_at | PK floor_map_id | 층 하나 = 행 하나 |
| **`floor_map_versions`** | floor_map_id, version, bundle(JSON), zone_graph(JSON), warnings(JSON), created_at, bundle_sha256 | PK (floor_map_id, version) | 바꾸지 않음 |
| **`map_files`** | floor_map_id, version, name, rel_path, content_type, size, sha256 | PK (floor_map_id, version, name) | 실제 파일은 `maps.dir` |
| **`button_pairs`** | floor_map_id, button_id, target_id, label, updated_at | PK (floor_map_id, button_id); 인덱스 button_id | 맵 버전 밖 |
| **`button_state`** | button_id, boot, boots, prev_rtt_ms, last_seen_at, last_heartbeat_at, last_counted_press_at, battery_pct, rssi, fw | PK button_id | 버튼 마지막 상태 |
| **`presses`** | press_id, source, button_id, boot, seq, held_ms, age_ms, floor_map_id, target_id, run_id, device_id, received_at, received_mono, routed, reason, sent_at, sent_mono, ack_at, ack_mono, ack_ignored | PK press_id; 고유 (button_id, boot, seq); 인덱스 run_id, button_id | 누름과 대신 누르기를 모두 남김 |
| `sessions` | id, building_id, participant_code, device, started_at, **floor_map_id**, **floor_map_version** | PK id | 새 칸은 v1 세션에서 `NULL` |
| `runs` | id, session_id, scenario_id, attempt, outcome, started_at, ended_at, **active_floor_map_id**, **last_activity_at**, **closed_by**, **close_reason** | PK id; **고유 active_floor_map_id** | 잠금 칸 |
| `events` | 있음 | PK (run_id, seq) | 그대로 |
| `evaluations` | 있음 + **server_check(JSON)** | PK run_id | |
| `reports` | 있음 | PK run_id | 그대로 |
| `llm_calls` | 있음 | | 그대로 |
| **`db_meta`** | key, value | PK key | `schema_rev` 저장(옮기기용) |

- `*_mono`는 서버 프로세스 안의 단조 시계(`time.perf_counter_ns`) 값이다. 지연 계산에만 쓴다. 서버를 다시 켜면 이어지지 않으므로 같은 행 안에서만 뺀다.
- 대신 누르기는 `button_id`, `boot`, `seq`가 `NULL`이라 고유 키 (button_id, boot, seq)에 걸리지 않는다(SQLite는 `NULL`을 서로 다른 값으로 본다).

## 6. 지금 코드에서 쓰는 것·바꿀 것·버릴 것

### 6.1 그대로 쓰는 것

| 파일 | 무엇 |
| --- | --- |
| `server/app/llm.py`, `templates.py`, `server/prompts/` | NPC·레포트 LLM 중계, 대체 응답 |
| `server/app/factory.py` | 오류 형식(`ApiError`, 예외 처리기 3개), `device_token`, `/health`, `/runs/{rid}/report`, `/npc/react`, `/runs/{rid}/export`, `/staff` 정적 페이지 |
| `server/app/devices.py` | `DeviceHub`의 연결·상태·`abort`·`ping_loop`, `DeviceConn.lock` |
| `server/app/db.py` | `make_engine`, `utcnow`, `json_col`, 기존 표 |
| `server/app/schemas.py` | `LogEvent`, `EvaluationResult`, `ReportText`, NPC 모델, `PostEvents*`, `FinishRunRequest`, `Ws*` |
| `contracts/tools/ref_floor_map.py`, `ref_eval.py` | 검사·변환·재평가. 서버는 고치지 않고 부른다 |
| `server/tests/test_server.py` | 기존 시험은 모두 그대로 통과해야 한다(9절) |

### 6.2 바꿀 것

| 파일 | 바꿀 점 |
| --- | --- |
| `server/app/factory.py` | 새 라우터 조립, 시작 때 정리 작업·`.tmp-*` 청소, WS 수신에 `object_used_ack` 처리와 활동 시각, `create_session`·`create_run`·`post_events`·`finish_run`을 `runs.py`로 옮김 |
| `server/app/devices.py` | `send(device_id, payload) -> bool`, `last_seen(device_id)`, ack 콜백 등록 |
| `server/app/db.py` | 5.7의 새 표·칸, `migrate()`, `init_db`에서 `migrate` 호출 |
| `server/app/schemas.py` | 5절의 새 모델. `ErrorBody.code`에 `map_busy`, `map_invalid`, `too_large`, `unknown_button`, `unknown_target` 추가. `CreateSessionRequest`를 v1·v2 두 모양으로. `WsAbort`에 `reason` |
| `server/app/settings.py` | 5.6절의 키, `button_tokens` 파싱(`tokens`와 같은 방식) |
| `server/.env.example` | `BUTTON_TOKENS` 예시 줄 |
| `server/pyproject.toml` | `python-multipart`(multipart 업로드), `jsonschema`를 dev에서 본 의존성으로 옮김 |
| `.github/workflows/contracts.yml` | 바꿀 것 없음. 새 시험도 `server/tests`에 두면 같이 돈다 |

### 6.3 버리거나 줄일 것

| 대상 | 처리 |
| --- | --- |
| `GET /buildings/{id}/zone-graph` | 남긴다. PC 데모와 옛 Quest 경로가 쓴다. 폰 v2는 I4만 쓴다. PC 데모가 맵 저장소로 옮겨 오면 지운다 |
| `seed_buildings` (Config/zone_graph.json → buildings) | 남긴다. 같은 이유 |
| v1 `POST /sessions`(`building_id`) | 남긴다. 맵 잠금·버튼 중계 없음. PC 데모가 옮겨 오면 지운다 |
| 폰 안의 floor_map.json 한 개만 쓰던 흐름 | 서버에는 없다. L4 몫 |

### 6.4 기존 DB에서 옮기기

지금 `server/firedrill.db`는 PC 데모와 폰 시험 기록뿐이다. 그래도 지우지 않고 옮긴다.

1. 서버가 켜질 때 `init_db`가 `db_meta.schema_rev`를 읽는다. 표가 없으면 rev 0이다.
2. rev가 낮으면 먼저 DB 파일을 `firedrill.db.bak-<rev>-<YYYYMMDDHHMMSS>`로 복사한다(SQLite 파일일 때만).
3. `SQLModel.metadata.create_all`이 새 표를 만든다(있는 표는 건드리지 않는다).
4. 있는 표에 새 칸을 `ALTER TABLE … ADD COLUMN`으로 더한다. 모두 `NULL` 허용이라 SQLite에서 된다. 칸이 이미 있으면(`PRAGMA table_info`) 건너뛴다.
5. 고유 인덱스는 `CREATE UNIQUE INDEX IF NOT EXISTS ix_runs_active_map ON runs(active_floor_map_id)`로 따로 만든다. SQLite의 `ADD COLUMN`은 UNIQUE를 못 붙이기 때문이다.
6. 옛 run은 `active_floor_map_id = NULL`이라 잠금에 걸리지 않는다. 끝나지 않은 옛 run(`outcome IS NULL`)도 그대로 둔다.
7. `schema_rev`를 올리고 커밋한다.

- 각 단계는 다시 돌려도 같은 결과가 나온다. 중간에 실패하면 서버를 띄우지 않고 백업 파일 이름을 로그에 적는다.
- Alembic은 쓰지 않는다. 의존성이 늘고, 바꿀 것이 칸 추가뿐이다.
- 옮기기에 실패해 되돌릴 때는 서버를 끄고 백업 파일을 원래 이름으로 복사한다.

### 6.5 Windows 개발 PC 제약 (AGENTS.md)

| 제약 | L2에서 지킬 것 |
| --- | --- |
| 서명 없는 실행 파일·DLL 차단 | 새 의존성은 순수 Python 휠만 쓴다. `python-multipart`는 순수 Python이다. `jsonschema`가 쓰는 `rpds-py`(확장 모듈)는 이미 dev 의존성으로 개발 PC venv에 깔려 있다 |
| uv가 받는 Python 차단 | 시스템 Python 3.15로 만든 venv를 그대로 쓴다. 의존성을 더한 뒤 `uv sync --project server --python <시스템 python.exe> --python-preference only-system` |
| 콘솔 스크립트 차단 | 서버·시험·도구는 `python -m uvicorn`, `python -m pytest`, `python scripts/…`로만 실행한다. 명세의 모든 명령을 이 모양으로 적는다 |
| 소스 빌드 패키지 불가 | `uvicorn[standard]`, `uvloop`, `httptools`를 쓰지 않는다. WebSocket은 지금처럼 `--ws wsproto` |
| 작업자 1개 | `--workers`를 주지 않는다(3절 상태 이유와 같음) |

- 버튼(L3)이 노트북 서버에 닿으려면 Windows 방화벽에서 8000번 포트 수신을 허용해야 한다. 폰도 같다. 서버 실행 안내(HANDOFF)에 적는다.
- 서버는 노트북의 고정 IP(공유기 DHCP 예약)로 띄운다. 버튼 펌웨어에 서버 주소가 들어가기 때문이다(L3와 맞출 점, 10절 U3).

## 7. 오류 처리

| 상황 | 서버 동작 | 응답 |
| --- | --- | --- |
| 토큰 없음·틀림 (기기, 버튼) | 처리 안 함 | 401 `bad_token` |
| 본문 모양 틀림 | 처리 안 함 | 422 `invalid` (첫 오류 위치) |
| 맵 검사 실패 | 저장 안 함 | 422 `map_invalid` + `issues` |
| 묶음·사진이 너무 큼 | 읽다가 멈춤 | 413 `too_large` |
| 맵·버전·파일·run·세션 없음 | — | 404 `not_found` |
| 같은 맵에 다른 기기의 진행 중 run | run 만들지 않음 | 409 `map_busy` + `busy` |
| 같은 기기의 진행 중 run이 있음 | 옛 run 닫음(`replaced`) 뒤 새로 만듦 | 200 |
| 같은 버전 동시 저장 | 고유 키 충돌 → 한 번 다시 | 200 (다른 버전 번호) |
| 사진 쓰기 실패 | 임시 폴더 지움, DB 안 씀 | 500, 로그 |
| 버튼 같은 `seq` 다시 옴 | 처음 응답 다시 | 200 |
| 버튼 연타·짝 없음·run 없음·기기 끊김 | 기록만 | 200 `routed: false` + `reason` |
| `object_used` 보내다 예외 | 기록, 연결 정리는 기존 허브가 함 | 200 `routed: false, reason: send_failed` |
| ack 안 옴 | 다시 보내지 않음 | 교관 화면 `timeout` |
| 폰이 `runs.stale_s` 동안 조용함 | run을 `closed(network)`로 닫고 맵 풂 | — |
| 닫힌 run의 기기가 다시 status를 보냄 | `abort(system, network)` 보냄 | — |
| 닫힌 run에 events·finish가 옴 | 받는다. finish는 평가 저장 | 200 |
| 재평가 예외 | `server_check.status = error` | finish는 200 |
| `ref_floor_map`·`ref_eval`을 못 불러옴 | 서버 시작을 멈춘다(시작 때 한 번 불러 본다) | — |
| `mobile_runtime.json`에 키 없음 | 서버 시작을 멈춘다 | — |
| DB 옮기기 실패 | 서버 시작을 멈추고 백업 이름을 로그에 | — |

- 서버 로그에는 토큰을 쓰지 않는다. 버튼 ID와 기기 ID만 쓴다.
- 학생 번호는 로그에 쓰지 않는다. run_id만 쓴다. DB와 레포트 API에서만 보인다.

## 8. 따로 시험하는 방법

L2는 다른 계층 없이 시험한다. 진짜 버튼·폰·편집기 대신 아래 가짜를 쓴다.

| 가짜 | 무엇 | 어디 |
| --- | --- | --- |
| 가짜 맵 묶음 | `contracts/examples/floor_map.demo_3f.json` + Config의 `scenario.json`을 묶은 것. 망가뜨린 변형(같은 구역 문, 출구 없음, 짧은 기준선, 사진 없음) | `server/tests/fixtures.py`에서 만든다 |
| 가짜 버튼 | `TestClient.post("/buttons/{id}/press")`. `seq`, `boot`를 시험이 정한다 | pytest |
| 가짜 폰 | `TestClient.websocket_connect("/ws/device/…")`로 붙어 `object_used`를 받고 ack를 보낸다 | pytest |
| 가짜 시계 | `clock.py`의 `FakeClock`. 연타·ack 시간 초과·stale을 잠 없이 시험한다 | pytest |
| 정리 작업 직접 부르기 | `app.state.runs.sweep()`을 시험이 부른다. 백그라운드 주기를 기다리지 않는다 | pytest |
| 현장용 가짜 버튼 | `scripts/fake_button.py --server http://<IP>:8000 --button btn_ext1 --token … [--repeat N --interval S --heartbeat]` | 진짜 서버에 |
| 현장용 가짜 폰 | `scripts/fake_phone.py --server … --device phone-01 --token … --map fm_… --participant 2-3-15` — 세션·run을 만들고 WS에 붙어 `object_used`를 받으면 바로 ack, 받은 시각을 찍는다 | 진짜 서버에 |

**pytest로 볼 것** (새 파일 `server/tests/test_maps.py`, `test_buttons.py`, `test_runs_v2.py`, `test_reports.py`)

| 시험 | 확인 |
| --- | --- |
| 묶음 검사 | 정상 묶음 `ok: true`. 망가진 변형마다 기대 `code`, `path`, `target`이 나온다. `validate`와 `POST /maps`의 `issues`가 같다 |
| 버전 | 같은 `floor_map_id`로 세 번 올리면 1, 2, 3. 클라이언트 `version`은 무시. 옛 버전 내려받기가 그대로다 |
| zone_graph | 저장된 `zone_graph` = `ref_floor_map.to_zone_graph(저장된 floor_map)` |
| 사진 | 올린 바이트와 내려받은 바이트가 같다. 목록에 없는 이름은 404. `../` 이름은 422 |
| 짝 표 | 짝을 바꿔도 맵 버전이 그대로. 내려받기의 `buttons`가 바뀐다. 그 버전에 없는 대상의 짝은 빠진다 |
| 토큰 | 다른 버튼의 토큰, 기기 토큰으로 press하면 401 |
| 중복 | 같은 `(button, boot, seq)` 두 번 → 폰에 한 번만 감, 두 응답이 같다. `boot`가 바뀌면 `seq: 1`도 새 누름 |
| 연타 | `debounce_s` 안 두 번째는 `routed: false, reason: debounce`. 계속 두드려도 `debounce_s`마다 하나는 간다 |
| 중계 | run 없음 → `no_active_run`. run 있음 → 가짜 폰이 `object_used`를 받고 칸이 I6과 같다. ack 뒤 `/staff/buttons`가 `applied`. ack 없이 시간 지나면 `timeout` |
| 대신 누르기 | `source: staff`로 간다. 짝 없는 대상도 간다 |
| 맵 잠금 | 둘째 기기 run → 409 `map_busy` + `busy`. 같은 기기 → 옛 run `replaced`. finish 뒤 다시 가능. 동시에 두 요청이어도 하나만 성공 |
| stale | 가짜 시계로 `stale_s`를 넘기면 run `closed(network)`, 맵 풀림. 그 run_id로 status를 보내면 `abort(system, network)`가 온다 |
| 학생 번호 | `02-03-07` → `2-3-7`. 범위 밖, 이름 글자 → 422 |
| 재평가 | 표준 로그 3종을 이벤트로 올리고 `golden/*.expected.json`과 같은 평가로 finish → `match`. 한 항목을 바꿔 finish → `mismatch`와 `diff`. 이벤트 하나를 빼면 `incomplete` |
| 레포트 | 목록 거르기(`2-`, `2-3-`, `2-3-15`), `2-3`은 422. 상세의 `path`, `staff_inputs`, `button_log`. 요약이 학생별 최근 run만 센다 |
| 옮기기 | 지금 모양의 DB 파일(시험이 옛 표 정의로 만든 것)에 서버를 띄우면 백업이 생기고, 옛 run·events가 그대로 읽히고, 새 API가 돈다. 두 번 띄워도 같다 |
| 기존 시험 | `test_server.py`, `test_contracts.py`, `test_floor_map.py`가 그대로 통과 |

**지연 측정 (누름 → 폰 반영)**

반영 시각을 한 장치의 시계로 잴 수 없다(버튼 시계는 믿지 않는다). 그래서 세 구간으로 나눠 잰다.

| 구간 | 재는 법 | 기록 |
| --- | --- | --- |
| A. 서버 안 | `sent_mono − received_mono` | `presses` |
| B. 서버 → 폰 → 서버 | `ack_mono − sent_mono`. 폰이 의도를 처리한 뒤 ack를 보내므로(L4와 맞출 점) "폰 반영 + 왕복"의 위쪽 한계다 | `presses` |
| C. 버튼 → 서버 | `age_ms`(뗀 순간 → 전송 시작, 재전송 대기 포함) + 버튼이 잰 왕복 `prev_rtt_ms`의 절반 이하. 버튼이 press·heartbeat에 실어 보낸다(11절 R3) | `presses.age_ms`, `button_state` |

- **자동 측정**: `scripts/press_latency.py`가 `presses`에서 `ack_mono − received_mono`(A+B)의 중앙값, 95%, 최대를 낸다. C는 `age_ms`와 `prev_rtt_ms` 분포로 따로 낸다. 위쪽 한계 합 = A+B+C.
- **영상 측정(검수 기준)**: 버튼과 폰 화면이 한 화면에 들어오게 다른 폰으로 고속 촬영(240fps)한다. 손가락이 버튼을 끝까지 누른 프레임에서 폰 화면이 바뀐 프레임까지 센다. `latency.samples`번 한다. 폰은 착용 상태 화면 그대로 쓴다.
- 영상 측정이 진짜 값이고, 자동 측정은 매번 시연 전에 망 상태를 보는 용도다.
- 가짜 폰으로 재면 B는 망 왕복만이다. 서버와 망의 몫을 폰 몫과 떼어 볼 수 있다.

## 9. 검수 기준

| # | 기준 | 확인 방법 |
| --- | --- | --- |
| 1 | `uv run --project server python -m pytest server/tests`가 모두 통과 (기존 + 8절 새 시험) | CI, 개발 PC |
| 2 | 편집기가 보낸 묶음의 `validate` 결과와 `POST /maps`의 판단이 항상 같다 | 8절 묶음 검사 시험 |
| 3 | 저장한 맵 버전은 바뀌지 않는다. 같은 `(fm, v)`의 내려받기에서 `floor_map`, `scenarios`, `zone_graph`, 사진 바이트가 언제나 같다 | 8절 버전·사진 시험 |
| 4 | 서버의 `zone_graph`가 폰 Core 변환 결과와 같다 | 계약 시험(L5·L4와 같이) |
| 5 | 한 맵에 진행 중 run은 언제나 하나 이하다 | 8절 맵 잠금 시험(동시 요청 포함) |
| 6 | 같은 버튼 신호를 여러 번 받아도 폰에는 한 번만 간다. 연타는 `debounce_s`마다 하나만 간다 | 8절 중복·연타 시험 |
| 7 | 누름 → 폰 반영이 `buttons.max_latency_ms` 이하: 영상 측정 `latency.samples`번의 평균과 최대 | 현장, 훈련용 공유기, 실제 버튼·폰 |
| 8 | 시연 망에서 자동 측정 A+B의 95%가 `buttons.max_latency_ms`의 절반 이하 [제안] | `scripts/press_latency.py` |
| 9 | 폰을 끄거나 망에서 빼면 `runs.stale_s` + `runs.reap_interval_s` 안에 맵이 풀린다 | 현장 또는 `fake_phone.py` |
| 10 | 표준 로그 3종의 재평가가 `match` | 8절 재평가 시험 |
| 11 | 지금 DB를 복사해 새 서버를 띄우면 백업이 생기고 옛 기록이 레포트 목록에 나온다 | 개발 PC에서 한 번 |
| 12 | 학생 이름을 받는 칸이 어디에도 없다. 로그에 학생 번호가 없다 | 코드 검토, 로그 검색 |
| 13 | 개발 PC에서 `python -m` 명령만으로 서버·시험·도구가 돈다 | 개발 PC |

## 10. 미결정

| # | 문제 | 권하는 쪽 | 누가 |
| --- | --- | --- | --- |
| U1 | 5.6절 [제안] 기본값들(연타 1초, stale 60초, ack 2초, 학년·반·번호 상한) | 표대로 시작하고 현장 시험 뒤 조정 | 사람 |
| U2 | `aborted` run을 반 요약 점수 평균에서 뺄지 | 뺀다(4.6) | 사람 |
| U3 | 서버 주소를 버튼에 어떻게 넣을지(고정 IP, mDNS 이름) | 공유기 DHCP 예약 고정 IP. mDNS는 Windows·펌웨어 양쪽 일이 늘어난다 | L3와 함께 |
| U4 | 토큰 역할 분리(폰 토큰으로 맵 올리기·run 닫기를 막을지) | 시연에서는 나누지 않는다. 학교에 실제로 두면 `staff` 역할만 맵·짝·닫기를 하게 나눈다 | 사람 |
| U5 | HTTPS | 두지 않는다. 훈련용 공유기 안의 닫힌 망이다(D4) | 사람 |
| U6 | 맵 지우기 | API로 두지 않는다. 잘못 올린 층은 새 `floor_map_id`로 다시 올리고, 목록에서 숨기는 칸(`hidden`)만 나중에 검토 | 사람 |
| U7 | 시연 전 시험용 학생 번호(교관이 직접 해 볼 때) | `0-0-0`을 시험용으로 허용하고 요약에서 뺀다? 지금은 범위 밖이라 거절된다 | 사람 |
| U8 | 짝 표 바꾼 이력을 남길지 | 남기지 않는다. `presses`의 `target_id`로 충분하다 | 사람 |
| U9 | 서버가 레포트 문장(`/report`)을 finish 때 스스로 만들지 | 지금처럼 폰이 부른다. 폰이 못 부르고 끝나면 뷰어가 상세를 열 때 `report_text: null` → L6가 "문장 만들기"를 부른다 | L6와 함께 |

## 11. 인터페이스 변경 요청

INTERFACES.md 초안과 다르게 해야 하거나, 초안에 없어 더해야 하는 점이다.

| # | 경계 | 요청 | 이유 |
| --- | --- | --- | --- |
| R1 | I3 | `ref_floor_map`의 `check`, `check_scenario`, `anchor_clearance`가 `(path, code, message)`를 돌려준다. code 목록을 `contracts/README.md`에 고정하고 C# `FloorMapConverter`도 같은 code를 낸다 | I3의 `issues[].code`를 "검사 함수 하나"에서 바로 얻기 위해서. 지금은 영어 문장뿐이라 서버가 문장을 해석해야 한다 |
| R2 | I3 | (a) `issues[]`에 `severity: error \| warn`을 더한다. `anchor_clearance`는 `warn`. (b) "모든 구역에서 출구까지 길이 있다"(`zone_unreachable`) 검사를 `ref_floor_map.check`에 넣는다(지금은 `test_contracts.py`에만 있음). (c) `map_bundle`에 표시용 `name`(예 "본관 3층")을 더한다. `floor_map`에 이름 칸이 없어 I4 `GET /maps`의 `name`을 채울 곳이 없다 | 저장을 막지 않는 경고가 필요하다. `zone_unreachable`은 I3 예시 code인데 함수가 없다. 목록 이름 출처가 없다 |
| R2d | I3 | **시나리오가 여럿일 때 불 위치 충돌.** `check_scenario`는 `floor_map.fire.origin_zone == scenario.fire.origin_zone`을 요구한다. 그래서 불 위치가 다른 시나리오 둘을 한 묶음에 넣으면 반드시 실패한다. `floor_map.fire`를 맵에서 빼고 시나리오에만 두거나, 묶음에서는 이 비교를 하지 않게 바꾼다(L1·L5와 결정) | I3은 "시나리오 1개 이상"인데 지금 함수로는 사실상 1개만 된다 |
| R3 | I5 | press·heartbeat 본문에 `boot`(정수, 켤 때마다 1 오르는 부팅 번호, 필수)를 더한다. 중복 키를 `(button_id, boot, seq)`로 한다. 선택 칸 `age_ms`(뗀 순간 → 이번 전송, 재전송이면 그만큼 늘어남)와 `prev_rtt_ms`(직전 요청의 보내기 → 응답 시간)를 더한다. press 응답에 `press_id`, `reason`을 더한다. L3 명세 초안의 요청 1(`boot`, `age_ms`)과 같은 내용이다 | `seq`는 켤 때마다 1로 돌아가 `(button_id, seq)`만으로는 재부팅 뒤 누름이 버려진다. `age_ms`, `prev_rtt_ms`는 지연의 버튼 쪽 구간(재전송 대기, 버튼 → 서버)을 재는 유일한 방법이다. 둘 다 버튼 시계로 잰 **길이**라 시각을 맞출 필요가 없다 |
| R4 | I11, I12 | (a) 409 `map_busy` 응답에 `busy: {run_id, device_id, participant_code, started_at}`을 붙인다. (b) `POST /staff/runs/{rid}/close`(교관이 진행 중 run을 강제로 닫아 맵을 풂)를 더한다. (c) 같은 기기가 새 run을 만들면 그 기기의 옛 진행 중 run을 서버가 닫는다(`replaced`) | 폰 앱이 죽거나 꺼진 채 run이 남으면 `runs.stale_s`까지 그 층을 못 쓴다. 교관이 누가 쓰는 중인지 보고 바로 풀 수 있어야 한다 |
| R5 | I12 | `POST /sessions`의 새 모양을 `schema_version: 2`로 두고, `building_id` 모양(v1)은 PC 데모가 옮겨 올 때까지 같이 받는다. `floor_map_version`은 정수만(`latest` 불가). `device_id`는 토큰의 기기와 같아야 한다. 응답에 정규화한 `participant_code`를 넣는다 | 칸을 바꾸면 `schema_version`을 올린다는 공통 규칙. PC 데모(main)가 지금 v1을 쓴다. 버튼 신호를 보낼 기기를 토큰으로 확인해야 한다 |
| R5b | I12 | 학년-반-번호 형식: 받을 때 `^\d{1,2}-\d{1,2}-\d{1,2}$`(공백 허용), 서버가 앞 0을 지워 `2-3-7`로 저장. 범위는 설정 키 `participant.max_*`. I10의 `participant` 거르기는 `G-`, `G-C-`, `G-C-N` 세 모양만 | INTERFACES가 "정규식은 L2 명세"라 했다. 끝 `-` 없는 앞부분 일치는 `2-1`이 `2-10`~`2-19`반을 섞는다 |
| R6 | I12 | WS `abort`에 선택 칸 `reason`(`staff_request`, `network`)을 더한다. 서버가 닫은 run의 기기가 다시 붙으면 `{by: system, reason: network}`를 보낸다 | 폰(L5)이 ABORT의 `data.reason`을 채우려면 서버 쪽 이유를 알아야 한다(I8) |
| R7 | 공통 설정 | INTERFACES의 `anchors.min_baseline_m`(서버)를 새로 만들지 않고, 이미 있는 `mobile_runtime.json`의 `alignment.min_baseline_m`을 서버가 읽는다. A·B 옆 문 거리도 같은 파일에 `alignment.min_anchor_to_door_m`로 둔다 | 같은 값을 두 곳에 두면 폰 정렬과 서버 검사가 어긋난다. 서버는 이미 `config_dir`의 JSON을 읽는다 |
| R8 | I4, I10, I11 | 조회 API 셋을 더한다. `GET /maps/{fm}/versions`(버전 목록), `GET /maps/{fm}/buttons`(맵별 짝 표), I10 상세에 `button_log`(그 run으로 간 누름과 ack·지연) | 편집기(L1)·교관 화면(L6)이 옛 버전과 짝을 보려면 필요하다. `button_log`는 레포트에서 "버튼이 안 먹었다"를 확인하는 근거다 |
| R9 | I6 | 폰은 `object_used_ack`를 **의도를 엔진에 넣은 뒤** 보낸다(받자마자가 아니라). `ignored: true`도 같은 때 | ack 시각을 "폰 반영"의 위쪽 한계로 쓰기 위해서다(8절 지연 측정 B 구간). L4가 지킬 점 |
| R10 | 공통 | `ErrorBody.code`에 `map_busy`, `map_invalid`, `too_large`, `unknown_button`, `unknown_target`을 더한다(지금 `schemas.py`는 5개만 허용) | 새 오류를 같은 형식으로 내기 위해서 |
