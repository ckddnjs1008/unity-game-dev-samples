# 검증 기록 — 2026-12-10

## 선정

- state/2026-12-10.json은 이전 시도 두 번이 `API Error: Can't reach the API server — check your internet or DNS (ENOTFOUND)`로 실패한 기록이었다. posts/examples/media에 이날 파일이 없어 처음부터 작성했다.
- 요청함 미사용 항목 없음, 근거가 확인된 성과 후속 주제 없음 → backlog. 최근 발행 분야가 21 자료구조(12-05) → 22 알고리즘 → 23 아키텍처 → 24 AI → 25 디자인 패턴 순이라 가장 오래 비어 있는 자료구조의 첫 미사용 주제 `heap`을 골랐다.
- 핵심 하나: SiftDown에서 두 자식 중 더 작은 쪽을 골라야 하는 이유(왼쪽부터 보는 버그 → 다익스트라 비용 오류). 부수 내용: 다익스트라 연결(중복 항목 + done), 같은 우선순위 순서, Unity에서 PriorityQueue 사용 불가 확인.
- 격자 BFS 글(/18)에 링크했다. 브라우저, Claude/Codex 검토 도구, 발행 도구는 실행하지 않았다.

## 실행 (macOS arm64, .NET SDK 10.0.400, net8.0 / C# 9, 블로그 폴더 기준)

```sh
dotnet run -c Release --project examples/2026-12-10/Tests/Check.csproj -- "$PWD/media/2026-12-10/plan.json"
dotnet run -c Release --project examples/2026-12-10/Smoke/Smoke.csproj
dotnet build -c Release --no-incremental examples/2026-12-10/NetStandardCompile/NetStandardCompile.csproj
dotnet build -c Release --no-incremental -p:Probe=true examples/2026-12-10/NetStandardCompile/NetStandardCompile.csproj   # 실패가 기대값
python3 examples/2026-12-10/run_unity_check.py
python3 examples/2026-12-10/sync_post.py
```

- Tests(출력 test-output.txt): `PASS: 1604596 assertions total`. 본문 MinHeap.cs·GridPath.cs를 Compile Include로 그대로 참조한다.
  - 본문 예제: 5,3,8,1,4,2 → 배열 [1,3,2,5,4,8]. 꺼낸 순서 올바른 힙 1,2,3,4,5,8 / 왼쪽 우선 힙 1,3,2,5,4,8.
  - 빈 힙 TryPop/TryPeek false, Peek가 항목을 제거하지 않음.
  - 같은 우선순위 A,B,C(모두 1) → A,C,B.
  - 무작위 대조 360,000연산(범위 3/50/1000 × 40회 × 3,000연산, 10%는 int.MinValue/MaxValue). 매 연산 뒤 꺼낸 값 = 참조 목록 최솟값, Count, TryPeek, 힙 규칙(모든 부모 ≤ 자식). Swapped 콜백으로 센 교환 횟수가 Push ≤ 높이, Pop ≤ 높이 + 1인지 확인. 관찰 최대: 원소 458개, Push 교환 8, Pop 교환 9.
  - 왼쪽 우선 힙: 30개씩 200회, 6,000번 꺼냄 중 4,187번이 최솟값 아님.
  - 본문 격자(3×4, 늪 [1,1]·[1,2]): (3,1) 올바른 힙 4, 왼쪽 우선 힙 6, 다른 칸은 모두 같음. 올바른 힙 결과 전체가 독립 판정기와 같음.
  - 무작위 격자 3,000개(1~8 × 1~8, 비용 1~9, 20% 벽): 독립 판정기(힙 없이 변화가 없을 때까지 이웃 갱신, long 누적)와 올바른 힙 전부 일치, 왼쪽 우선 힙은 390개 불일치.
  - 예외: null → ArgumentNullException, x=4·y=-1 → ArgumentOutOfRangeException, 벽 시작 → ArgumentException, 비용 합 넘침({1, int.MaxValue-1, 5}) → OverflowException, 벽 뒤 칸 Unreachable.
  - 테스트 작성 중 발견: 칸 비용이 int.MaxValue이면 next == Unreachable이라 갱신되지 않는다(도달 불가와 구별 불가). 본문 GridPath 절에 한계로 적었다.
  - (REVISE 반영) 누적 비용이 정확히 int.MaxValue인 경우도 같은 문제였다({1, int.MaxValue-1, 1}의 오른쪽 끝이 Unreachable로 반환). GridPath에 `next == Unreachable`이면 OverflowException을 던지게 했고, {1, int.MaxValue-1, 1}·{1, int.MaxValue} → OverflowException, {1, int.MaxValue-2, 1} → 오른쪽 끝 int.MaxValue-1 반환 단언 3개를 추가했다.
