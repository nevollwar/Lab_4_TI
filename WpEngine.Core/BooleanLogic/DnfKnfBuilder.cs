using WpEngine.Core.BooleanLogic.TruthTable;

namespace WpEngine.Core.BooleanLogic.DnfKnf;

/// <summary>
/// Строит совершенную ДНФ и КНФ по таблице истинности в базисе {!, &amp;, |} (ЛР-4).
///
/// ДНФ — дизъюнкция совершенных конъюнктов по строкам f=1:
///   xi входит без отрицания если xi=1, с отрицанием (!xi) если xi=0.
///
/// КНФ — конъюнкция совершенных дизъюнктов по строкам f=0:
///   xi входит без отрицания если xi=0, с отрицанием (!xi) если xi=1.
/// </summary>
public sealed class DnfKnfBuilder
{
    /// <summary>Строит ДНФ и КНФ по готовой таблице истинности.</summary>
    public DnfKnfResult Build(TruthTableResult table)
    {
        ArgumentNullException.ThrowIfNull(table);

        var dnfClauses = new List<string>();
        var knfClauses = new List<string>();
        int dnfLiterals = 0, knfLiterals = 0;

        foreach (var row in table.Rows)
        {
            if (row.Result)
            {
                string clause = BuildConjunct(row.Variables, row.Values, out int lits);
                dnfClauses.Add(clause);
                dnfLiterals += lits;
            }
            else
            {
                string clause = BuildDisjunct(row.Variables, row.Values, out int lits);
                knfClauses.Add(clause);
                knfLiterals += lits;
            }
        }

        bool isTautology    = knfClauses.Count == 0;
        bool isContradiction = dnfClauses.Count == 0;

        string dnf = isContradiction
            ? "0"
            : string.Join(" | ", dnfClauses.Select(c => dnfClauses.Count > 1 ? $"({c})" : c));

        string knf = isTautology
            ? "1"
            : string.Join(" & ", knfClauses.Select(c => knfClauses.Count > 1 ? $"({c})" : c));

        return new DnfKnfResult(
            Dnf: dnf,
            Knf: knf,
            DnfCost: new FormulaCost(dnfLiterals, dnfClauses.Count),
            KnfCost: new FormulaCost(knfLiterals, knfClauses.Count),
            IsTautology: isTautology,
            IsContradiction: isContradiction
        );
    }

    // ── Внутренние построители ───────────────────────────────────────────────

    private static string BuildConjunct(
        IReadOnlyList<string> variables,
        IReadOnlyList<bool> values,
        out int literals)
    {
        var parts = new List<string>(variables.Count);
        for (int i = 0; i < variables.Count; i++)
            parts.Add(values[i] ? variables[i] : $"!{variables[i]}");

        literals = parts.Count;
        return string.Join(" & ", parts);
    }

    private static string BuildDisjunct(
        IReadOnlyList<string> variables,
        IReadOnlyList<bool> values,
        out int literals)
    {
        var parts = new List<string>(variables.Count);
        for (int i = 0; i < variables.Count; i++)
            parts.Add(values[i] ? $"!{variables[i]}" : variables[i]);

        literals = parts.Count;
        return string.Join(" | ", parts);
    }
}
