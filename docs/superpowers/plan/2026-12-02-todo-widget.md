# TodoWidget Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 항상 위에 떠 있는 개인용 할 일 위젯(WPF)과 그 데이터·규칙·엑셀 내보내기를 만든다.

**Architecture:** 화면과 무관한 모든 규칙(모델, 날짜, 완료 이동, 분류·탭 조작, 저장, 엑셀)은 `TodoWidget.Core`(net8.0)에 두고 xUnit으로 테스트한다. `TodoWidget.App`(WPF, net8.0-windows)은 MVVM으로 Core를 감싸 화면과 창 동작만 맡는다. "오늘"은 `IClock`으로 주입한다.

**Tech Stack:** .NET 8, C# 12, WPF, System.Text.Json, ClosedXML 0.102, CommunityToolkit.Mvvm 8, xUnit 2, System.Windows.Forms(NotifyIcon).

**Spec:** `docs/superpowers/specs/2026-12-02-todo-widget-design.md`

## Global Constraints

- 모든 프로젝트 .NET 8, C# 기본 버전(12), `<Nullable>enable</Nullable>`, `<ImplicitUsings>enable</ImplicitUsings>`.
- App: `net8.0-windows`, `UseWPF`, `UseWindowsForms`. Core: `net8.0`. Tests: `net8.0`.
- 날짜는 `DateOnly`. 배포는 `dotnet publish -c Release -r win-x64 --self-contained -p:PublishSingleFile=true`.
- 데이터 경로 `%USERPROFILE%\Documents\TodoWidget\todo.json`, 설정 `settings.json`, 백업 `backup\todo-yyyyMMdd.json` 최근 30개.
- 저장 날짜 형식 `yyyy-MM-dd`. 화면 표시는 M/D, 올해가 아니면 YY/M/D.
- 상태는 완료 / 진행 중 / 보류(=나중에) 세 가지. 항목에는 지연·목표일 없음(루틴만 "지연", 스펙 5.9).
- 탭에 숫자 표시 없음. 모든 탭은 같은 종류.
- 페이지 폭 364px 고정, 높이 360~740px 조절. 글꼴 고운바탕만 사용. 색은 스펙 7장 표 그대로.
- 화면 문구는 스펙에 적힌 그대로 쓴다("지난 완료 n개 보기", "아직 항목 없음", "…지웠어요 · 되돌리기", "메모나 아이디어 적기", "＋ 새 분류", "＋ 분류 추가" 등).

## Review Focus

1. **깨지거나 없는 todo.json** — 시작 시 프로그램이 죽지 않고, 최근 백업을 불러오고 알림을 띄워야 한다. → Task 4 `Load_CorruptFile_FallsBackToLatestBackup`.
2. **연말·연초 날짜** — 12/31 완료가 1/1에 지난 완료로 가고, 작년 날짜는 YY/M/D, 주차는 W53/W01을 올바르게. → Task 2 `IsoWeek_YearBoundary`, `Format_OtherYear`.
3. **빈 이름·중복 이름의 분류/탭** — 공백만 있으면 만들지 않고, 같은 이름 분류는 하나만 생긴다. → Task 3 `AddCategory_BlankOrDuplicate_Ignored`.
4. **마지막 탭 삭제, 항목 있는 분류 삭제** — 탭은 최소 1개 남고, 분류 삭제 시 항목을 "분류 없음"으로 옮기거나 함께 지운다. → Task 3 `DeleteTab_LastTab_Refused`, `DeleteCategory_MoveItemsToNone`.
5. **켜 둔 채 자정 넘김** — 다시 그릴 때 어제 완료 항목이 지난 완료로 이동. → Task 3 `VisibleItems_DoneYesterday_MovesToArchive` (시계만 바꿔 재계산).

---

## File Structure

```
TodoWidget.sln
src/TodoWidget.Core/
  TodoWidget.Core.csproj
  Models/TodoData.cs        TodoData, Tab, Item, Note, ItemKind
  Models/AppSettings.cs     창 위치·높이·불투명도·항상 위·자동 실행·백업·단축키
  Models/Palette.cs         색 키 → (Bg, Mid, Ink)
  Time/IClock.cs            IClock, SystemClock, FixedClock(테스트용)
  Time/DateText.cs          날짜 표시, ISO 주차
  Board/BoardRules.cs       보이는 항목, 지난 완료 묶기, 진행 문구, 요청 점
  Board/BoardEditor.cs      항목·분류·탭·메모·루틴 조작
  Board/RoutineRules.cs     오늘 루틴, 지연, 요일 문구 (Task 11)
  Storage/TodoStore.cs      JSON 읽기/쓰기, 원자적 저장, 백업, 복구
  Export/ExcelExporter.cs   5개 시트 엑셀
tests/TodoWidget.Core.Tests/
  TodoWidget.Core.Tests.csproj
  DateTextTests.cs  BoardRulesTests.cs  BoardEditorTests.cs  TodoStoreTests.cs  ExcelExporterTests.cs  RoutineTests.cs
src/TodoWidget.App/
  TodoWidget.App.csproj  app.manifest(PerMonitorV2)
  App.xaml(.cs)  Theme.xaml  Fonts/GowunBatang-Regular.ttf, GowunBatang-Bold.ttf
  ViewModels/MainViewModel.cs  TabViewModel.cs  ItemViewModel.cs  CategoryViewModel.cs  SettingsViewModel.cs
  Views/MainWindow.xaml  TabStrip.xaml  PageView.xaml  ItemRow.xaml  SettingsView.xaml  NewTabView.xaml  ExportDialog.xaml
  Services/TrayService.cs  HotkeyService.cs  AutostartService.cs  WindowPlacement.cs  DayWatcher.cs  SaveScheduler.cs
```

---

### Task 1: 솔루션과 Core 모델

**Files:**
- Create: `TodoWidget.sln`, `src/TodoWidget.Core/TodoWidget.Core.csproj`, `src/TodoWidget.Core/Models/TodoData.cs`, `Models/AppSettings.cs`, `Models/Palette.cs`
- Create: `tests/TodoWidget.Core.Tests/TodoWidget.Core.Tests.csproj`, `tests/TodoWidget.Core.Tests/ModelJsonTests.cs`

