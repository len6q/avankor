using Microsoft.Extensions.DependencyInjection;
using XbrlProcessor.Application.Abstractions;
using XbrlProcessor.Infrastructure.Parsers;
using XbrlProcessor.Infrastructure.Serializers;
using XbrlProcessor.Infrastructure.Services;

namespace XbrlProcessor.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<IXbrlParser, XbrlParser>();
        services.AddSingleton<IXbrlSerializer, XbrlSerializer>();
        services.AddSingleton<IXPathQueryService, XPathQueryService>();

        return services;
    }
}
