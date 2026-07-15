using NAF.Vesta.Proxy.Generated.Clients;
using NAF.Vesta.Proxy.Generated.Models;

namespace NAF.Vesta.Proxy.API.GraphQL.Mutations;

[MutationType]
public static partial class LoanMutations
{
    public static Task<LoanResponse> AddLoan(
        Loan loan,
        IVestaApiClient client,
        CancellationToken cancellationToken)
        => client.PostLoanAsync(null, null, loan, cancellationToken);
}