**Interfaces:**
- Produces:
  - `enum ItemKind { Normal, Request, Issue }`
  - `class Note { DateOnly Date; string Text; }`
  - `class Item { string Id; string Text; string Category /* "" = 분류 없음 */; ItemKind Kind; bool IsLater; DateOnly AddedDate; DateOnly? DoneDate; List<Note> Notes; }`
  - `class Tab { string Id; string Name; string ColorKey; List<string> Categories; List<Item> Items; }`
  - `class TodoData { int Version = 1; List<Tab> Tabs; static TodoData CreateDefault(); }` — 기본은 탭 1개 "할 일", ColorKey "default", 분류·항목 없음.
  - `class AppSettings { double Left, Top, Height = 540; bool Topmost = true; int OpacityPercent = 95; bool AutoStart = true; bool DailyBackup = true; string ToggleHotkey = "Ctrl+Alt+A"; }`
  - `static class Palette { static PaletteColor Get(string key); static IReadOnlyList<string> Keys; }`, `struct PaletteColor { string Bg, Mid, Ink, Name; }` — 키: peach, lilac, pink, sky, butter, mint, default. 값은 스펙 7장 표.
  - 날짜는 `DateOnly`, JSON에 `yyyy-MM-dd`로 직렬화(System.Text.Json 기본 동작). 열거형은 `JsonStringEnumConverter`.

- [ ] **Step 1: 프로젝트 생성**

`dotnet new sln -n TodoWidget`; Core `classlib` → `net8.0`; Tests `xunit` → `net8.0`, Core 참조.

- [ ] **Step 2: 실패하는 테스트 작성**

```csharp
[Fact] public void RoundTrip_PreservesItemAndNotes() {
  var d = TodoData.CreateDefault();
  d.Tabs[0].Categories.Add("기능 구현");
  d.Tabs[0].Items.Add(new Item { Id="a", Text="4전극법", Category="기능 구현", Kind=ItemKind.Request,
    AddedDate=new DateOnly(2026,11,20), DoneDate=new DateOnly(2026,11,28),
    Notes=new List<Note>{ new Note{ Date=new DateOnly(2026,11,25), Text="메모" } } });
  var json = TodoJson.Serialize(d);
  Assert.Contains("\"2026-11-20\"", json);
  var back = TodoJson.Deserialize(json);
  Assert.Equal("기능 구현", back.Tabs[0].Items[0].Category);
  Assert.Equal(new DateOnly(2026,11,28), back.Tabs[0].Items[0].DoneDate);
  Assert.Equal("메모", back.Tabs[0].Items[0].Notes[0].Text);
}
[Fact] public void CreateDefault_HasSingleTab() {
  var d = TodoData.CreateDefault();
  Assert.Single(d.Tabs); Assert.Equal("할 일", d.Tabs[0].Name); Assert.Equal("default", d.Tabs[0].ColorKey);
}
[Fact] public void Palette_Sky_MatchesSpec() {
  var c = Palette.Get("sky");
  Assert.Equal("#C4ECF7", c.Bg); Assert.Equal("#3AAFD6", c.Mid); Assert.Equal("#1A6F8C", c.Ink);
}
```

- [ ] **Step 3: 실패 확인** — `dotnet test` → 컴파일 오류(TodoData 없음).
- [ ] **Step 4: 모델과 `static class TodoJson { string Serialize(TodoData); TodoData Deserialize(string); }` 구현** (Models/TodoData.cs 안). 리스트는 null이 아니게 초기화.
- [ ] **Step 5: 통과 확인** — `dotnet test` → 3 passed.
- [ ] **Step 6: 커밋** — `git commit -m "feat(core): 모델, 팔레트, JSON 직렬화"`

---

### Task 2: 날짜 표시와 주차

**Files:**
- Create: `src/TodoWidget.Core/Time/IClock.cs`, `Time/DateText.cs`, `tests/.../DateTextTests.cs`

**Interfaces:**
- Produces:
  - `interface IClock { DateOnly Today { get; } }`, `class SystemClock : IClock`, `class FixedClock : IClock { FixedClock(DateOnly today); }`
  - `static class DateText { string Short(DateOnly d, DateOnly today); string ItemDates(Item item, DateOnly today); int IsoWeek(DateOnly d); int IsoWeekYear(DateOnly d); string WeekLabel(DateOnly d); }`

- [ ] **Step 1: 실패하는 테스트**

```csharp
[Fact] public void Short_SameYear() => Assert.Equal("12/1", DateText.Short(new DateOnly(2026,12,1), new DateOnly(2026,12,2)));
[Fact] public void Format_OtherYear() => Assert.Equal("25/12/31", DateText.Short(new DateOnly(2025,12,31), new DateOnly(2026,1,2)));
[Fact] public void ItemDates_Open() { var i = new Item{ AddedDate=new DateOnly(2026,12,1) }; Assert.Equal("12/1 추가", DateText.ItemDates(i, new DateOnly(2026,12,2))); }
[Fact] public void ItemDates_Done() { var i = new Item{ AddedDate=new DateOnly(2026,11,24), DoneDate=new DateOnly(2026,11,28) }; Assert.Equal("11/24 추가, 11/28 완료", DateText.ItemDates(i, new DateOnly(2026,12,2))); }
[Theory]
[InlineData(2026,12,2, 49, 2026)]
[InlineData(2026,12,31, 53, 2026)]
[InlineData(2027,1,1, 53, 2026)]
[InlineData(2027,1,4, 1, 2027)]
public void IsoWeek_YearBoundary(int y,int m,int d,int week,int wy) {
  var dt = new DateOnly(y,m,d); Assert.Equal(week, DateText.IsoWeek(dt)); Assert.Equal(wy, DateText.IsoWeekYear(dt));
}
[Fact] public void WeekLabel() => Assert.Equal("W49", DateText.WeekLabel(new DateOnly(2026,12,2)));
```

