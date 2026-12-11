# 검증 기록 — 2026-12-08

## 선정

- 요청함 미사용 항목과 성과 기반 후속 주제가 없어 backlog에서 골랐다. 로컬 원고 기준 AI가 가장 오래 비어 있어(12-03) `behavior-tree`를 선택했다.
- /19(감지와 판단 분리)와 겹치지 않도록 감지는 bool 입력으로 두고, 틱 사이의 재시작 위치와 중단 처리만 다뤘다.
- 브라우저, 검토 도구, 발행 도구는 실행하지 않았다.

## 실행 (macOS, .NET SDK 10.0.400, net8.0 / C# 9)

```sh
애니메이션 단계 기록은 테스트 프로그램의 첫 번째 인자로 출력 경로를 지정했을 때 생성합니다. 이 출력은 테스트 실행에 필수가 아닙니다.
dotnet run -c Release --project examples/2026-12-08/Smoke/Smoke.csproj
dotnet run -c Release --project examples/2026-12-08/NoAbort/NoAbort.csproj
dotnet build -c Release examples/2026-12-08/UnityCompile/UnityCompile.csproj
```

- Tests: `PASS: 6535591 assertions total` (test-output.txt). BehaviorTree.cs와 GuardTree.cs 원본을 참조한다.
  - 자식 3개 결과 조합 27가지 × Sequence/Selector × 두 재시작 방식의 반환값과 실행한 자식.
  - 길이 14 입력 16,384개(1초 간격), 무작위 간격 0.005~0.1초의 300틱 입력 20,000개(seed 20261208)를 독립 상태 계산(Reference)과 대조.
  - 모두 FromFirst: 가지 완료 0개. 모두 FromRunning: 안 보이는데 공격 12,392개, 보이는데 순찰 13,980개(입력열 수).
  - 중단 전달, 새 행동 시작 → 이전 행동 정리 순서, 도착 검사 이동과 FromFirst의 조합, 잘못된 인자 예외.
- Smoke: 본문 Program.cs. 출력은 smoke-output.txt.
- NoAbort: BehaviorTree.cs에서 `previous != i`가 있는 Abort 호출 줄만 지운 복사본. 출력은 no-abort-output.txt.
- UnityCompile: Unity 6000.0.81f1 UnityEngine.CoreModule 참조, netstandard2.1 / C# 9. 오류 0, CS0649 경고 2(직렬화 필드).
- Unity 에디터에서 GuardTreeRunner를 실행하지 않았다. 본문 Console 출력은 기대 결과로 표시했다.

## Codex MINOR 반영 (2026-12-08)

- GuardTreeRunner.OnDisable에서 `runningAction`을 `(없음)`으로 되돌리고 본문 코드 블록도 같게 고쳤다. BehaviorTree.cs와 GuardTree.cs는 바꾸지 않았다.
- 본문에 틱 비용이 방문한 노드 수와 각 조건·행동의 비용에 달린다는 설명을 추가했다. 코드 구조에 근거한 설명이며 시간을 측정하지 않았다.
- 위 UnityCompile 결과는 이 수정 전 기록이다. 수정한 GuardTreeRunner.cs의 참조 컴파일과 sync_post.py 확인은 아직 다시 실행하지 않았다.

## 애니메이션

- 세 트리의 실제 추적을 본문 표와 같은 기대값으로 대조한 뒤 plan.json에 쓴다.
- `python3 ../../tools/render-tistory-animation.py 2026-12-08`: 11단계, 264프레임, 26.4초.
- 첫 렌더링에서 4·7·11틱 프레임을 열어 확인했다. 11틱 캡션의 "섞어 쓴 트리만"이 사실과 달라 고치고 다시 렌더링했으며, 이후 6·11틱 프레임을 확인했다. 잘림·겹침 없음.

## 원고

- sync_post.py로 본문 코드·출력 블록이 원본 파일과 같고, 목차 제목·순서·링크가 H2 9개와 같음을 확인했다.
- 출처는 web-fetch로 확인해 cache/sources.md에 추가했다. C# 컴파일러 문서는 12-02 확인분을 썼다.

## 2026-12-08 Codex 지적 수정 후 확인

- `dotnet build -c Release examples/2026-12-08/UnityCompile/UnityCompile.csproj`로 GuardTreeRunner.cs를 Unity 6000.0.81f1 `UnityEngine.CoreModule` 참조, `netstandard2.1` / C# 9 대상으로 다시 컴파일했다. 오류 0, 기존 직렬화 필드 CS0649 경고 2개.
- `python3 examples/2026-12-08/sync_post.py` 결과 `OK 9 sections`: 수정된 본문 코드가 원본과 같고 목차 링크 9개가 H2 순서와 일치한다.
- Unity 에디터 Play Mode는 실행하지 않았다.
