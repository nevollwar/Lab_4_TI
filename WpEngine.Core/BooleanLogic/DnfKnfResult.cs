namespace WpEngine.Core.BooleanLogic.DnfKnf;

/// <summary>
/// Результат построения ДНФ и КНФ по таблице истинности (ЛР-4).
/// </summary>
/// <param name="Dnf">Совершенная ДНФ в базисе {!, &amp;, |}.</param>
/// <param name="Knf">Совершенная КНФ в базисе {!, &amp;, |}.</param>
/// <param name="DnfCost">Стоимость ДНФ (литералы и конъюнкты).</param>
/// <param name="KnfCost">Стоимость КНФ (литералы и дизъюнкты).</param>
/// <param name="IsTautology">true — функция тождественно истинна (КНФ пуста).</param>
/// <param name="IsContradiction">true — функция тождественно ложна (ДНФ пуста).</param>
public record DnfKnfResult(
    string Dnf,
    string Knf,
    FormulaCost DnfCost,
    FormulaCost KnfCost,
    bool IsTautology,
    bool IsContradiction
);
