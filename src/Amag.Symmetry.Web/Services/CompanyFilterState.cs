namespace Amag.Symmetry.Web.Services;

/// <summary>
/// Scoped (per-circuit) shared state for the "limit to company" dropdown in the nav bar.
/// Null means "all companies" - the original, unfiltered behavior.
/// </summary>
public sealed class CompanyFilterState
{
    public int? SelectedCompanyId { get; private set; }

    public event Action? Changed;

    public void SetCompany(int? companyId)
    {
        if (SelectedCompanyId == companyId)
        {
            return;
        }

        SelectedCompanyId = companyId;
        Changed?.Invoke();
    }
}
