# Unity 행동 트리 재시작 예제

글: https://gameblog1008.tistory.com/24

## 실행

.NET 8 SDK가 필요합니다. 이 폴더에서 다음 명령을 실행하세요.

- 기본 실행: `dotnet run --project Smoke/Smoke.csproj -c Release`
- 테스트 실행: `dotnet run --project Tests/Check.csproj -c Release`
- 중단 처리가 빠진 비교 구현: `dotnet run --project NoAbort/NoAbort.csproj -c Release`
- 테스트에서 애니메이션 단계 기록도 만들려면 테스트 명령 마지막에 저장할 파일 경로를 추가하세요.

`BehaviorTree.cs`와 `GuardTree.cs`는 Unity 의존성 없이 실행하는 규칙 코드입니다. 실제 씬·Animator·NavMesh 연결 샘플은 포함하지 않습니다. 검증 범위는 `verification.md`를 확인하세요.
