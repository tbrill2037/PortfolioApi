using FluentValidation;
using MediatR;
using FluentValidation.Results;

namespace Portfolio.Application.Common.Behaviors;

/// <summary>
/// MediatR pipeline behavior responsible for executing FluentValidation validators
/// before a request handler is executed.
/// </summary>
public sealed class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        // Skip validation when no validators are registered.
        if (!validators.Any())
            return await next();

        var context = new ValidationContext<TRequest>(request);

        var failures = new List<ValidationFailure>();

        foreach (var validator in validators)
        {
            var result = await validator.ValidateAsync(
                context,
                cancellationToken);

            failures.AddRange(result.Errors);
        }

        if (failures.Count > 0)
            throw new Portfolio.Application.Common.Exceptions.ValidationException(failures);

        return await next();
    }
}