- Smoke(본문 Program.cs, 출력 smoke-output.txt, `--no-build`로 빌드 경고 없이 저장): 본문 text 블록과 같다.
- NetStandardCompile(netstandard2.1, C# 9): MinHeap.cs·GridPath.cs 경고 1(CS0649, Swapped 미대입), 오류 0. `-p:Probe=true`로 PriorityQueueProbe.cs를 넣으면 `error CS0246: 'PriorityQueue<,>' 형식 또는 네임스페이스 이름을 찾을 수 없습니다`.
- Unity 실행(run_unity_check.py, 출력 unity-run-output.txt): Unity 6000.0.81f1 `-batchmode -quit -nographics -executeMethod HeapCheck.Run`. 빈 manifest로 만든 새 프로젝트이며 Unity가 기본 패키지 목록을 채웠다. API 호환 수준은 바꾸지 않았다(ProjectSettings `apiCompatibilityLevel: 6`, 에디터 API 출력 `NET_Standard_2_0` — 열거형 이름이며 Unity 문서의 기본값 .NET Standard 2.1과 같은 설정으로 보지만 열거형 이름과의 대응은 문서로 확인하지 않았다).
  - 1회차: 본문 예제 출력이 콘솔과 같고 `HEAP_CHECK_OK`, 종료 코드 0.
  - 2회차: PriorityQueueProbe.cs 추가 → `Assets/Scripts/PriorityQueueProbe.cs(8,25): error CS0246 ... 'PriorityQueue<,>'`, 종료 코드 1. 실행 뒤 probe 파일은 지웠다.
  - 에디터 메서드 실행이며 Play 모드, MonoBehaviour, 실제 지형, 성능, .NET Framework 호환 수준은 확인하지 않았다. 생성된 Library/Temp는 용량 때문에 지웠다.
- 실행 시간은 측정하지 않았다. 본문 복잡도(O(log n), O(V log V))는 분석이며, 교환 횟수 상한만 테스트로 확인했다.

## REVISE 반영 (2026-12-10)

- 중복 삽입 설명: 이 격자는 칸에 들어가는 비용이 이웃과 무관하므로 올바른 힙에서는 처음 넣은 비용이 최소이고 칸마다 한 번만 삽입된다(분석). 중복 삽입과 done 건너뛰기는 간선마다 비용이 다른 그래프에 해당한다고 본문과 코드 주석을 고쳤다. 칸별 삽입 횟수를 세는 임시 계측은 실행 권한 문제로 하지 못했고, 본문에 분석이라고 적었다.
- 복잡도: 교환 횟수 O(log n)과 List<T> 용량 확장으로 인한 개별 Push O(n)(분할 상환 O(log n))을 구분했다. 테스트는 교환 횟수만 확인.
- A*: 큐 우선순위 g+h와 누적 비용 g를 구분하라는 문장을 추가했다.
- 재실행: Tests PASS 1,604,596, Smoke 출력 변화 없음, netstandard2.1 경고 1·오류 0, Unity 6000.0.81f1 1회차 HEAP_CHECK_OK·2회차 CS0246(기대값), sync_post OK. plan.json 해시가 같아 렌더링 캐시 사용, frame_0207 다시 열어 확인.

## 애니메이션

- AnimationPlan.cs는 실제 MinHeap<int>를 호출하고 Swapped 콜백 직후의 배열로 장면을 만든다. Push 6단계는 매 Push 뒤 배열, Pop은 교환 직후 배열을 기대값과 대조하며, 잘못된 힙은 [2]·[4]의 규칙 위반과 다음 Pop의 3을 단언한다. 13단계 × 16프레임 = 208프레임, 20.8초.
- 1차 렌더링 후 프레임 95/127/191/207을 열어 확인했다. 잘못 꺼낸 3이 "꺼낸 순서"에서 초록으로 보여 오해 소지가 있어, 더 작은 값이 남아 있는데 먼저 나온 값은 붉게 칠하도록 바꾸고 다시 렌더링했다.
- 최종 렌더링: frame_0111(7/13, 루트 8·끝 1 교환), frame_0175(11/13, 8이 왼쪽 3과 교환), frame_0207(13/13, 꺼낸 순서 1 초록·3 붉은색, 배열 [2,5,4,8])을 열어 값·색·캡션이 기록과 같고 정지 상태에서 잘림·겹침이 없음을 확인했다. frame_0050은 이동 중 프레임이라 상자가 잠시 겹친다(전환 애니메이션).
- manifest: plan_sha256 e751020d507fc145c7258b9bebf2faf1cd6eda3734c1c8a1c085f40666366efa, gif_sha256 b3b6446910113dec0cc479fb977a1382bc1596426d17a30e812c068d8ef88d5a, 900,499바이트, GIF 73프레임.

## 원고

- posts/2026-12-10.md, .meta.json 작성, .html은 tools/render-blog-post.py로 생성.
- sync_post.py: C# 코드 블록 3개가 MinHeap.cs, GridPath.cs, Smoke/Program.cs와 같고, text 블록이 smoke-output.txt와 같고, 목차 첫 줄이 제목이며 나머지 10개가 H2 제목·순서·`#section-N` 링크와 일치.
- 같은 우선순위에 순서 번호를 더하는 변형은 구현·실행하지 않았고 본문에도 그렇게 적었다.

## 출처 (cache/sources.md에 2026-12-10로 추가)

- PriorityQueue<TElement,TPriority> 문서: 4진 최소 힙, 낮은 우선순위 먼저, 같은 우선순위 FIFO 미보장, 버전 목록 net-6.0 이후. Applies to 표는 가져오지 못했다.
- Unity 6000.0 .NET 프로필 문서(docs.unity.com으로 301): .NET Standard 2.1이 기본, .NET Framework 선택 가능.
- algs4 MinPQ.java: sink가 두 자식 중 작은 쪽을 고른 뒤 비교.
- Unity C# 컴파일러 문서(2026-12-02 확인, 재조사 안 함).

## REVISE 반영 (2차)

- A* 안내 단락: 우선순위만 g+h로 바꾸면 기존 done 로직을 그대로 쓸 수 있는 것처럼 읽히던 설명을 지우고, 후속 주제 소개로 줄였다(목표 좌표·추정값·g 분리·목표를 꺼낼 때 종료 조건을 함께 바꿔야 하고, 추정값에 따라 done 확정 가능 여부가 달라진다는 점만 언급). A*는 구현·실행하지 않았다.
- 단언 수: 본문을 test-output.txt의 `PASS: 1604596 assertions total`에 맞춰 1,604,596으로 고쳤다.
- 콘솔 생성 명령에 `-f net8.0`을 붙였다. SDK 10.0.400에서 `dotnet new console -n HeapCheck -f net8.0`이 `<TargetFramework>net8.0</TargetFramework>`로 생성되는 것을 확인했다(임시 폴더 /tmp/hc-check-1210).
- 같은 우선순위 절: 선입선출 미보장과 실행 간 비결정성을 구분했다. MinHeap은 무작위 요소가 없어 같은 삽입 순서면 같은 결과(Smoke·Unity 실행 모두 A, C, B)이고, 순서 번호로 동률을 해소해도 삽입 순서(이웃 순회 순서·입력)가 재현되어야 같은 결과가 난다고 적었다. 점검 목록 항목도 같이 고쳤다.
- 코드·출력·애니메이션은 바뀌지 않았다. sync_post.py 재실행 OK(코드 블록 3, smoke 출력, 목차 10).
