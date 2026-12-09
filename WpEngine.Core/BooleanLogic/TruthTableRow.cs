namespace WpEngine.Core.BooleanLogic.TruthTable;

/// <summary>
/// Одна строка таблицы истинности (ЛР-4).
/// </summary>
/// <param name="RowIndex">Порядковый номер строки (0-based).</param>
/// <param name="Variables">Упорядоченный список имён переменных.</param>
/// <param name="Values">Значения переменных в этой строке.</param>
/// <param name="Result">Значение функции на данном наборе.</param>
public record TruthTableRow(
    int RowIndex,
    IReadOnlyList<string> Variables,
    IReadOnlyList<bool> Values,
    bool Result
)
{
    /// <summary>Словарь «имя переменной → значение» для данной строки.</summary>
    public IReadOnlyDictionary<string, bool> ToDictionary()
    {
        var dict = new Dictionary<string, bool>(Variables.Count);
        for (int i = 0; i < Variables.Count; i++)
            dict[Variables[i]] = Values[i];
        return dict;
    }

    public override string ToString()
    {
        string vars = string.Join(" ", Values.Select(v => v ? "1" : "0"));
        return $"{RowIndex,3}: {vars} | {(Result ? "1" : "0")}";
    }
}
