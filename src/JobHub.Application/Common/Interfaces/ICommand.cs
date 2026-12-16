using MediatR;

namespace JobHub.Application.Common.Interfaces;

public interface ICommand<out TResponse> : IRequest<TResponse>;
