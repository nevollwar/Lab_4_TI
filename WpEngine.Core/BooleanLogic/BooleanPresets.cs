namespace WpEngine.Core.BooleanLogic.Presets;

/// <summary>
/// Три обязательных пресета ЛР-4, встроенных в приложение.
/// </summary>
public sealed class BooleanPresets
{
    private readonly BooleanFunctionService _svc = new();

    // ── Пресет 1: функция по номеру (N=3, f=11) ─────────────────────────────

    /// <summary>
    /// Пресет 1 — функция №11 от 3 переменных.
    /// 11₁₀ = 00001011₂ → f=1 на наборах 0 (000), 1 (001), 3 (011).
    /// </summary>
    public BooleanPreset Preset1_FunctionByNumber()
    {
        var (table, dnfKnf) = _svc.ComputeFromNumber(variableCount: 3, functionNumber: 11);

        return new BooleanPreset(
            Title: "Пресет 1 — Функция по номеру (N=3, f=11)",
            Description:
                "11₁₀ = 00001011₂. " +
                "Функция равна 1 на наборах 0 (000), 1 (001) и 3 (011); на остальных — 0.\n" +
                "x1 — старший бит, x3 — младший.",
            Formula: null,
            Table: table,
            DnfKnf: dnfKnf,
            Equivalence: null
        );
    }

    // ── Пресет 2: формула с импликацией ─────────────────────────────────────

    /// <summary>
    /// Пресет 2 — формула x1 -> x2.
    /// Разворачивается по правилу: x1 -> x2 ≡ !x1 | x2.
    /// </summary>
    public BooleanPreset Preset2_Implication()
    {
        const string formula = "x1 -> x2";
        var result = _svc.ComputeFromFormula(formula);

        return new BooleanPreset(
            Title: "Пресет 2 — Импликация (x1 -> x2)",
            Description:
                "Импликация x1 -> x2 разворачивается в базис: x1 -> x2 ≡ !x1 | x2.\n" +
                "«->» означает «если x1, то x2»; ложна только при x1=1 и x2=0.",
            Formula: formula,
            Table: result.Table,
            DnfKnf: result.DnfKnf,
            Equivalence: null
        );
    }

    // ── Пресет 3: проверка эквивалентности ──────────────────────────────────

    /// <summary>
    /// Пресет 3 — эквивалентность (x1 -> x2) и (!x1 | x2).
    /// Контр-слова нет.
    /// </summary>
    public BooleanPreset Preset3_Equivalence()
    {
        const string formula1 = "x1 -> x2";
        const string formula2 = "!x1 | x2";

        var r1 = _svc.ComputeFromFormula(formula1);
        var eq = _svc.CheckEquivalence(formula1, formula2);

        return new BooleanPreset(
            Title: "Пресет 3 — Эквивалентность (x1 -> x2) и (!x1 | x2)",
            Description:
                "Формулы x1->x2 и !x1|x2 эквивалентны: импликация раскрывается именно в !x1|x2.\n" +
                "Контр-слова нет — таблицы совпадают на всех наборах.",
            Formula: $"{formula1}  ≡  {formula2}",
            Table: r1.Table,
            DnfKnf: r1.DnfKnf,
            Equivalence: eq
        );
    }

    /// <summary>Возвращает все три пресета в порядке задания.</summary>
    public IReadOnlyList<BooleanPreset> All() =>
    [
        Preset1_FunctionByNumber(),
        Preset2_Implication(),
        Preset3_Equivalence()
    ];
}
