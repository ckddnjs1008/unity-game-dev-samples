# 검증 기록: 2026-12-05

## 선정과 범위

- 역할: 작성 담당(복구 작성). ORCHESTRATION.md를 읽은 뒤 cache/context.md, AGENTS.md의 글 기준, EDITORIAL.md, feedback.md(규칙 없음), config.json을 읽었다.
- state/2026-12-05.json의 실패 사유는 `claude 작성 실패: API Error: Can't reach the API server — check your internet or DNS (ENOTFOUND)`였다. posts/examples/media에 이날 파일이 없어 처음부터 작성했다.
- 주제: 요청함 미사용 항목 없음, 성과 후속 없음 → 지정된 backlog 미사용 `hash-collision`(자료구조). 12-03 ai-perception(AI), 12-04 strategy(디자인 패턴)와 소재가 겹치지 않는다. 기존 배열 글(/10)은 링크로만 연결했다.
- 핵심 하나: 선형 탐사에서 삭제한 칸을 빈 칸으로 되돌리면 뒤로 밀려난 키를 못 찾는 버그와 삭제 표시(tombstone)로 고치는 방법. 부수 함정 세 가지(삭제 칸 즉시 재사용에 따른 중복, 음수 키의 %, 삭제 표시 누적과 Rebuild), 분리 연결법 비교, Dictionary 선택 기준.
- 브라우저(관리 화면, 공개 글), Claude/Codex 검토 도구, 발행 도구는 실행하지 않았다.

## 환경과 재실행

- macOS arm64, .NET SDK 10.0.400. Tests, Smoke: net8.0 / LangVersion 9.0. NuGet 원본은 비워 두었다(외부 패키지 없음).
- Tests/Check.csproj는 본문 LinearProbingTable.cs와 ChainedTable.cs를 Compile Include로 직접 참조한다. 같은 코드를 다시 구현하지 않았다.
- Tests/Program.cs는 첫 번째 인자를 plan 경로로 받고, 인자가 없으면 BLOG_ANIMATION_PLAN을 사용한다.

```sh
cd examples/2026-12-05/Tests
dotnet run -c Release -- ../../../media/2026-12-05/plan.json
```

- 실제 출력은 test-output.txt에 있다. 요약: `PASS: 400000 random operations matched Dictionary<int,int> (max capacity 4096, max deleted 731, max probes 138)`, `PASS: naive removal lost existing keys in 11310 lookups`, `PASS: churn 10000 remove+set with 4 live keys (max capacity 8, max probes 4)`, `PASS: 1783512 assertions total`(Codex 검토 반영 후 재실행 값. 이전 값은 1783481).
- Check.csproj는 `CheckForOverflowUnderflow=true`로 컴파일한다(검토 반영 후 추가).
- 내용:
  - 본문 시나리오: 3/11/19가 [3]/[4]/[5]에 들어가고 확인한 칸이 1/2/3칸인지 확인했다. 그냥 비우기에서는 19를 못 찾고 Count가 2로 남는다(19는 [5]에 그대로 있음). 삭제 표시에서는 3칸 탐사로 [5]의 102를 찾는다.
  - 그냥 비우기 테이블에 `Set(19, 999)`를 하면 [4]에 들어가고 Count가 3이 되어, [4]와 [5]에 19가 하나씩 생긴다.
  - 삭제 표시 테이블에서 `Set(19, 200)`은 [5]를 갱신한다(Count 2, 삭제 칸 1). `Set(27)`은 4칸 확인 후 [4]를 재사용한다(삭제 칸 0). `Remove(19)` 뒤에는 19가 남지 않는다.
  - C#에서 `-5 % 8 == -5`인지 확인했다. HomeSlot은 -5→3, int.MinValue→0, -1→7이고 칸 수 9에서도 맞는다. -5, -1, int.MinValue, int.MaxValue, 0을 넣고 다시 찾았다.
  - 생성자 예외: LinearProbingTable(1), ChainedTable(0).
  - 분리 연결법도 같은 시나리오에서 19를 유지하고 갱신 후 Count가 2인지 확인했다.
  - Dictionary<int,int> 무작위 대조: 시드 5개 × 키 범위 4가지 × 20,000연산. 키의 절반은 8의 배수다. 매 연산 뒤 두 테이블의 TryGetValue·Remove 반환값·Count를 비교하고, `(Count + DeletedSlots) * 4 <= Capacity * 3` 불변식을 확인했다. 각 실행이 끝나면 전체 키를 다시 확인했다.
  - 그냥 비우기 무작위 실행(칸 64개, 2,000연산, 매 연산 뒤 전체 키 조회): 찾지 못한 경우가 누적 11,310건이었다. 0건이면 테스트가 실패하도록 만들었다.
  - churn: 시작 칸이 [0]인 키 4개를 유지하며 삭제와 추가를 10,000회 반복했다. 최대 칸 수 8, 최대 탐사 4칸. 탐사 수는 매 반복 뒤 살아 있는 키 4개를 찾은 성공 조회에서만 집계했다(실패 조회·삽입·삭제 제외).
