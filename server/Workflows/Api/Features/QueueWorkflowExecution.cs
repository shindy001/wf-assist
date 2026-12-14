using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using OneOf;
using OneOf.Types;
using WfAssist.Executions.Contracts;
using WfAssist.Shared;
using WfAssist.Shared.CQRS;
using WfAssist.Shared.Messaging;
using WfAssist.Workflows.Infrastructure;

namespace WfAssist.Workflows.Api.Features;

internal class QueueWorkflowExecutionRpc([FromServices] ICommandDispatcher commandDispatcher) : RpcHandler<QueueWorkflowExecutionCommand>
{
    public override async Task<object?> Handle(QueueWorkflowExecutionCommand command)
    {
        var result = await commandDispatcher.Dispatch(command);

        return result.Match<object>(
            executionId => executionId.Value,
            notFoundError => notFoundError);
    }
}

internal static class QueueWorkflowExecution
{
    internal static void MapQueueWorkflowExecutionEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/{id:guid}/queueExecution", async Task<Results<Ok<RunWorkflowResponse>, NotFound<string>>> (
                Guid id,
                ICommandDispatcher commandDispatcher) =>
            {
                var result = await commandDispatcher.Dispatch(new QueueWorkflowExecutionCommand(id));

                return result.Match<Results<Ok<RunWorkflowResponse>, NotFound<string>>>(
                    executionId => TypedResults.Ok(new RunWorkflowResponse(executionId.Value)),
                    notFoundError => TypedResults.NotFound(notFoundError.Message));
            })
            .Produces<RunWorkflowResponse>()
            .Produces(StatusCodes.Status404NotFound);
    }

    private sealed record RunWorkflowResponse(Guid RunId);

}

internal record QueueWorkflowExecutionCommand(Guid Id) : ICommand<OneOf<Success<Guid>, NotFoundError>>;

internal sealed class QueueWorkflowExecutionCommandHandler(WorkflowsDbContext dbContext, IExecutionsFacade executionsFacade)
    : ICommandHandler<QueueWorkflowExecutionCommand, OneOf<Success<Guid>, NotFoundError>>
{
    public async Task<OneOf<Success<Guid>, NotFoundError>> Handle(QueueWorkflowExecutionCommand command,
        CancellationToken cancellationToken = default)
    {
        var workflow = await dbContext.Workflows.FindAsync([command.Id], cancellationToken: cancellationToken);
        if (workflow is null)
        {
            return new NotFoundError($"Workflow with ID '{command.Id}' was not found.");
        }

        var executionId = await executionsFacade.Queue(ExecutionDataType.Workflow, workflow);
        return new Success<Guid>(executionId);
    }
}