- [ ] **Step 2: 실패 확인** — `dotnet test --filter DateTextTests` → 컴파일 오류.
- [ ] **Step 3: 구현** — ISO 주차는 `System.Globalization.ISOWeek.GetWeekOfYear/GetYear`에 `d.ToDateTime(TimeOnly.MinValue)`를 넘겨 사용. 표시 문자열은 위 테스트 그대로.
- [ ] **Step 4: 통과 확인** — 전부 PASS.
- [ ] **Step 5: 커밋** — `feat(core): 날짜 표시와 ISO 주차`

---

### Task 3: 보드 규칙과 편집

**Files:**
- Create: `src/TodoWidget.Core/Board/BoardRules.cs`, `Board/BoardEditor.cs`, `tests/.../BoardRulesTests.cs`, `tests/.../BoardEditorTests.cs`

**Interfaces:**
- Consumes: Task 1 모델, Task 2 `IClock`
- Produces:
  - `class CategoryGroup { string Name /* "" = 분류 없음 */; List<Item> Items; bool IsEmpty; }`
  - `class ArchiveGroup { DateOnly DoneDate; List<Item> Items; }`
  - `static class BoardRules`
    - `List<CategoryGroup> VisibleGroups(Tab tab, DateOnly today)` — 순서는 `tab.Categories` 순, 마지막에 "" 그룹(항목 있을 때만). 미완료 + 오늘 완료만 포함. 이름 있는 분류는 비어도 포함(`IsEmpty=true`).
    - `List<ArchiveGroup> Archive(Tab tab, DateOnly today)` — 오늘 이전 완료, 완료일 내림차순.
    - `string ProgressText(Tab tab)` — 항목 0개면 "", 아니면 "{전체}개 중 {완료}개 완료"(지난 완료 포함).
    - `bool HasOpenRequest(Tab tab)` — 미완료이면서 Kind==Request.
  - `class BoardEditor { BoardEditor(TodoData data, IClock clock, Func<string> newId); }`
    - `Item AddItem(Tab tab, string text, string category, ItemKind kind, bool isLater)` — 공백 text면 null. category가 새 이름이면 `Categories`에 추가.
    - `void ToggleDone(Item item)` — DoneDate null↔Today.
    - `void EditText(Item item, string text)` — 공백이면 무시.
    - `void ToggleLater(Item item)`, `void CycleKind(Item item)` — Normal→Request→Issue→Normal.
    - `Note AddNote(Item item, string text)` — 공백이면 null, Date=Today.
    - `DeletedItem DeleteItem(Tab tab, Item item)`, `void Restore(DeletedItem d)` — `class DeletedItem { Tab Tab; Item Item; int Index; }`, 원래 위치로 복원.
    - `bool AddCategory(Tab tab, string name)` — Trim; 공백·중복이면 false.
    - `bool RenameCategory(Tab tab, string oldName, string newName)` — 항목의 Category도 바꿈. 공백·중복이면 false.
    - `void MoveCategory(Tab tab, string name, int delta)`
    - `void DeleteCategory(Tab tab, string name, bool deleteItems)` — false면 항목 Category를 ""로.
    - `Tab AddTab(string name, string colorKey)` — 공백이면 null.
    - `void RenameTab(Tab tab, string name)`, `void SetTabColor(Tab tab, string key)`, `void MoveTab(int index, int delta)`
    - `bool DeleteTab(Tab tab)` — 탭이 1개뿐이면 false.

- [ ] **Step 1: BoardRules 실패하는 테스트**

```csharp
static readonly DateOnly Today = new DateOnly(2026,12,2);
[Fact] public void VisibleItems_DoneToday_Stays() { /* Done=12/2 항목이 VisibleGroups에 있음 */ }
[Fact] public void VisibleItems_DoneYesterday_MovesToArchive() {
  // Done=12/1 항목: today=12/2 → VisibleGroups에 없음, Archive[0].DoneDate==12/1
  // 같은 데이터로 today=12/1 → VisibleGroups에 있음 (자정 넘김 재계산)
}
[Fact] public void Archive_NewestFirst() { /* 11/19, 11/28 완료 → [11/28, 11/19] */ }
[Fact] public void VisibleGroups_EmptyNamedCategory_Included() { /* Categories=["문서 작업"], 항목 없음 → 1그룹 IsEmpty */ }
[Fact] public void VisibleGroups_Uncategorized_Last() { /* Category="" 항목 → 마지막 그룹 Name=="" */ }
[Fact] public void ProgressText_CountsArchived() { /* 6개 중 2개 완료(1개는 지난 완료) → "6개 중 2개 완료" */ }
[Fact] public void HasOpenRequest_IgnoresDone() { /* Request 완료만 있으면 false */ }
```

(각 테스트는 주석에 적힌 데이터와 Assert를 그대로 코드로 쓴다.)

- [ ] **Step 2: 실패 확인 → 구현 → 통과 확인**
- [ ] **Step 3: BoardEditor 실패하는 테스트**

```csharp
[Fact] public void AddItem_NewCategory_AddsCategory()  // category "테스트" → tab.Categories 끝에 "테스트", AddedDate==Today
[Fact] public void AddItem_Blank_ReturnsNull()
[Fact] public void ToggleDone_SetsAndClearsToday()
[Fact] public void CycleKind_Wraps()                   // Normal→Request→Issue→Normal
[Fact] public void AddNote_StampsToday()
[Fact] public void DeleteItem_ThenRestore_SamePosition()
[Fact] public void AddCategory_BlankOrDuplicate_Ignored() // "  " → false, "기능 구현" 두 번 → 두 번째 false, Count==1
[Fact] public void RenameCategory_UpdatesItems()
[Fact] public void DeleteCategory_MoveItemsToNone()       // deleteItems:false → 항목 Category==""
[Fact] public void DeleteCategory_DeleteItems()           // deleteItems:true → 항목 사라짐
[Fact] public void DeleteTab_LastTab_Refused()
[Fact] public void MoveTab_Swaps()
```

- [ ] **Step 4: 실패 확인 → 구현 → 통과 확인** — `dotnet test` 전부 PASS.
- [ ] **Step 5: 커밋** — `feat(core): 보드 규칙과 편집 연산`

