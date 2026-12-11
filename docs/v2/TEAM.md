# 팀원 분배 안내 (v2)

v2 계층 L1~L6을 팀원에게 나눠 맡길 때 쓰는 문서다. 계층마다 무엇을 받고, 무엇을 만들고, 남과 어디서 맞닿는지 적었다. 계층은 [INTERFACES.md](INTERFACES.md)의 경계로만 맞닿는다. 그래서 경계 형식만 지키면 각자 따로 만들고 따로 시험할 수 있다.

## 1. 받는 사람이 읽을 순서

1. `AGENTS.md`: 저장소 규칙(수치는 설정 파일로, Core는 UnityEngine 참조 금지, LLM은 판정 금지, 개발 PC 제약)
2. [README.md](README.md): 전제, 결정 D1~D8·X1~X5, 계층 표
3. [INTERFACES.md](INTERFACES.md): 공통 규칙, 자기가 만들고 받는 경계, 설정 키
4. 자기 계층 명세서 `L?_*.md`. 6절 '바꿀 것', 8절 '따로 시험하는 방법', 9절 '검수 기준'을 먼저 본다.
5. 흐름 전체가 궁금하면 [../mobile/FLOW.md](../mobile/FLOW.md)

AI에게 맡길 때도 같은 순서로 읽게 한다.

**주의**: 지금 `AGENTS.md`의 "현재 범위"는 아직 PC 데모 기준이다("PC 데모만 만든다"). v2가 승인되면 `AGENTS.md`와 `docs/HANDOFF.md`를 v2 기준으로 고쳐야 한다. 고치기 전에 AI에게 맡기면 AI가 범위 밖이라며 멈출 수 있다.

## 2. 계층별 꾸러미

| 계층 | 명세서 | 만드는 것 | 주로 고치는 곳 | 필요한 것 | 혼자 시험하는 법 |
| --- | --- | --- | --- | --- | --- |
| L1 맵 제작 | [L1](L1_MAP_AUTHORING.md) | 스캔 변환기, PC 웹 맵·시나리오 편집기 | 변환기 코드, 편집기 정적 페이지, `ref_floor_map.py` 검사 | Python, 브라우저, LiDAR iPhone·iPad와 스캔 앱(조사 중) | 표본 파일, 가짜 `/maps/validate` (8절) |
| L2 서버 | [L2](L2_SERVER.md) | 맵 저장소, 버튼 중계, 세션·run, 레포트·교관 API | `server/app/` | Python 3.12 이상, uv | 가짜 버튼·가짜 폰 스크립트, pytest (8절) |
| L3 IoT 버튼 | [L3](L3_IOT_BUTTON.md) | 버튼 장치와 펌웨어 | 새 펌웨어 폴더 | 부품(XIAO ESP32C3, 60mm 버튼, LiPo), 납땜, arduino-cli | `fake_server.py`, `button_sim.py` (8절) |
| L4 폰 앱 | [L4](L4_PHONE_APP.md) | 앱 셸, 맵 선택·정렬, 착용, 입력 어댑터, 서버 연결 | `Platform/Mobile/`, `Runtime/Net/` | Unity 6000.6.8f1, Galaxy S26, 머리 케이스 | 엔진 없는 EditMode, 가짜 서버 PlayMode, 기기 실기 (8절) |
| L5 훈련 핵심 | [L5](L5_TRAINING_CORE.md) | 의도 출처, 문 통과, 중단 이유, 훈련 수명(I14), 평가 변경 | `Core/`, `Runtime/Flow`, `Runtime/Interact`, `ref_eval.py` | Unity, Python | EditMode, ScriptedPlayer, 표준 로그 비교 (8절) |
| L6 웹 화면 | [L6](L6_WEB_SCREENS.md) | 교관 화면, 레포트 뷰어 | `server/app/static/` | 브라우저, Python(가짜 API) | 가짜 API 서버 장면 10개, `selftest.html` (8절) |

