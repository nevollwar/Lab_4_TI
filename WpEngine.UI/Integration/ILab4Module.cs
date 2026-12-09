namespace WpEngine.UI.Integration;

public sealed record Lab4StatusSnapshot(
    bool IsModuleAttached,
    string ActiveTabTitle,
    string FormulaSummary,
    bool IsEquivalenceVerified);

public sealed record Lab4PresetDescriptor(
    string Key,
    string ChipTitle,
    string TabTitle,
    string FormulaPreview,
    string Description,
    string VariablesLegend,
    string ResultNote);

public interface ILab4Module
{
    Lab4StatusSnapshot Status { get; }

    event Action? StateUpdated;

    void SelectPreset(string presetKey);
}

public static class Lab4PresetKeys
{
    public const string Number11 = "num11";
    public const string AntifraudImplication = "antifraud_implication";
    public const string TariffEquivalence = "tariff_equivalence";
    public const string CounterExample = "counterexample";

    public static IReadOnlyList<Lab4PresetDescriptor> Catalog { get; } =
    [
        new Lab4PresetDescriptor(
            Key: Number11,
            ChipTitle: "№11 (n=3)",
            TabTitle: "По номеру",
            FormulaPreview: "n = 3 (p, q, r), num = 11 (00001011₂)",
            Description: "Построение таблицы истинности, СДНФ и СКНФ по номеру функции.",
            VariablesLegend: "p — старший бит (4), q — средний бит (2), r — младший бит (1)",
            ResultNote: "f = 1 на наборах 0, 1, 3. СДНФ: 3 конъюнкта, СКНФ: 5 дизъюнктов."),

        new Lab4PresetDescriptor(
            Key: AntifraudImplication,
            ChipTitle: "Антифрод: (p ∨ q) → r",
            TabTitle: "По формуле",
            FormulaPreview: "(p | q) -> r   ≡   (!p & !q) | r",
            Description: "Условие проверки банковской операции: при крупной сумме (> 5000 ₽) или превышении лимита требуется подтверждение.",
            VariablesLegend: "p — сумма > 5000 ₽ (из ЛР-3)\nq — операция с лимитом или комиссией (из ЛР-1)\nr — подтверждение клиента",
            ResultNote: "Номер функции: 171 (10101011₂). Разворачивание импликации: ¬(p ∨ q) ∨ r."),

        new Lab4PresetDescriptor(
            Key: TariffEquivalence,
            ChipTitle: "Эквивалентность ≡ p",
            TabTitle: "Сравнение",
            FormulaPreview: "(p & q) | (p & !q)   ≡   p",
            Description: "Упрощение ветвления проверки баланса при наличии или отсутствии кэшбэка.",
            VariablesLegend: "p — достаточно средств на счёте (из ЛР-1)\nq — применён кэшбэк (из ЛР-2)",
            ResultNote: "Функции эквивалентны, контр-слова нет (4 литерала упрощаются до 1)."),

        new Lab4PresetDescriptor(
            Key: CounterExample,
            ChipTitle: "Контр-слово",
            TabTitle: "Сравнение",
            FormulaPreview: "p | q   ≠   p & q",
            Description: "Сравнение корректного условия запуска проверки (p | q) с ошибочным (p & q).",
            VariablesLegend: "p — сумма > 5000 ₽\nq — превышение лимита / комиссия",
            ResultNote: "Функции не эквивалентны, первое контр-слово: (p, q) = (0, 1).")
    ];
}
