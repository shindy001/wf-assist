using System.Collections.Immutable;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using WfAssist.Executions.Core.Models;
using WfAssist.Executions.Infrastructure;
using WfAssist.Shared;
using WfAssist.Shared.Contracts;
using WfAssist.Shared.CQRS;
using WfAssist.Shared.Messaging;
using OneOf;

namespace WfAssist.Executions.Api.Features;

internal class GetWorkflowExecutionByIdRpc([FromServices] IQueryDispatcher queryDispatcher) : RpcHandler<GetExecutionByIdQuery>
{
    public override async Task<object?> Handle(GetExecutionByIdQuery query)
    {
        var result = await queryDispatcher.Dispatch(query);

        return result.Match<object>(
            execution => new WorkflowExecutionDto
            {
                Id = execution.Id,
                Status = execution.Status,
                DataSnapshot = execution.Data,
                ProcessingResults = execution.ProcessingResults
            },
            notFoundError => TypedResults.NotFound(notFoundError.Message));
    }

    public sealed class WorkflowExecutionDto
    {
        public required Guid Id { get; init; }
        public required ExecutionStatus Status { get; init; }
        public required JsonDocument DataSnapshot { get; init; }
        public ImmutableDictionary<string, ProcessingResult> ProcessingResults { get; init; } = [];
    }
}

internal static class GetWorkflowExecutionById
{
    internal static void MapGetWorkflowExecutionByIdEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/{id:guid}", async (Guid id, IQueryDispatcher queryDispatcher) =>
            {
                var result = await queryDispatcher.Dispatch(new GetExecutionByIdQuery(id));

                return result.Match<Results<Ok<GetWorkflowExecutionByIdResponse>, NotFound<string>>>(
                    execution => TypedResults.Ok(new GetWorkflowExecutionByIdResponse
                    {
                        Id = execution.Id,
                        Status = execution.Status,
                        DataSnapshot = execution.Data,
                        ProcessingResults = execution.ProcessingResults
                    }),
                    notFoundError => TypedResults.NotFound(notFoundError.Message));
            })
            .Produces<GetWorkflowExecutionByIdResponse>()
            .Produces(StatusCodes.Status404NotFound);
    }

    private sealed record GetWorkflowExecutionByIdResponse
    {
        public required Guid Id { get; init; }
        public required ExecutionStatus Status { get; init; }
        public required JsonDocument DataSnapshot { get; init; }
        public ImmutableDictionary<string, ProcessingResult> ProcessingResults { get; init; } = [];
    }
}

internal record GetExecutionByIdQuery(Guid ExecutionId) : IQuery<OneOf<Execution, NotFoundError>>;

internal sealed class GetWorkflowExecutionByIdQueryHandler(ExecutionsDbContext dbContext)
    : IQueryHandler<GetExecutionByIdQuery, OneOf<Execution, NotFoundError>>
{
    public async Task<OneOf<Execution, NotFoundError>> Handle(GetExecutionByIdQuery query,
        CancellationToken cancellationToken = default)
    {
        var execution = await dbContext.Executions.FindAsync([query.ExecutionId], cancellationToken: cancellationToken);
        return execution is null
            ? new NotFoundError($"Execution with id '{query.ExecutionId}' not found")
            : execution;
    }
}