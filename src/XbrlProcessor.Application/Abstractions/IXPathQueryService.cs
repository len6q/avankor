using XbrlProcessor.Application.Common;

namespace XbrlProcessor.Application.Abstractions;

public interface IXPathQueryService
{
    Result<IReadOnlyList<string>> ExecuteQuery(string filePath, string xpathExpression);
}
