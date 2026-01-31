using XbrlProcessor.Application.Common;
using XbrlProcessor.Domain;

namespace XbrlProcessor.Application.Abstractions;

public interface IXbrlSerializer
{
    Result Serialize(Instance instance, string outputFilePath);
    Result<string> SerializeToString(Instance instance);
}
