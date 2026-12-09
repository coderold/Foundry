using FluentValidation;
using Foundry.Application.Common.Behaviors;
using Foundry.Application.Verification;
using Foundry.Application.Verification.Strategies;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(assembly));

        services.AddValidatorsFromAssembly(assembly);

        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

        // Verification strategies — one per check type.
        services.AddSingleton<IVerificationStrategy, CommandSucceedsStrategy>();
        services.AddSingleton<IVerificationStrategy, FileExistsStrategy>();
        services.AddSingleton<IVerificationStrategy, FileContainsStrategy>();
        services.AddSingleton<IVerificationStrategy, PatternMatchesStrategy>();
        services.AddSingleton<VerificationEngine>();

        return services;
    }
}
