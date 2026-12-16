namespace JobHub.Application.Common.Exceptions;

public sealed class UnprocessableEntityException(string message) : Exception(message);
