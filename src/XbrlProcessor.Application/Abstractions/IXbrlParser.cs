using XbrlProcessor.Application.Common;
using XbrlProcessor.Domain;

namespace XbrlProcessor.Application.Abstractions;

public interface IXbrlParser
{
    Task<Result<Instance>> ParseAsync(string filePath, CancellationToken cancellationToken = default);
    Result<Instance> ParseXml(string xmlContent);
}
