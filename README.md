# Unity 게임 개발 예제 모음

Unity와 C#으로 자료구조·알고리즘·게임 AI를 설명하는 gameblog1008.tistory.com의 재현 자료입니다.
각 예제 폴더에는 본문에서 사용한 C# 코드와 실행 방법이 들어 있습니다. 이 저장소는 완성된 Unity 게임 프로젝트가 아니라, 핵심 로직을 독립적으로 확인하는 학습 자료입니다.

## 예제

| 주제 | 글 | 폴더 | 실행 방법 |
|---|---|---|---|
| 선형 탐사 해시 테이블의 삭제 표시 | [글 21](https://gameblog1008.tistory.com/21) | `examples/unity-linear-probing-2026-12-05` | `dotnet run --project Smoke/Smoke.csproj -c Release` 또는 `dotnet run --project Tests/Check.csproj -c Release` |
| 행동 트리의 재시작과 중단 정리 | [글 24](https://gameblog1008.tistory.com/24) | `examples/unity-behavior-tree-2026-12-08` | `dotnet run --project Smoke/Smoke.csproj -c Release` 또는 `dotnet run --project Tests/Check.csproj -c Release` |
| 다익스트라 경로 탐색용 최소 힙 | [글 26](https://gameblog1008.tistory.com/26) | `examples/unity-min-heap-2026-12-10` | `dotnet run --project Smoke/Smoke.csproj -c Release` 또는 `dotnet run --project Tests/Check.csproj -c Release -- plan.json` |

모든 예제는 .NET 8 SDK가 필요합니다. 각 폴더의 `README.md`와 `verification.md`에서 확인 범위와 한계를 확인하세요. `assets/animations/`에는 공개 글의 단계별 GIF를 보관합니다.

## 저작권 및 이용

이 저장소의 예제 코드에는 MIT License를 적용합니다. GIF와 블로그 글의 문구·이미지는 별도 표시가 없는 한 MIT License 대상이 아닙니다.
