# TodoWidget (할 일 위젯)

개인용 Windows 할 일 위젯. 항상 위에 떠 있는 WPF 앱.

## 문서
- 설계: `docs/superpowers/specs/2026-12-02-todo-widget-design.md`
- 구현 계획: `docs/superpowers/plan/2026-12-02-todo-widget.md` — Task 1부터 순서대로 진행
- 화면 시안: `docs/design/L-mongle.dc.html` (L. 몽글몽글). 색상, 글꼴, 크기, 둥근 모서리, 배치는 이 파일 값을 따른다. 캔버스 전용 형식이라 브라우저로는 열리지 않으니 코드로 읽어서 참고한다.

## 규칙
- C# 7.3 문법만 사용한다. switch 식, 새 패턴 매칭(속성/튜플/관계 패턴), using 선언, nullable 참조 형식, 기본 인터페이스 메서드, `??=`, 인덱스/범위(`^1`, `..`) 등 C# 8.0 이상 기능은 쓰지 않는다. 모든 csproj에 `<LangVersion>7.3</LangVersion>`.
- App은 .NET Framework 4.8 WPF, Core는 netstandard2.0, 테스트는 net8.0 xUnit.
- 화면에 나오는 한국어 문구는 설계 문서에 적힌 그대로 쓴다.
- 상태는 완료 / 진행 중 / 보류(=나중에) 세 가지뿐이다. 항목에는 지연·목표일을 만들지 않는다. 예외로 **루틴**은 요일이 마감이라 "지연"이 있다(설계 문서 5.9).
- 탭에는 숫자를 표시하지 않는다. 모든 탭은 같은 종류다.
- 규칙 로직(날짜, 완료 이동, 분류·탭 조작, 저장, 엑셀)은 Core에 두고 테스트를 먼저 쓴다. "오늘"은 `IClock`으로 주입한다.

## 데이터 호환 (업데이트해도 옛 데이터를 읽어야 한다)
- 필드를 추가할 때는 기본값을 둔다(없는 필드는 기본값, 모르는 필드는 무시되므로 단계가 필요 없다).
- 필드 삭제·이름 변경·의미 변경 등 구조를 바꾸면 `TodoMigrations.Steps` 끝에 "이전 → 다음" 변환을 추가하고 `CompatibilityTests`의 `V1File`로 옛 파일이 계속 읽히는지 확인한다. 기존 단계는 고치지 않는다.
- 변환 전 원본은 `todo.before-v{n}.json`, 더 새 버전이 만든 파일은 `todo.from-v{n}.json`으로 자동 보관된다.

## 버전 관리
- 아직 git 저장소가 아니다(`git init` 전). 저장소를 만들면 아래 규칙을 따른다.
- 커밋은 Task 하나(또는 그 안의 의미 있는 단위)마다 한다. 계획 문서의 각 Task 마지막 "커밋" 단계가 기준이다.
- 커밋 메시지는 한국어, `type(scope): 내용` 형식. type은 feat / fix / refactor / test / docs / chore, scope는 core / app / docs 등. 예: `feat(core): 보드 규칙과 편집 연산`
- 테스트가 모두 통과한 상태에서만 커밋한다(`dotnet test`).
- `.gitignore`에 `bin/`, `obj/`, `.vs/`, 배포 산출물을 넣는다. 사용자 데이터(`문서\TodoWidget\`)는 저장소 밖에 있으므로 올라가지 않는다.
- 글꼴 파일(`src/TodoWidget.App/Fonts/*.ttf`, 합계 약 16MB)은 저장소에 포함한다(OFL 라이선스, 빌드에 필요).
- 릴리스를 올릴 때는 `<Version>`을 올리고 `CHANGELOG.md`에 같은 내용을 먼저 적은 뒤 커밋·태그한다. 릴리스 노트(GitHub)와 내용이 같아야 한다.
- 설계·계획 문서를 바꾸면 같은 커밋에 코드와 함께 넣어 서로 어긋나지 않게 한다.