---

### Task 4: 저장소

**Files:**
- Create: `src/TodoWidget.Core/Storage/TodoStore.cs`, `tests/.../TodoStoreTests.cs`

**Interfaces:**
- Consumes: Task 1 `TodoJson`, `AppSettings`; Task 2 `IClock`
- Produces:
  - `class LoadResult { TodoData Data; bool RecoveredFromBackup; string BackupName; }`
  - `class TodoStore { TodoStore(string folder, IClock clock); string DataPath; LoadResult Load(); void Save(TodoData d); void BackupIfNeeded(int keep = 30); AppSettings LoadSettings(); void SaveSettings(AppSettings s); }`
  - 기본 폴더: `Path.Combine(Environment.GetFolderPath(MyDocuments), "TodoWidget")` — App에서 넘김.

- [ ] **Step 1: 실패하는 테스트** (임시 폴더 사용)

```csharp
[Fact] public void Load_Missing_ReturnsDefault()            // RecoveredFromBackup==false, Tabs.Count==1
[Fact] public void Save_ThenLoad_RoundTrips()
[Fact] public void Save_IsAtomic_NoTempLeft()                // Save 후 폴더에 *.tmp 없음
[Fact] public void Load_CorruptFile_FallsBackToLatestBackup()// todo.json="{broken", backup/todo-20261130.json, todo-20261201.json → 1201 내용, RecoveredFromBackup==true, BackupName=="todo-20261201.json"
[Fact] public void Load_CorruptNoBackup_ReturnsDefaultAndKeepsBrokenCopy() // todo.corrupt-20261202.json 생성
[Fact] public void BackupIfNeeded_OncePerDay_Keeps30()       // 31개 있는 상태에서 호출 → 30개, 같은 날 두 번 호출해도 1개만 추가
[Fact] public void Settings_RoundTrip()
```

- [ ] **Step 2: 실패 확인**
- [ ] **Step 3: 구현** — Save: `todo.json.tmp`에 쓰고 `File.Replace`(대상 없으면 `File.Move`). 깨진 파일은 복구 전에 `todo.corrupt-yyyyMMdd.json`으로 복사.
- [ ] **Step 4: 통과 확인 → 커밋** — `feat(core): JSON 저장, 백업, 복구`

---

### Task 5: 엑셀 내보내기

**Files:**
- Create: `src/TodoWidget.Core/Export/ExcelExporter.cs`, `tests/.../ExcelExporterTests.cs`
- Modify: Core csproj에 `ClosedXML 0.102.3`

**Interfaces:**
- Consumes: Task 1~3
- Produces:
  - `enum ExportRange { ThisMonth, Last3Months, All }`
  - `class ExcelExporter { ExcelExporter(IClock clock); void Export(TodoData data, ExportRange range, string path); static string DefaultFileName(DateOnly today) /* "업무현황_261202.xlsx" */; }`

시트·열(스펙 5.8):
- `요약`: 탭 | 진행 중 | 보류 | 이번 주 완료 | 이번 달 완료 | 미처리 요청·이슈
- `진행 중`: 탭 | 분류 | 내용 | 종류 | 상태 | 추가일 | 경과일 | 메모 — 상태 "진행 중"/"보류", 종류 "일반"/"요청"/"이슈", 메모는 `"M/D 내용"`을 줄바꿈으로 연결.
- `완료`: 탭 | 분류 | 내용 | 종류 | 추가일 | 완료일 | 걸린 날 | 메모 — 완료일 내림차순.
- `일정`: A 탭, B 내용, C 상태, D~ 날짜 열. 1행 월("12월"), 2행 일. 칠하기: 완료 `#A8E0B0`, 진행 중 `#9CCBF0`, 보류 `#D5D9DE`. 토·일 열 배경 `#F2F2F2`. 오늘 열 왼쪽 테두리 굵게.
- `주간 기록`: 주 | 탭 | 추가된 일 | 완료된 일 | 메모 — 주는 `WeekLabel`, 최신 주 먼저.
- 기간 필터: 시작 = ThisMonth: 이번 달 1일, Last3Months: 오늘−3개월+1일, All: MinValue. 진행 중 항목은 기간과 무관하게 항상 포함. 완료·주간 기록은 완료일/추가일/메모 날짜가 기간 안인 것만. 일정 시작일 = max(기간 시작, 대상 항목 최소 추가일), 끝 = 오늘.
- 요약 외 시트: 1행(일정은 2행+C열) 고정, 자동 필터.

- [ ] **Step 1: 실패하는 테스트** (ClosedXML로 다시 열어 확인, today=2026-12-02)

```csharp
[Fact] public void Export_CreatesFiveSheetsInOrder()   // 요약, 진행 중, 완료, 일정, 주간 기록
[Fact] public void InProgress_LaterIsBoryu()           // IsLater 항목 상태 셀 == "보류"
[Fact] public void Done_SortedNewestFirstWithDays()    // 완료 2행 완료일 2026-11-28, 걸린 날 == 4 (11/24→11/28)
[Fact] public void Notes_JoinedWithDates()             // 메모 셀 == "11/25 첫 메모\n12/1 둘째 메모"
[Fact] public void Gantt_DoneCellsGreen()              // 항목(11/24~11/28) 행에서 11/24, 11/28 열 배경 #A8E0B0, 11/29 열은 칠하지 않음
[Fact] public void Gantt_OpenRunsToToday()             // 미완료(11/30 추가) 12/2 열 #9CCBF0
[Fact] public void Weekly_GroupsByIsoWeek()            // 11/28 완료 → "W48" 행의 완료된 일에 포함
[Fact] public void Range_ThisMonth_ExcludesOldDone()   // 11월 완료는 완료 시트에 없음, 진행 중은 있음
[Fact] public void DefaultFileName() => Assert.Equal("업무현황_261202.xlsx", ExcelExporter.DefaultFileName(new DateOnly(2026,12,2)));
```

- [ ] **Step 2: 실패 확인 → 구현 → 통과 확인**
- [ ] **Step 3: 커밋** — `feat(core): 엑셀 내보내기 5개 시트`

