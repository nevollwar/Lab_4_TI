using WpEngine.Core.BooleanLogic.Lexer;

namespace WpEngine.Core.BooleanLogic.Parser;

/// <summary>
/// Преобразует поток лексем булевой формулы в обратную польскую запись (ЛР-4).
/// Алгоритм сортировочной станции Дейкстры.
///
/// Приоритеты (чем больше, тем сильнее связывает):
///   = (эквивалентность)   — 1  (левоассоциативна)
///   -> (импликация)       — 2  (правоассоциативна)
///   | (дизъюнкция)        — 3  (левоассоциативна)
///   ^ (XOR)               — 4  (левоассоциативна)
///   &amp; (конъюнкция)         — 5  (левоассоциативна)
///   ! (отрицание)         — 6  (правоассоциативный унарный префикс)
/// </summary>
public sealed class RpnParser
{
    /// <summary>
    /// Возвращает список лексем в постфиксном порядке.
    /// </summary>
    /// <exception cref="FormatException">При несбалансированных скобках или неверной формуле.</exception>
    public List<BoolToken> ToRpn(List<BoolToken> tokens)
    {
        ArgumentNullException.ThrowIfNull(tokens);

        var output  = new List<BoolToken>();
        var opStack = new Stack<BoolToken>();

        foreach (var token in tokens)
        {
            switch (token.Type)
            {
                case BoolTokenType.Variable:
                    output.Add(token);
                    break;

                case BoolTokenType.Not:
                    opStack.Push(token);
                    break;

                case BoolTokenType.And:
                case BoolTokenType.Or:
                case BoolTokenType.Xor:
                case BoolTokenType.Implies:
                case BoolTokenType.Equiv:
                    PopByPriority(token, opStack, output);
                    opStack.Push(token);
                    break;

                case BoolTokenType.LParen:
                    opStack.Push(token);
                    break;

                case BoolTokenType.RParen:
                    PopUntilLParen(opStack, output, token.Position);
                    break;

                default:
                    throw new FormatException(
                        $"Неожиданная лексема {token} в позиции {token.Position}.");
            }
        }

        while (opStack.Count > 0)
        {
            var top = opStack.Pop();
            if (top.Type == BoolTokenType.LParen)
                throw new FormatException("Несбалансированная открывающая скобка '('.");
            output.Add(top);
        }

        return output;
    }

    private static void PopByPriority(BoolToken incoming, Stack<BoolToken> opStack, List<BoolToken> output)
    {
        while (opStack.Count > 0)
        {
            var top = opStack.Peek();
            if (top.Type == BoolTokenType.LParen) break;

            int inPrio  = Priority(incoming.Type);
            int topPrio = Priority(top.Type);
            bool leftAssoc = IsLeftAssociative(incoming.Type);

            if (topPrio > inPrio || (topPrio == inPrio && leftAssoc))
                output.Add(opStack.Pop());
            else
                break;
        }
    }

    private static void PopUntilLParen(Stack<BoolToken> opStack, List<BoolToken> output, int position)
    {
        while (opStack.Count > 0 && opStack.Peek().Type != BoolTokenType.LParen)
            output.Add(opStack.Pop());

        if (opStack.Count == 0)
            throw new FormatException(
                $"Несбалансированная закрывающая скобка ')' в позиции {position}.");

        opStack.Pop(); // убираем '('
    }

    private static int Priority(BoolTokenType t) => t switch
    {
        BoolTokenType.Not     => 6,
        BoolTokenType.And     => 5,
        BoolTokenType.Xor     => 4,
        BoolTokenType.Or      => 3,
        BoolTokenType.Implies => 2,
        BoolTokenType.Equiv   => 1,
        _                     => 0
    };

    private static bool IsLeftAssociative(BoolTokenType t) => t switch
    {
        BoolTokenType.Implies => false,
        BoolTokenType.Not     => false,
        _                     => true
    };
}
