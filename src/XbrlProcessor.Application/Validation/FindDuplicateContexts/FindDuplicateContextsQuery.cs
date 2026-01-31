using MediatR;
using XbrlProcessor.Application.Common;

namespace XbrlProcessor.Application.Validation.FindDuplicateContexts;

public sealed record FindDuplicateContextsQuery(string FilePath) : IRequest<Result<DuplicateContextsResult>>;
