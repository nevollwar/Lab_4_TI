using WpEngine.Core.BooleanLogic.Lexer;

namespace WpEngine.Core.BooleanLogic.Evaluator;

/// <summary>
/// Вычислитель булевой формулы по RPN-представлению (ЛР-4).
/// Расширенные операции (^, ->, =) вычисляются непосредственно на стеке,
/// без предварительного разворачивания в базис.
/// </summary>
public sealed class FormulaEvaluator
{
    /// <summary>
    /// Вычисляет значение формулы при заданных значениях переменных.
    /// </summary>
    /// <param name="rpnTokens">Токены в обратной польской записи.</param>
    /// <param name="values">Словарь имя→значение для всех переменных формулы.</param>
    /// <returns>Результат вычисления (true / false).</returns>
    /// <exception cref="FormatException">При недостаточном числе операндов.</exception>
    public bool Evaluate(List<BoolToken> rpnTokens, IReadOnlyDictionary<string, bool> values)
    {
        ArgumentNullException.ThrowIfNull(rpnTokens);
        ArgumentNullException.ThrowIfNull(values);

        var stack = new Stack<bool>();

        foreach (var token in rpnTokens)
        {
            switch (token.Type)
            {
                case BoolTokenType.Variable:
                    if (!values.TryGetValue(token.Value, out bool val))
                        throw new KeyNotFoundException(
                            $"Переменная '{token.Value}' не найдена в наборе значений.");
                    stack.Push(val);
                    break;

                case BoolTokenType.Not:
                    stack.Push(!Pop(stack, token));
                    break;

                case BoolTokenType.And:
                {
                    bool b = Pop(stack, token), a = Pop(stack, token);
                    stack.Push(a & b);
                    break;
                }
                case BoolTokenType.Or:
                {
                    bool b = Pop(stack, token), a = Pop(stack, token);
                    stack.Push(a | b);
                    break;
                }
                case BoolTokenType.Xor:
                {
                    bool b = Pop(stack, token), a = Pop(stack, token);
                    stack.Push(a ^ b);
                    break;
                }
                case BoolTokenType.Implies:
                {
                    // a -> b  ≡  !a | b
                    bool b = Pop(stack, token), a = Pop(stack, token);
                    stack.Push(!a | b);
                    break;
                }
                case BoolTokenType.Equiv:
                {
                    // a = b  ≡  a == b
                    bool b = Pop(stack, token), a = Pop(stack, token);
                    stack.Push(a == b);
                    break;
                }
                default:
                    throw new FormatException(
                        $"Неожиданная лексема {token} в RPN-потоке.");
            }
        }

        if (stack.Count != 1)
            throw new FormatException(
                "Неверная формула: после вычисления на стеке осталось не одно значение.");

        return stack.Pop();
    }

    private static bool Pop(Stack<bool> stack, BoolToken context)
    {
        if (stack.Count == 0)
            throw new FormatException(
                $"Недостаточно операндов для оператора '{context.Value}' в позиции {context.Position}.");
        return stack.Pop();
    }
}
