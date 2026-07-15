using NAF.Vesta.Proxy.Generated.Clients;
using NAF.Vesta.Proxy.Generated.Models;

namespace NAF.Vesta.Proxy.API.GraphQL.Queries.Loans;

[QueryType]
public static partial class LoanQueries
{
    public static Task<Loan> GetLoan(
        Guid loanId,
        IVestaApiClient client,
        CancellationToken cancellationToken)
        => client.GetLoanAsync(loanId, cancellationToken);
}