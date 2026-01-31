using MediatR;
using XbrlProcessor.Application.Common;

namespace XbrlProcessor.Application.Merging.MergeInstances;

public sealed record MergeInstancesCommand(
    string FirstFilePath,
    string SecondFilePath,
    string OutputFilePath) : IRequest<Result>;
