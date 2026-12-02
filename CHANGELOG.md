# 변경 내역

[Keep a Changelog](https://keepachangelog.com/ko/1.1.0/) 형식을 따르고, 각 버전은 [Releases](https://github.com/sanmaru11/TodoWidget/releases)에 올라간 것과 같습니다.

## [1.0.3] - 2026-12-02

### 수정
- 선택한 탭 아래에 네모난 회색 띠가 보이던 문제를 고쳤습니다(탭 그림자가 칸 경계에서 잘리던 것이 원인).
- 탭이 많을 때(8개 정도) 이름이 "⋮"만 보여 구분할 수 없던 문제를 개선했습니다. 탭 안쪽 여백을 줄이고, 줄임 표시가 안 들어가면 첫 글자를 보여 줍니다.

## [1.0.2] - 2026-12-02

### 변경
- 설정 화면의 "내려받기 (git)"가 최신 릴리스 페이지로 바로 연결됩니다.

## [1.0.1] - 2026-12-02

### 추가
- 업데이트 후에도 옛 데이터를 읽을 수 있도록 저장 형식에 버전을 기록합니다. 형식이 바뀌면 옛 파일을 순서대로 변환하고, 변환 전 원본은 `todo.before-v{n}.json`으로 보관합니다.
- 더 새로운 버전이 저장한 파일을 열면 안내를 띄우고, 원본을 `todo.from-v{n}.json`으로 보관합니다.

## [1.0.0] - 2026-12-02

첫 릴리스입니다.

### 추가
- 탭별 할 일 목록, 분류, 완료 / 진행 중 / 나중에 상태, 항목별 메모
- 완료한 항목은 다음 날부터 "지난 완료"로 접힘, 삭제 되돌리기
- 항상 위에 떠 있는 창, 트레이 아이콘, 위치·높이 기억, 불투명도 조절
- 단축키: `Ctrl + Alt + A` 보이기/숨기기, `Ctrl + ← / →` 이전/다음 탭
- 설정: 탭 이름·색·순서 관리, Windows 시작 시 자동 실행, 매일 자동 백업(최근 30개)
- 엑셀 내보내기(이번 달 / 최근 3개월 / 전체)
- 저장 파일이 깨지면 가장 최근 백업에서 자동 복구

[1.0.3]: https://github.com/sanmaru11/TodoWidget/releases/tag/v1.0.3
[1.0.2]: https://github.com/sanmaru11/TodoWidget/releases/tag/v1.0.2
[1.0.1]: https://github.com/sanmaru11/TodoWidget/releases/tag/v1.0.1
[1.0.0]: https://github.com/sanmaru11/TodoWidget/releases/tag/v1.0.0
