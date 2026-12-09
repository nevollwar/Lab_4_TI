namespace WpEngine.Core.BooleanLogic.Lexer;

/// <summary>
/// Лексический анализатор булевых формул (ЛР-4).
/// Поддерживаемые операции:
///   ! / not  — отрицание (НЕ)
///   &amp; / and  — конъюнкция (И)
///   | / or   — дизъюнкция (ИЛИ)
///   ^        — сложение по модулю два (XOR)
///   ->       — импликация (следование)
///   =        — эквивалентность
///   ( )      — скобки
///   x1..xN   — переменные (любые идентификаторы, не являющиеся ключевыми словами)
/// </summary>
public sealed class BooleanLexer
{
    private static readonly Dictionary<string, BoolTokenType> Keywords =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["not"] = BoolTokenType.Not,
            ["and"] = BoolTokenType.And,
            ["or"]  = BoolTokenType.Or
        };

    /// <summary>
    /// Разбивает исходную строку формулы на список лексем.
    /// При встрече неизвестного символа выбрасывает <see cref="FormatException"/>
    /// с указанием позиции.
    /// </summary>
    public List<BoolToken> Tokenize(string input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var tokens = new List<BoolToken>();
        int i = 0;

        while (i < input.Length)
        {
            if (char.IsWhiteSpace(input[i])) { i++; continue; }

            int start = i;

            // Идентификаторы и ключевые слова (not / and / or / переменные)
            if (char.IsLetter(input[i]) || input[i] == '_')
            {
                while (i < input.Length && (char.IsLetterOrDigit(input[i]) || input[i] == '_'))
                    i++;

                string word = input[start..i];
                if (Keywords.TryGetValue(word, out BoolTokenType kwType))
                    tokens.Add(new BoolToken(kwType, word, start));
                else
                    tokens.Add(new BoolToken(BoolTokenType.Variable, word, start));
                continue;
            }

            // Двухсимвольный оператор ->
            if (input[i] == '-' && i + 1 < input.Length && input[i + 1] == '>')
            {
                tokens.Add(new BoolToken(BoolTokenType.Implies, "->", start));
                i += 2;
                continue;
            }

            // Однобуквенные операторы и скобки
            BoolTokenType? singleType = input[i] switch
            {
                '!' => BoolTokenType.Not,
                '&' => BoolTokenType.And,
                '|' => BoolTokenType.Or,
                '^' => BoolTokenType.Xor,
                '=' => BoolTokenType.Equiv,
                '(' => BoolTokenType.LParen,
                ')' => BoolTokenType.RParen,
                _   => null
            };

            if (singleType is null)
                throw new FormatException(
                    $"Неизвестный символ '{input[i]}' в позиции {i}.");

            tokens.Add(new BoolToken(singleType.Value, input[i].ToString(), start));
            i++;
        }

        return tokens;
    }
}