**사람 수에 따라 묶는 예**
- **3명**: (L2+L6) 서버·웹 / (L4+L5) 폰·엔진 / (L1+L3) 맵·버튼
- **4명**: L2+L6 / L4 / L5 / L1+L3
- **5명 이상**: L6을 따로 떼고, 그다음 L3을 떼어 계층마다 한 명씩

L4와 L5는 I14(훈련 수명)로 아주 가깝게 맞닿는다. 사람을 나누면 I14를 먼저 함께 고정해야 한다.

## 3. 같이 쓰는 파일과 맡는 사람

여러 계층이 같은 파일을 고친다. 파일마다 맡는 계층을 하나 두고, 다른 계층은 그 사람에게 요청한다.

| 파일 | 고치는 계층 | 맡는 계층 |
| --- | --- | --- |
| `contracts/schemas/*` (새 스키마, 기존 스키마 선택 칸) | L1, L2, L4, L5 | **계약 담당** (아래 4절 0단계) |
| `server/app/schemas.py` | L2, L6 | L2 |
| `Runtime/Contracts/PlatformContracts.cs` (`Intent`, I14) | L4, L5 | L5 |
| `contracts/tools/ref_floor_map.py` (code·level, 새 검사) | L1, L2 | L1 |
| `contracts/tools/ref_eval.py`, `Core/Evaluation`, `Config/evaluation.json` | L2, L5 | L5 |
| `Config/runtime.json`, `Config/mobile_runtime.json` | L1, L2, L4, L5 | 키를 더하는 계층이 더하고, 같은 키를 두 번 만들지 않는다 (INTERFACES 설정 키 표가 기준) |
| `server/app/factory.py` (경로 등록) | L1, L2, L6 | L2 |
| `contracts/golden/*` (표준 로그) | L5 | L5. 기대값은 사람이 승인한다 (X3) |

## 4. 작업 순서

```
0단계 계약 고정 ──┬─> L2 서버 ──────┬─> 통합 1: 버튼 → 서버 → 가짜 폰
(한 사람, 짧게)   ├─> L3 버튼 ──────┘
                  ├─> L5 엔진 ─┬─> L4 폰 ─> 통합 2: 버튼 → 서버 → 폰 → 엔진
                  │            └─(I14)─┘
                  ├─> L1 맵 제작 ──────────> 통합 3: 스캔 → 맵 → 폰 정렬
                  └─> L6 웹 화면 ──────────> 통합 4: 교관 화면·레포트 (실제 서버)
```

- **0단계 계약 고정**: 한 사람이 INTERFACES v1.1의 형식을 계약 파일로 옮긴다. 스키마, `schemas.py` 모델, `Intent`·`ITrainingLifecycle` 껍데기, 선택 칸이 이 단계에 들어간다. 기능 없이 형식만 옮기고, 기존 시험이 그대로 통과해야 한다. 이게 합쳐져야 나머지가 같은 이름으로 동시에 시작한다.
- 각 계층은 0단계 뒤 자기 브랜치(`v2/l1-map`처럼)에서 일하고, 자기 9절 검수 기준을 채우면 PR을 낸다.
- **INTERFACES를 바꿔야 하면** 혼자 바꾸지 않는다. 계약 담당에게 요청하고, 영향을 받는 계층이 함께 본 뒤 INTERFACES와 계약 파일을 같은 커밋에서 고친다.
- **통합은 위 1~4 순서**로 한다. 통합 2가 실제 시연(착용 보행)의 핵심이다.

## 5. 사람이 정할 것 (분배 뒤에도 남는 것)

| 무엇 | 누가 |
| --- | --- |
| v2 명세 승인 → `AGENTS.md`·`docs/HANDOFF.md`를 v2 기준으로 고침 | 팀 |
| 기존 RoomPlan 앱 선정 (X4, L1) | L1 담당 |
| 새 표준 로그 3종의 기대값 승인 (X3) | 팀 (L5가 생성해 올림) |
| 버튼 부품 구매 | L3 담당 |
| 설정 기본값 조정 (X5) | 현장 시험 뒤 각 계층 |
| 각 명세서 10절 미결정 | 각 계층 담당이 정하고, 경계에 닿으면 계약 담당과 |
