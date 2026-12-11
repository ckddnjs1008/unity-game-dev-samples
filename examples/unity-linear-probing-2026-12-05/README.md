# 선형 탐사 해시 테이블 예제

글: https://gameblog1008.tistory.com/21

## 실행

.NET 8 SDK가 필요합니다. 이 폴더에서 다음 명령을 실행하세요.

- 기본 실행: `dotnet run --project Smoke/Smoke.csproj -c Release`
- 테스트 실행: `dotnet run --project Tests/Check.csproj -c Release`

`LinearProbingTable.cs`는 삭제 표식(tombstone)을 이용하는 선형 탐사 구현입니다. `ChainedTable.cs`는 충돌 처리 대안 비교용입니다. 실행 결과와 검증 범위는 `verification.md`에 있습니다.
