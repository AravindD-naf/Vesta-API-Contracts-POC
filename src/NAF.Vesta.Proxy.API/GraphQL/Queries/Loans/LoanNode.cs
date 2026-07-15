using NAF.Vesta.Proxy.Generated.Clients;
using NAF.Vesta.Proxy.Generated.Models;

namespace NAF.Vesta.Proxy.API.GraphQL.Queries.Loans;

[ObjectType<Loan>]
public static partial class LoanNode
{
    public static Task<ICollection<DocumentMetadata>> GetDocuments([Parent] Loan loan, IVestaApiClient client,
        CancellationToken cancellationToken)
        => client.GetDocumentsAsync(loan.Id!.Value, null, null, null, null, cancellationToken);
    
    public static Task<ICollection<Note>> GetNotes([Parent] Loan loan, IVestaApiClient client,
        CancellationToken cancellationToken)
        => client.GetNotesForLoanAsync(loan.Id!.Value, null, null, null, cancellationToken);
    
    public static Task<ICollection<Objective>> GetObjectives(
        [Parent] Loan loan,
        IVestaApiClient client,
        CancellationToken cancellationToken)
        => client.GetObjectivesForLoanAsync(loan.Id!.Value, null, null, null, cancellationToken);

    public static Task<ICollection<ObjectiveTask>> GetObjectiveTasks(
        [Parent] Loan loan,
        IVestaApiClient client,
        CancellationToken cancellationToken)
        => client.GetObjectiveTasksForLoanAsync(loan.Id!.Value, null, null, null, null, cancellationToken);
}