---

### Task 6: WPF 셸 — 창, 트레이, 저장 연결

**Files:**
- Create: `src/TodoWidget.App/*` (csproj, app.manifest, App.xaml, Theme.xaml, Fonts, Views/MainWindow.xaml, Services/TrayService.cs, WindowPlacement.cs, SaveScheduler.cs, AutostartService.cs)

**Interfaces:**
- Consumes: Task 4 `TodoStore`, Task 1 `AppSettings`, `Palette`
- Produces:
  - ViewModel은 CommunityToolkit.Mvvm의 `ObservableObject`, `[ObservableProperty]`, `[RelayCommand]`를 사용한다(Mvvm 폴더 직접 작성 없음).
  - `class SaveScheduler { SaveScheduler(Action save, TimeSpan delay /* 1초 */); void Request(); void Flush(); }` — DispatcherTimer 기반.
  - `static class WindowPlacement { static void Restore(Window w, AppSettings s); static void Capture(Window w, AppSettings s); }` — 화면 밖이면 주 모니터 작업 영역 안으로.
  - `class AutostartService { bool IsEnabled(); void Set(bool on); }` — `HKCU\...\Run` 값 이름 "TodoWidget".
  - `class TrayService : IDisposable { TrayService(Action toggle, Action exit); }` — 메뉴: 열기/숨기기, 종료.
  - Theme.xaml 리소스 키: `PageFont`(고운바탕), `TextMain #3D3550`, `TextSub #6E747D`, `DottedLine #D9CCE6`, `NoteBg #F8F4FA`, `PageRadius 28`.

- [ ] **Step 1: 프로젝트 생성** — `dotnet new wpf` → `net8.0-windows`, `UseWindowsForms`(NotifyIcon), `CommunityToolkit.Mvvm 8.*`, Core 참조, 고운바탕 TTF를 `Resource`로 포함(Google Fonts OFL).
- [ ] **Step 2: MainWindow** — `WindowStyle=None`, `AllowsTransparency=True`, `Background=Transparent`, `ShowInTaskbar=False`, `ResizeMode=CanResizeWithGrip` 대신 하단 8px 투명 Thumb로 높이만 조절(Min 360, Max 740), 폭 = 페이지 364 + 탭 줄 46. 상단 빈 곳 `DragMove`. `Topmost`·`Opacity`는 AppSettings에 바인딩.
- [ ] **Step 3: 시작 흐름(App.xaml.cs)** — `TodoStore.Load()` → (`AppSettings.DailyBackup`이 켜져 있으면) `BackupIfNeeded()` → MainViewModel 생성(Task 7) → `WindowPlacement.Restore`. 종료 시 `SaveScheduler.Flush`, `Capture`, `SaveSettings`. `RecoveredFromBackup`이면 상단 알림 문구 "저장 파일을 읽지 못해 {BackupName} 백업을 불러왔어요".
- [ ] **Step 4: Windows에서 수동 확인** — 빌드·실행: 테두리 없는 둥근 창이 항상 위에 뜨고, 끌어서 옮기고, 아래 가장자리로 높이 조절, 트레이에서 숨기기/종료, 재실행 시 위치·높이 복원.
- [ ] **Step 5: 커밋** — `feat(app): 위젯 창, 트레이, 저장 연결`

---

### Task 7: 페이지와 탭 줄

**Files:**
- Create: `ViewModels/MainViewModel.cs`, `TabViewModel.cs`, `CategoryViewModel.cs`, `ItemViewModel.cs`, `Views/TabStrip.xaml`, `Views/PageView.xaml`, `Views/ItemRow.xaml`

**Interfaces:**
- Consumes: Task 3 `BoardRules`, `BoardEditor`; Task 6 Mvvm, `SaveScheduler`
- Produces:
  - `MainViewModel { ObservableCollection<TabViewModel> Tabs; TabViewModel CurrentTab; ICommand PrevTab, NextTab, SelectTab, ShowSettings, ShowNewTab; void Refresh(); }` — `Refresh()`는 오늘 날짜로 그룹·지난 완료·진행 문구를 다시 계산(Task 10이 자정에 호출).
  - `TabViewModel { string Name; PaletteColor Color; bool HasOpenRequest; string ProgressText; ObservableCollection<CategoryViewModel> Groups; ObservableCollection<ArchiveGroupViewModel> Archive; string ArchiveToggleText; bool ShowArchive; AddFormViewModel AddForm; }`
  - `ItemViewModel { string Text; string Dates; bool IsDone; bool IsLater; string KindText /* "", "요청", "이슈" */; Brush KindBrush; ICommand ToggleDone; }`
  - 변경 연산 후에는 항상 `SaveScheduler.Request()` + 해당 탭 `Refresh`.

- [ ] **Step 1: 탭 줄** — 세로 캡슐 버튼(이름 세로쓰기, 넘치면 말줄임, ToolTip 전체 이름), 미완료 요청 점, 선택 탭은 폭 38/흰 테두리 2px/진한 그림자, 나머지 34. 탭들이 페이지 높이를 나눠 가짐(UniformGrid 아님: `Grid` 행 `*` + MaxHeight 150). 맨 아래 ＋, 톱니바퀴.
- [ ] **Step 2: 페이지** — 상단(이름 최대 2줄 말줄임, ProgressText, ‹ ›) 고정 / 가운데 ScrollViewer(분류 제목 = 굵은 글씨 + 점선 `#D9CCE6`, "아직 항목 없음", 항목, "＋ 분류 추가", "지난 완료 n개 보기") / 하단 고정 추가 칸(입력 + 분류 ComboBox 끝에 "＋ 새 분류" + 종류 + 나중에 + "추가", "＋ 새 분류" 선택 시 이름 칸).
- [ ] **Step 3: 항목 행** — 체크박스(Mid 색), 내용(완료 시 취소선·회색, 나중에면 회색), 날짜 줄(11px), 오른쪽 종류 글씨(요청 `#B24A17`, 이슈 `#B3261E`)·"나중에" — `TextWrapping`은 내용에만, 오른쪽 표시는 `NoWrap`.
- [ ] **Step 4: Windows에서 수동 확인** — 시안 L과 나란히 놓고 비교: 탭 6개 + 긴 이름("TEER SW 측정 분석 기능 개선 프로젝트")에서 탭이 페이지 밖으로 나가지 않음, 긴 항목 내용에서 "나중에"가 쪼개지지 않음, 항목 30개에서 목록만 스크롤되고 상·하단 고정, 체크→줄 그어짐→PC 날짜를 다음 날로 바꾸고 `Refresh` 시 지난 완료로 이동.
- [ ] **Step 5: 커밋** — `feat(app): 탭 줄, 페이지, 항목 표시와 추가`

