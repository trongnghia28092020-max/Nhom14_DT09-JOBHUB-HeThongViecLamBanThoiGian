using MediatR;

namespace JobHub.Application.Common.Interfaces;

public interface IQuery<out TResponse> : IRequest<TResponse>;
