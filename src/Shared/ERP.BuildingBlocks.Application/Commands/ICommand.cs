using MediatR;

namespace ERP.BuildingBlocks.Application.Commands;

/// <summary>Commands never return business entities (docs/architecture.md CQRS section) - only DTOs/acknowledgements.</summary>
public interface ICommand<out TResponse> : IRequest<TResponse>;

public interface ICommand : IRequest;