---

### Task 8: 편집, 메뉴, 메모, 되돌리기

**Files:**
- Modify: `ItemViewModel.cs`, `Views/ItemRow.xaml`, `PageView.xaml`, `MainViewModel.cs`

**Interfaces:**
- Consumes: Task 3 `EditText`, `ToggleLater`, `CycleKind`, `AddNote`, `DeleteItem`, `Restore`, `RenameCategory`, `MoveCategory`, `DeleteCategory`
- Produces:
  - `ItemViewModel { bool IsEditing; string EditText; ICommand BeginEdit, CommitEdit, CancelEdit, ToggleNotes, AddNote, ToggleLater, CycleKind, Delete; bool NotesOpen; ObservableCollection<NoteViewModel> Notes; string NoteDraft; string LaterMenuText /* "나중에로" | "지금 할 일로" */; string KindMenuText /* "종류: 일반 → 요청" */; }`
  - `MainViewModel { UndoToast Undo; }`, `UndoToast { string Text /* "\"{내용}\" 지웠어요" */; ICommand UndoCommand; bool IsVisible; }` — 5초 뒤 사라짐.

- [ ] **Step 1: 더블클릭 편집** — 내용 TextBlock ↔ TextBox. Enter 저장, Esc 취소, 포커스 잃으면 저장.
- [ ] **Step 2: 항목 ContextMenu** — 고치기 / 메모 남기기 / 나중에로·지금 할 일로 / 종류 바꾸기 / 구분선 / 삭제(빨간 글씨). 둥근 흰 스타일.
- [ ] **Step 3: 메모** — 메모 아이콘 버튼(메모 있으면 Ink 색 + 개수), 펼치면 `#F8F4FA` 둥근 상자에 "M/D 내용" 목록 + 입력("메모나 아이디어 적기") + "남기기", Enter로도 추가.
- [ ] **Step 4: 삭제 되돌리기** — 하단 고정 영역 위 둥근 토스트, "되돌리기" 누르면 `Restore`.
- [ ] **Step 5: 분류 ContextMenu** — 이름 바꾸기 / 위로 / 아래로 / 삭제. 항목이 있으면 "항목을 '분류 없음'으로 옮길까요, 함께 지울까요?" (옮기기 / 함께 지우기 / 취소).
- [ ] **Step 6: Windows에서 수동 확인** — 각 동작 후 앱을 다시 켜도 유지되는지(저장 확인).
- [ ] **Step 7: 커밋** — `feat(app): 편집, 메뉴, 메모, 삭제 되돌리기`

---

### Task 9: 새 탭, 설정, 엑셀 내보내기 화면

**Files:**
- Create: `ViewModels/SettingsViewModel.cs`, `Views/SettingsView.xaml`, `Views/NewTabView.xaml`, `Views/ExportDialog.xaml`

**Interfaces:**
- Consumes: Task 3 탭 연산, Task 5 `ExcelExporter`, Task 6 `AutostartService`, `AppSettings`
- Produces: `SettingsViewModel { bool Topmost; int OpacityPercent; bool AutoStart; bool DailyBackup; string ToggleHotkey; ObservableCollection<TabRowViewModel> TabRows; ICommand OpenFolder, Export; }`

- [ ] **Step 1: 새 탭 화면** — 페이지 자리에 표시: "새 탭", 이름, 색 6개 원형 선택, "만들기"(Enter)/"취소". 만들면 그 탭으로 이동.
- [ ] **Step 2: 설정 화면** — 스펙 5.7 순서(창 / 단축키 / 탭 관리 / 데이터 / 캐릭터). 불투명도 슬라이더 40~100 step 5 즉시 반영. 탭 관리: 색 원 클릭 시 다음 색, 이름 TextBox, ▲▼, 휴지통 → "\"{이름}\" 탭과 안의 항목 {n}개를 지울까요?" 확인. 탭 1개면 휴지통 비활성. 맨 아래는 버전 관리(현재 버전, 내려받기 git 주소, 오픈소스 라이선스 폴더 열기). 캐릭터 구역은 두지 않는다.
- [ ] **Step 3: 엑셀 내보내기** — "엑셀로 내보내기" → 기간(이번 달 / 최근 3개월(기본) / 전체) → SaveFileDialog 기본 이름 `ExcelExporter.DefaultFileName(today)` → 완료 후 "폴더 열기 / 파일 열기 / 닫기". 실패(파일이 열려 있음 등)면 "파일을 저장하지 못했어요. 엑셀에서 같은 파일이 열려 있는지 확인해 주세요."
- [ ] **Step 4: Windows에서 수동 확인** — 내보낸 파일을 엑셀에서 열어 5개 시트, 간트 색, 고정 행, 필터 확인.
- [ ] **Step 5: 커밋** — `feat(app): 새 탭, 설정, 엑셀 내보내기`

---

### Task 10: 단축키, 날짜 넘김, 첫 실행

**Files:**
- Create: `Services/HotkeyService.cs`, `Services/DayWatcher.cs`
- Modify: `App.xaml.cs`, `MainViewModel.cs`, `PageView.xaml`

**Interfaces:**
- Consumes: Task 7 `MainViewModel.Refresh()`
- Produces:
  - `class HotkeyService : IDisposable { bool Register(Window w, string gesture /* "Ctrl+Alt+A" */, Action onPressed); }` — `RegisterHotKey`; 실패 시 false → 설정에 "사용 중" 표시.
  - `class DayWatcher : IDisposable { DayWatcher(IClock clock, Action onDayChanged); }` — 1분 DispatcherTimer로 날짜 변화 감지 + `SystemEvents.PowerModeChanged`(Resume)에서 즉시 확인.

