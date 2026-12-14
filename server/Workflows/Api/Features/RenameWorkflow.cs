using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using OneOf;
using OneOf.Types;
using WfAssist.Shared;
using WfAssist.Shared.CQRS;
using WfAssist.Shared.Messaging;
using WfAssist.Workflows.Core.Models;

namespace WfAssist.Workflows.Api.Features;

internal class RenameWorkflowRpc([FromServices] ICommandDispatcher commandDispatcher) : RpcHandler<RenameWorkflowCommand>
{
    public override async Task<object?> Handle(RenameWorkflowCommand command)
    {
        var result = await commandDispatcher.Dispatch(command);

        return result.Match<object?>(
            noContent => null,
            notFoundError => notFoundError.Message);
    }
}

internal static class RenameWorkflow
{
    internal static void MapRenameWorkflowEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/{id:guid}/rename",
                async (Guid id, RenameWorkflowRequest request, ICommandDispatcher commandDispatcher) =>
                {
                    var result = await commandDispatcher.Dispatch(new RenameWorkflowCommand(id, request.NewName));

                    return result.Match<Results<NoContent, NotFound<string>>>(
                        noContent => TypedResults.NoContent(),
                        notFoundError => TypedResults.NotFound(notFoundError.Message));
                })
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound);
    }

    private sealed record RenameWorkflowRequest(string NewName);

}

internal record RenameWorkflowCommand(Guid Id, string NewName) : ICommand<OneOf<Success, NotFoundError>>;

internal sealed class RenameWorkflowCommandHandler(IUnitOfWork uow)
    : ICommandHandler<RenameWorkflowCommand, OneOf<Success, NotFoundError>>
{
    public async Task<OneOf<Success, NotFoundError>> Handle(RenameWorkflowCommand command,
        CancellationToken cancellationToken = default)

    {
        var workflow = await uow.GetRepository<Workflow>().TryFindAsync(command.Id);
        if (workflow is null)
        {
            return new NotFoundError($"Workflow {command.Id} not found.");
        }

        workflow.ChangeName(command.NewName);
        await uow.SaveChangesAsync(cancellationToken);
        return new Success();
    }
}