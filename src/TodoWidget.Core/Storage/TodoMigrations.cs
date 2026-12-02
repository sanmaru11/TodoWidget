namespace TodoWidget.Core;

/// <summary>
/// 옛 형식의 데이터를 현재 형식으로 올린다.
/// 규칙: 저장 형식을 바꾸는 릴리스는 Steps 끝에 "이전 버전 → 다음 버전" 변환을 하나 추가한다(기존 단계는 고치지 않는다).
/// Steps[i]는 버전 i+1 → i+2 변환이다. 필드만 추가되는 변경은 단계가 필요 없다(없는 필드는 기본값, 모르는 필드는 무시).
/// </summary>
public static class TodoMigrations
{
    public static readonly IReadOnlyList<Action<TodoData>> Steps = new List<Action<TodoData>>();

    public static int CurrentVersion => Steps.Count + 1;

    public static void Apply(TodoData data, IReadOnlyList<Action<TodoData>> steps)
    {
        for (var v = Math.Max(1, data.Version); v <= steps.Count; v++) steps[v - 1](data);
        data.Version = steps.Count + 1;
    }
}