- [ ] **Step 1: 전역 단축키** — 보이기/숨기기 토글. Ctrl+←/→는 창 `InputBindings`, 탭 줄 위 마우스 휠로 이전/다음.
- [ ] **Step 2: DayWatcher 연결** — 날짜 바뀌면 `MainViewModel.Refresh()`.
- [ ] **Step 3: 첫 실행 안내** — 데이터에 항목이 하나도 없으면 목록 자리에 "아래 칸에 첫 할 일을 적어 보세요".
- [ ] **Step 4: Windows에서 수동 확인** — 다른 창 사용 중 Ctrl+Alt+A 토글, 23:59에 켜 두고 자정 넘긴 뒤 어제 완료 항목이 지난 완료로 이동, 데이터 폴더 지우고 실행 시 안내 문구.
- [ ] **Step 5: 커밋** — `feat(app): 전역 단축키, 자정 갱신, 첫 실행 안내`

---

### Task 11: 루틴 규칙 (Core)

스펙 5.9. 루틴은 탭과 따로 있다. `Routines` 필드 추가는 기본값(빈 목록)으로 충분하므로 `TodoMigrations` 단계는 추가하지 않는다.

**Files:**
- Modify: `src/TodoWidget.Core/Models/TodoData.cs`, `Board/BoardEditor.cs`, `tests/.../CompatibilityTests.cs`
- Create: `src/TodoWidget.Core/Board/RoutineRules.cs`, `tests/.../RoutineTests.cs`

**Interfaces:**
- Produces:
  - `class RoutineCheck { DateOnly DueDate /* 해야 했던 날 */; DateOnly DoneDate /* 체크한 날 */; }`
  - `class Routine { string Id; string Text; List<DayOfWeek> Days /* 7개 = 매일 */; DateOnly AddedDate; List<RoutineCheck> Checks; }`
  - `TodoData.Routines: List<Routine>` (기본 빈 목록)
  - `class RoutineEntry { Routine Routine; DateOnly DueDate; bool IsLate; bool IsDone; string DaysText; string LateText /* "12/7 못 함", 아니면 "" */; }`
  - `static class RoutineRules`
    - `bool IsDue(Routine r, DateOnly d)` — `d >= AddedDate` 이고 `Days`에 d의 요일이 있음.
    - `List<RoutineEntry> Today(TodoData data, DateOnly today)` — 지연 줄 먼저, 그다음 오늘 줄. 각각 `Routines` 순서.
      - 오늘 줄: `IsDue(r, today)`. `IsDone` = `DueDate==today`인 체크가 있음.
      - 지연 줄: `!IsDue(r, today)` 이고, `AddedDate` 이후 오늘 전의 마지막 해야 했던 날 p가 있음. p에 대한 체크가 없거나, 체크의 `DoneDate == today`면 보인다(`IsDone`은 체크 유무). p 체크의 `DoneDate < today`면 안 보인다.
    - `string HeaderText(List<RoutineEntry> e)` — 남은 개수 n>0이면 "오늘 루틴 · n개 남음", 0이면 "오늘 루틴 · 다 했어요". `StripText`는 "루틴 · n개 남음".
    - `string DaysText(IEnumerable<DayOfWeek> days)` — 7개면 "매일", 아니면 월요일부터 "매주 월 수 금".
  - `BoardEditor`
    - `Routine? AddRoutine(string text, IEnumerable<DayOfWeek> days)` — 공백 text 또는 요일 0개면 null. `AddedDate = Today`, 요일 중복 제거.
    - `bool EditRoutine(Routine r, string text, IEnumerable<DayOfWeek> days)` — 같은 검증.
    - `void ToggleRoutine(RoutineEntry e)` — `DueDate` 체크가 있으면 지우고, 없으면 `{DueDate=e.DueDate, DoneDate=Today}` 추가.
    - `DeletedRoutine DeleteRoutine(Routine r)`, `void Restore(DeletedRoutine d)` — 원래 위치로.

- [ ] **Step 1: 실패하는 테스트** (`RoutineTests.cs`, 12/7 월, 12/8 화, 12/14 월)

```csharp
[Fact] public void Today_DueOnMonday_ShowsOnMondayOnly()      // 매주 월: 12/7 오늘 줄, 12/9(수) 지연 줄(미체크)이라 오늘 줄 아님
[Fact] public void Late_MissedMonday_ShowsUntilNextMonday()   // 12/7 미체크 → 12/8~12/13 IsLate, LateText "12/7 못 함"; 12/14 IsLate 아님, DueDate 12/14
[Fact] public void Late_Daily_NeverLate()                     // 매일, 12/7 미체크 → 12/8 IsLate 아님, DueDate 12/8
[Fact] public void Late_CheckedToday_StaysDoneThenGone()      // 12/9에 지연 줄 체크 → 12/9 IsDone 보임, 12/10 안 보임
[Fact] public void Done_StaysTodayGoneNextDay()               // 12/7 체크 → 12/7 IsDone 보임, 12/8 안 보임
[Fact] public void NotLate_BeforeAdded()                      // 12/8(화) 추가한 월 루틴 → 12/9 지연 없음
[Fact] public void Order_LateFirst()                          // 지연 줄이 오늘 줄보다 앞
[Fact] public void HeaderText_CountsRemaining()               // 2개 중 1 체크 → "오늘 루틴 · 1개 남음", 모두 → "오늘 루틴 · 다 했어요"
[Fact] public void DaysText_AllSeven_IsDaily()                // 7개 → "매일", {금,월,수} → "매주 월 수 금"
[Fact] public void AddRoutine_BlankOrNoDays_ReturnsNull()
[Fact] public void ToggleRoutine_UncheckRemovesCheck()
[Fact] public void DeleteRoutine_ThenRestore_SamePosition()
```