- 무작위 대조의 최대 칸 수 4,096과 최대 탐사 138칸은 각각 따로 집계한 관찰 최대값이다. 최대 탐사가 나온 순간의 칸 수는 기록하지 않았으므로 두 값을 같은 순간의 값으로 보고하지 않는다(본문도 이렇게 고쳤다). 8의 배수 키가 8의 배수 칸에 몰렸다는 해석은 코드 구조에서 추정한 것이고 별도로 측정하지 않았다. 본문에도 이렇게 밝혔다.
- 속도(시간) 측정은 하지 않았다. 본문에서도 두 방식 가운데 어느 쪽이 빠르다고 주장하지 않았다.
- 본문의 "삭제 칸을 즉시 재사용하는 변형에서 Remove 뒤 옛 값이 다시 검색될 수 있다"는 구현·실행하지 않은 추론이며, 본문에 그렇게 표시했다.

```sh
cd examples/2026-12-05/Smoke && dotnet run -c Release
```

- 본문 독자용 Program.cs를 그대로 실행했다. 실제 출력은 smoke-output.txt에 있다(`empty: count=2, find 19 -> not found` / `tombstone: count=2, find 19 -> 102`).

## netstandard2.1 컴파일

```sh
cd examples/2026-12-05/NetStandardCompile && dotnet build -c Release
```

- netstandard2.1 / C# 9 설정으로 LinearProbingTable.cs와 ChainedTable.cs를 컴파일했다. 결과는 경고 0, 오류 0이다. 두 파일은 UnityEngine을 참조하지 않으므로 Unity 어셈블리 참조 컴파일은 하지 않았다.
- Unity 에디터에서 테이블 코드를 실행하지 않았다. 이 글에는 MonoBehaviour가 없으며, 억지 Unity 컴포넌트를 붙이지 않았다.

## 애니메이션

