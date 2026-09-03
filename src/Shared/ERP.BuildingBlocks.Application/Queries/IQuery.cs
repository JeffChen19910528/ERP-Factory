using MediatR;

namespace ERP.BuildingBlocks.Application.Queries;

/// <summary>Queries never modify data (docs/architecture.md CQRS section).</summary>
public interface IQuery<out TResponse> : IRequest<TResponse>;
