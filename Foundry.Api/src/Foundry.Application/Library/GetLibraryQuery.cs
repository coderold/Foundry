using MediatR;

namespace Foundry.Application.Library;

public record GetLibraryQuery(Guid UserId) : IRequest<LibraryResult>;

public record LibraryResult(IReadOnlyList<LibraryModuleDto> Modules);

public record LibraryModuleDto(
    Guid Id,
    string Title,
    int Order,
    IReadOnlyList<LibraryEntryDto> Entries);

public record LibraryEntryDto(
    Guid LessonId,
    string LessonTitle,
    string Concept,
    DateTimeOffset UnlockedAt);