- AnimationPlan.cs는 실제 LinearProbingTable 두 개(useTombstone false/true)를 호출한다. 장면 수는 10개다. 실제 검사 범위(검토 반영 후): 2~4단계는 반환 칸과 LastProbeCount, 5·7단계(Remove(11))는 직후 LastProbeCount == 2, [4] 상태(5단계 Empty, 7단계 Deleted), Count == 2, DeletedSlots(0/1), 6단계는 IndexOf 결과 -1·LastProbeCount 2·Count 2, 8단계는 결과 5·LastProbeCount 3, 9·10단계는 반환 칸·LastProbeCount·Count·DeletedSlots. 하나라도 어긋나면 예외가 나서 계획 생성이 실패한다. 1단계(빈 테이블)에는 단언이 없다. '확인한 칸' 경로는 모든 단계에서 직후의 실제 LastProbeCount로 만든다(이전의 `Path(..., 11, 2)` 고정값 제거). 각 장면의 칸 상태는 StateAt/KeyAt으로 테이블에서 직접 읽는다.
- `python3 ../../tools/render-tistory-animation.py 2026-12-05`로 Unity 6000.0.81f1 batchmode 렌더링에 성공했다.
- 1차 렌더링에서 frame_0143(6/10)과 frame_0239(10/10)를 확인했다. '찾음/저장' 초록(#285D59)과 '다른 키가 있는 칸' 청록(#245D66)이 거의 구분되지 않았다. 색을 바꿔(Occupied #36598A, Ok #2E7D4F, Empty #1F2B45, Fail #8A3B3B) 계획을 다시 생성하고 다시 렌더링했다.
- 최종 렌더링에서는 frame_0095(4/10, Set(19) 3->4->5 [5]에 저장), frame_0143(6/10, 그냥 비우기 IndexOf(19) [4] 붉은색, 결과 '없음 (오답)'), frame_0167(7/10, [4] 삭제), frame_0191(8/10, 3->4->5 [5]에서 찾음), frame_0215(9/10, Set(19, 200) [5] 덮어씀), frame_0239(10/10, Set(27) 3->4->5->6, [4]=27)를 직접 열어 확인했다. 잘림이나 겹침이 없고, 캡션은 한 줄에 들어가며, 본문 표 10단계와 일치한다.
- manifest: 10단계 × 24프레임 = 240 렌더 프레임, GIF 10프레임, 24초, 960×540, 196686바이트. plan_sha256=e8c9f137eb08f856bf66aa21692a78b4020968793264ba21c1f69db2b79b3b84, gif_sha256=29c6daee97bd5746605b36022247a3d64c2c29b9d5817c4c169e74745d1798b6. uploaded_url은 발행 단계에서 채우므로 렌더링 당시에는 null이었다. 이후 값은 현재 manifest.json을 따른다.

## 원고

- posts/2026-12-05.md와 .meta.json을 썼고, .html은 tools/render-blog-post.py로 만들었다.
- 본문 C# 코드 블록 3개가 LinearProbingTable.cs, ChainedTable.cs, Smoke/Program.cs와 바이트 단위로 같은지 스크립트로 확인했다.
- 렌더러가 h3와 숫자 목록을 지원하지 않아 '조심할 점 N' h2와 `- 1.` 형식을 썼다.
- 내부 링크: /10(배열). cache/context.md 공개 목록에 있는 URL이다.

## 출처

- cache/sources.md의 2026-12-02 항목(Unity C# 9 컴파일러)은 다시 조사하지 않았다.
- 2026-12-05 새로 확인: Dictionary<TKey,TValue> 문서(O(1)에 가까움, 해시 테이블, 해시 품질 의존, 키 해시 불변), C# 산술 연산자 문서(% 부호는 왼쪽 피연산자를 따름), algs4 LinearProbingHashST.java(삭제 표시 없이 덩어리를 다시 넣음, n >= m/2이면 2배). 세 URL 모두 HTTP 200으로 읽었고 cache/sources.md에 추가했다.
- .NET Dictionary의 내부 충돌 처리 방식과 Unity 런타임(Mono/IL2CPP)의 Dictionary 구현은 확인하지 않았으므로 본문에서 주장하지 않았다.
- 독립 검토(Codex)는 작성 단계에서 실행하지 않았다.

## Codex 검토(REVISE) 반영 — 2026-12-05

검토 파일: reviews/2026-12-05.quality.json (검토 대상 sha256 fc7e0996…). 지적 다섯 건을 아래처럼 반영했다.

- MAJOR(애니메이션 검사 범위): Tests/AnimationPlan.cs에서 `Path(..., 11, 2)` 고정값과 `probes` 인자를 없앴다. 두 `Remove(11)` 직후에 LastProbeCount == 2, [4] 상태(Empty/Deleted), Count, DeletedSlots를 단언한다. 본문의 "하나라도 다르면" 문장은 실제로 검사하는 항목만 나열하는 문장으로 바꿨다.
- MINOR(확장 기준): `Set`은 이제 `FindSlot`으로 먼저 키를 찾고, 이미 있는 키면 재구성 검사 전에 그 자리에서 갱신한다. 새 키일 때만 `(count + deleted + 1) * 4 > Capacity * 3`이면 Rebuild하고, Rebuild는 `(count + 1) * 2 > Capacity`(count + 1 > 기존 칸 수 / 2)이면 두 배로 키운다. `FindSlot`은 빈 칸까지 탐사한 뒤에만 첫 삭제 칸을 고르므로 삭제 칸 처리 규칙은 바뀌지 않았다. 테스트 추가: 칸 8·키 4·삭제 2 상태에서 기존 키 Set(1)은 칸 8·삭제 2 유지, 새 키 Set(7)은 칸 16·삭제 0·Count 5. 무작위 대조 20회 실행마다, 확장 예제에서도 Occupied 칸에 중복 키가 없고 Occupied 칸 수 == Count인지 확인한다. 본문 '조심할 점 3'에 정확한 기준과 예, 기존 키 Set의 재구성 문제와 해결을 적었다.
- MINOR(checked 빌드): 두 테이블의 시작 칸 계산을 `unchecked((uint)key)`로 바꿨다. Check.csproj에 `CheckForOverflowUnderflow=true`를 켜고, 이 설정에서 unchecked 없는 `(uint)(-5)`가 OverflowException을 내는 것과 ChainedTable의 -5/-1/int.MinValue 저장·조회를 단언했다. 기존 LinearProbingTable 음수 키 테스트도 이 설정에서 통과했다. 본문 코드 블록에도 반영했다.
- MINOR(최대값 보고): 본문과 이 기록에서 최대 칸 수 4,096과 최대 탐사 138칸을 각각의 최대값으로 보고하고, 같은 순간의 값이 아님을 밝혔다. 테스트 코드는 바꾸지 않았다(최대 탐사 순간의 칸 수는 여전히 기록하지 않음).
- MINOR(.NET 8 SDK): 콘솔 절에 .NET 8 SDK가 필요하다는 점과, 더 새 SDK로 net8.0을 만들 때 `dotnet --list-runtimes`로 .NET 8 런타임을 확인하라는 안내를 넣었다.

재실행 결과(같은 환경: macOS arm64, .NET SDK 10.0.400):

- Tests: `dotnet run -c Release -- <media/2026-12-05/plan.json>` 통과. 무작위 대조·naive·churn 세 줄과 TRACE 10줄은 이전 test-output.txt와 같다. 단언 수만 1,783,481 → 1,783,512로 늘었다. test-output.txt를 새 출력으로 바꿨다.
- Smoke: `dotnet run -c Release` 출력이 기존 smoke-output.txt와 diff로 동일했다(Smoke/Program.cs는 바꾸지 않음).
- NetStandardCompile: `dotnet build -c Release --no-incremental` 경고 0, 오류 0.
- 본문 C# 코드 블록 3개가 LinearProbingTable.cs, ChainedTable.cs, Smoke/Program.cs와 같은지 .md와 렌더링한 .html 양쪽에서 스크립트로 확인했다.
- 애니메이션 계획: 먼저 임시 파일 examples/2026-12-05/.plan-check.json으로 다시 생성해(비교 후 삭제) sha256을 비교했고, 이어 media/2026-12-05/plan.json에 다시 썼다. 두 경우 모두 e8c9f137eb08f856bf66aa21692a78b4020968793264ba21c1f69db2b79b3b84로 manifest의 plan_sha256과 같았다. 계획이 바뀌지 않았으므로 Unity 재렌더링은 하지 않았고, GIF(29c6daee…)와 manifest는 그대로다.
- posts/2026-12-05.html은 tools/render-blog-post.py로 다시 만들었다.
- 수정 후 원고에 대한 Codex 재검토는 실행하지 않았다. 발행하지 않았다.
