using Grpc.Core;
using Grpc.Core.Interceptors;
using LibraryApp.Service.Business;

namespace LibraryApp.Service;

public sealed class BusinessExceptionInterceptor : Interceptor
{
    public override async Task<TResponse> UnaryServerHandler<TRequest, TResponse>(TRequest request,
        ServerCallContext context, UnaryServerMethod<TRequest, TResponse> continuation)
    {
        try
        {
            return await continuation(request, context);
        }
        catch (LibraryBusinessException exception)
        {
            var status = exception.Kind switch
            {
                BusinessErrorKind.InvalidInput => StatusCode.InvalidArgument,
                BusinessErrorKind.NotFound => StatusCode.NotFound,
                BusinessErrorKind.Conflict => StatusCode.FailedPrecondition,
                _ => throw new InvalidOperationException("Unknown business error kind.", exception)
            };
            throw new RpcException(new Status(status, exception.Message));
        }
    }
}
