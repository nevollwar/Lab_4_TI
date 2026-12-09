namespace WpEngine.Core.BooleanLogic.Lexer;

/// <summary>
/// Типы лексем булевой формулы (ЛР-4).
/// Префикс Bool отличает от WpEngine.Core.Parsing.TokenType арифметического лексера.
/// </summary>
public enum BoolTokenType
{
    /// <summary>Логическая переменная (x1, x2, a, b, ...).</summary>
    Variable,

    /// <summary>Отрицание: ! или not.</summary>
    Not,

    /// <summary>Конъюнкция: &amp; или and.</summary>
    And,

    /// <summary>Дизъюнкция: | или or.</summary>
    Or,

    /// <summary>Сложение по модулю два: ^.</summary>
    Xor,

    /// <summary>Импликация: ->.</summary>
    Implies,

    /// <summary>Эквивалентность: =.</summary>
    Equiv,

    /// <summary>Открывающая скобка: (.</summary>
    LParen,

    /// <summary>Закрывающая скобка: ).</summary>
    RParen
}
