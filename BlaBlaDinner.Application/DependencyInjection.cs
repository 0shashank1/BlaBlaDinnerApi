using System.Reflection;
using ErrorOr;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using BlaBlaDinner.Application.Authentication.Commands.Register;
using BlaBlaDinner.Application.Authentication.Common;
using BlaBlaDinner.Application.Common.Behaviors;


namespace BlaBlaDinner.Application;

public static class DependencyInjection
{

    public static IServiceCollection AddApplication(this IServiceCollection services)
    {

        //register all the mediatr commands and queries from the assembly
        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(
                typeof(DependencyInjection).Assembly));


        //registering pipeline behavior to add validation before calling mediatr handlers
        services.AddScoped(
            typeof(IPipelineBehavior<,>),
            typeof(ValidationBehavior<,>));
        // services.AddScoped<IPipelineBehavior<RegisterCommand, ErrorOr<AuthenticationResult>>,
        //     ValidationRegisterCommandBehavior>();


        services.AddScoped<IValidator<RegisterCommand>, RegisterCommandValidator>();

        services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());


        return services;
    }
}
