namespace WpEngine.Core.BooleanLogic.DnfKnf;

/// <summary>
/// Метрики «стоимости» ДНФ или КНФ формулы (ЛР-4).
/// </summary>
/// <param name="Literals">Суммарное число литералов.</param>
/// <param name="Clauses">Число конъюнктов (ДНФ) или дизъюнктов (КНФ).</param>
public record FormulaCost(int Literals, int Clauses)
{
    public override string ToString() =>
        $"Литералов: {Literals}, предложений: {Clauses}";
}