`CompatibilityTests`: `V1File_Loads`에 `Assert.Empty(data.Routines)` 추가(옛 파일은 루틴 없음). `ModelJsonTests`에 루틴 왕복 1개.

- [ ] **Step 2: 실패 확인 → 구현 → 통과 확인** — `dotnet test` 전부 PASS.
- [ ] **Step 3: 커밋** — `feat(core): 루틴 규칙과 지연` (스펙·계획·`CLAUDE.md`·`docs/design/routine-card.html` 변경을 같은 커밋에 넣는다)

---

### Task 12: 루틴 카드 (App)

시안: `docs/design/routine-card.html`. 색·글꼴은 스펙 7장.

**Files:**
- Create: `ViewModels/RoutineCardViewModel.cs`, `Views/RoutineCard.xaml`
- Modify: `Views/MainWindow.xaml`, `ViewModels/MainViewModel.cs`, `App.xaml.cs`

**Interfaces:**
- Consumes: Task 11 `RoutineRules`, `BoardEditor` 루틴 연산; Task 6 `SaveScheduler`
- Produces:
  - `RoutineCardViewModel { ObservableCollection<RoutineRowViewModel> Rows; string HeaderText; string StripText; bool IsVisible /* Rows 있음 */; bool IsCollapsed; bool AddOpen; string Draft; bool[] DayPicks /* 월~일 */; string DayPicksText; ICommand Collapse, Expand, OpenAdd, SaveAdd, CancelAdd; void Refresh(); }`
  - `RoutineRowViewModel { string Text; string SubText /* "매주 월" 또는 "매주 월 · 12/7 못 함" */; bool IsLate; bool IsDone; ICommand Toggle, Edit, Delete; }`
  - `MainViewModel.Refresh()`가 `RoutineCard.Refresh()`도 부르고, 날짜가 바뀌면 `IsCollapsed=false`. 접힘 상태는 저장하지 않는다(다시 켜면 펼침).

- [ ] **Step 1: 배치** — 페이지 위에 페이지 폭(364) 카드, 그 오른쪽 탭 줄 열에 세로 "루틴" 탭(흰 바탕, 굵게). 카드가 보이면 페이지 높이는 그만큼 줄인다(창 전체 높이는 그대로, 넘치면 목록만 스크롤). 탭을 넘겨도 카드는 그대로.
- [ ] **Step 2: 카드 내용** — 제목 줄 `HeaderText` + 맨 오른쪽 "＋ 추가". 줄 = 체크박스, 내용, 아래 11px `SubText`, 지연이면 오른쪽 "지연"(바탕 #FFD6C4, 글씨 #9A4A26). 체크된 줄은 취소선·회색.
- [ ] **Step 3: 접기** — "루틴" 탭 누르면 카드와 탭이 사라지고 페이지 폭 얇은 줄 `StripText` + "펼치기 ▾". 줄을 누르면 펼침.
- [ ] **Step 4: 추가 칸** — 카드 안 #F8F4FA 둥근 상자: 입력("루틴 내용 적기"), 월~일 원형 토글, 요약("매주 월 수 금 · 다 고르면 매일"), "취소"/"저장". 요일 0개거나 내용이 비면 "저장" 비활성. Enter = 저장, Esc = 취소.
- [ ] **Step 5: Windows에서 수동 확인** — 시안과 비교. PC 날짜를 월요일 → 화요일로 바꿔 지연 줄이 맨 위에 뜨는지, 다음 월요일에 지연 없이 뜨는지. 전부 체크해도 그날은 카드가 남고 다음 날 사라지는지. 루틴이 없는 날은 카드·루틴 탭이 없는지.
- [ ] **Step 6: 커밋** — `feat(app): 루틴 카드, 접기, 추가`

---

### Task 13: 루틴 고치기·삭제와 목록

**Files:**
- Modify: `Views/RoutineCard.xaml`, `ViewModels/RoutineCardViewModel.cs`, `ViewModels/MainViewModel.cs`; Create: `Views/RoutineForm.xaml`(추가·고치기 공용 입력 칸)

**Interfaces:**
- Consumes: Task 11 `EditRoutine`, `DeleteRoutine`, `Restore`; Task 8 `UndoToast`
- Produces: `RoutineCardViewModel.ListRows: ObservableCollection<RoutineListRowViewModel>` (`Text`, `DaysText`, `Edit`, `Delete`), `ListOpen`, `ShowEmpty`, `ToggleList` 명령.

- [ ] **Step 1: 카드 줄 ContextMenu** — 고치기 / 구분선 / 삭제(빨간 글씨). 고치기는 추가 칸과 같은 입력 칸을 그 줄 자리에 펼친다(내용·요일 채워진 상태).
- [ ] **Step 2: 삭제 되돌리기** — 확인창 없이 지우고 `UndoToast`로 5초 "\"{내용}\" 지웠어요 · 되돌리기".
- [ ] **Step 3: 카드의 "목록"** — 제목 줄 "＋ 추가" 왼쪽. 누르면 모든 루틴 목록(내용, `DaysText`), 줄마다 고치기·휴지통. 루틴이 없으면 "아직 루틴 없음". 오늘 루틴이 없는 날은 얇은 줄 "루틴 · 오늘은 없어요   목록  ＋ 추가"로 남는다(설정에는 루틴 관리 없음, 2026-12-03 변경).
- [ ] **Step 4: Windows에서 수동 확인** — 오늘 해당하지 않는 루틴을 카드의 목록에서 고치고 지우기, 다시 켜도 유지. 루틴이 없는 날 얇은 줄에서 추가·목록이 열리고 닫히는지.
- [ ] **Step 5: 커밋** — `feat(app): 루틴 고치기·삭제와 설정의 루틴 관리`, `feat(app): 루틴 목록을 카드로 옮김`

---

## 실행 환경 메모

- Core와 테스트(Task 1~5)는 Linux의 `dotnet` SDK에서 빌드·테스트할 수 있다.
- WPF 앱(Task 6~10)은 Windows + .NET 8 SDK(또는 Visual Studio 2022)에서 빌드하고, 각 Task의 "수동 확인"은 사용자 PC에서 한다.
