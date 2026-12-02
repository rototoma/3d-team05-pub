# 에이전트 작업 지침

## C# 작업 완료 전 필수 검사

- `Assets/02.Scripts/`의 C#을 추가·수정하기 전에 `.editorconfig`와 `.husky/pre-commit`을 읽고 팀 규칙을 따른다.
- 여러 줄 `if`에는 중괄호를 사용한다(`IDE0011`, `csharp_prefer_braces = when_multiline`). 조건이 여러 줄이거나 본문이 다른 제어문인 경우도 포함한다. 한 줄 조기 반환은 현재 팀 규칙대로 허용한다.
- C# 수정 후 완료를 보고하기 전에 저장소 루트에서 실제 pre-commit 검사를 실행하고 종료 코드 0을 확인한다. Git Bash에서는 `bash .husky/pre-commit`으로 커밋 없이 실행할 수 있다.
- 현재 hook의 검사 명령은 다음과 같다. hook이 변경되면 hook의 최신 명령을 기준으로 한다.

  ```powershell
  dotnet format "3d-team05.sln" --verify-no-changes --severity warn --include Assets/02.Scripts/
  ```

  `.sln`이 없으면 hook과 동일하게 `.slnx`를 사용한다. 둘 다 없으면 Unity의 C# 프로젝트 생성 기능으로 생성한다. 생성 파일을 수동으로 편집하거나 저장소에 추가하지 않는다.

- Unity 컴파일 성공이나 `git diff --check`만으로 위 검사를 대신하지 않는다. 검사를 통과한 뒤 C#을 다시 수정했다면 재검사한다.
- 실패하면 자신이 작성·수정한 범위의 위반을 고치고 다시 실행한다. 다른 팀원의 코드까지 일괄 포맷하지 않는다. 환경 문제나 기존 코드 때문에 통과하지 못하면 원인과 미검증 범위를 명시한다.
- 통과를 위해 hook을 끄거나(`HUSKY=0`, `--no-verify`) `.editorconfig`의 경고 수준을 낮추지 않는다.
- 사용자 요청 없이 스테이징·커밋·푸시하지 않는다. 기존 스테이징 상태와 사용자 변경은 보존한다. 검사 대상은 작업 트리이므로 실제 커밋에는 수정된 최신 파일이 포함되어야 한다.
