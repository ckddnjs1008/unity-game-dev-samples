# Unity 경로 탐색 최소 힙 예제

글: https://gameblog1008.tistory.com/26

## 실행

.NET 8 SDK가 필요합니다. 이 폴더에서 다음 명령을 실행하세요.

- 기본 실행: `dotnet run --project Smoke/Smoke.csproj -c Release`
- 테스트 실행: `dotnet run --project Tests/Check.csproj -c Release`

`MinHeap.cs`와 `GridPath.cs`는 글의 C# 코드입니다. `UnityRun/Assets/Editor/HeapCheck.cs`는 Unity 배치 확인에 사용한 에디터 검사 코드입니다. 전체 Unity 프로젝트 설정이 아니라 테스트용 에디터 스크립트만 포함합니다. 검증 범위와 제한은 `verification.md`를 확인하세요.
