using System.Globalization;
using Microsoft.Extensions.Options;

namespace DocSearch.Infrastructure.Usage;

/// <summary>
/// The <c>Budgets</c> section (I19, spec 13 §4): how much the answers may pay to the providers per UTC day, for the whole
/// service and for one client. A question is refused (429, before any model call) when the day's spend has reached a
/// budget. 0 turns a budget off. Validated at startup: no negative value.
/// </summary>
public sealed class BudgetOptions
{
    public const string SectionName = "Budgets";

    /// <summary>USD per UTC day for all answers of the service; 0: no limit.</summary>
    public decimal ServiceDailyUsd { get; set; } = 1.00m;

    /// <summary>USD per UTC day for the answers of one client (the <c>X-Client-Id</c> header, from I18 the signed-in user); 0: no limit.</summary>
    public decimal ClientDailyUsd { get; set; } = 0.25m;

    internal sealed class Validation : IValidateOptions<BudgetOptions>
    {
        public ValidateOptionsResult Validate(string? name, BudgetOptions options)
        {
            var errors = new List<string>();
            if (options.ServiceDailyUsd < 0)
            {
                errors.Add(Invariant($"{SectionName}:ServiceDailyUsd must be 0 (no limit) or more; it is {options.ServiceDailyUsd}."));
            }

            if (options.ClientDailyUsd < 0)
            {
                errors.Add(Invariant($"{SectionName}:ClientDailyUsd must be 0 (no limit) or more; it is {options.ClientDailyUsd}."));
            }

            return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
        }

        private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
    }
}
