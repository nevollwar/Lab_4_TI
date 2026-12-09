namespace WpEngine.Core.BooleanLogic.Lexer;

/// <summary>
/// Одна лексема булевой формулы (ЛР-4).
/// </summary>
/// <param name="Type">Тип лексемы.</param>
/// <param name="Value">Исходный текст лексемы (для переменных — имя).</param>
/// <param name="Position">Позиция первого символа в исходной строке (0-based).</param>
public record BoolToken(BoolTokenType Type, string Value, int Position)
{
    public override string ToString() => $"[{Type} '{Value}' @{Position}]";
}
