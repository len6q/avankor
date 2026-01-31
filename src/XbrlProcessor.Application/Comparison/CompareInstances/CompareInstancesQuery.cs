using MediatR;
using XbrlProcessor.Application.Common;

namespace XbrlProcessor.Application.Comparison.CompareInstances;

public sealed record CompareInstancesQuery(
    string FirstFilePath,
    string SecondFilePath) : IRequest<Result<ComparisonResult>>;
