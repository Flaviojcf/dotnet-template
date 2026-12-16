using Company.SampleService.Application.Abstractions.Messaging;
using Company.SampleService.Application.Messaging;
using Company.SampleService.Application.UseCases.ExternalQuotes.GetZenQuote;
using Company.SampleService.Application.UseCases.Items.CreateItem;
using Company.SampleService.Application.UseCases.Items.GetItemById;
#if (useFluentValidation)
using FluentValidation;
#endif
using Microsoft.Extensions.DependencyInjection;
#if (useFluentValidation)
using System.Reflection;
#endif

namespace Company.SampleService.Application.DependencyInjection;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
#if (useFluentValidation)
        services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());

#endif
        services.AddScoped<ICreateItemUseCase, CreateItemUseCase>();

        services.AddScoped<IGetItemByIdUseCase, GetItemByIdUseCase>();

        services.AddScoped<IGetZenQuoteUseCase, GetZenQuoteUseCase>();

        services.AddScoped<IMessagePublisher, NullMessagePublisher>();

        return services;
    }
}
