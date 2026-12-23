using Foundry.Application.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Foundry.Application.Library;

public sealed class GetLibraryQueryHandler(IAppDbContext db)
    : IRequestHandler<GetLibraryQuery, LibraryResult>
{
    public async Task<LibraryResult> Handle(
        GetLibraryQuery request, CancellationToken cancellationToken)
    {
        var entries = await db.LibraryEntries
            .Where(le => le.UserId == request.UserId)
            .Include(le => le.Day)
                .ThenInclude(d => d.Module)
            .OrderBy(le => le.Day.Module.Order)
                .ThenBy(le => le.Day.Order)
            .ToListAsync(cancellationToken);

        var modules = entries
            .GroupBy(le => le.Day.Module)
            .OrderBy(g => g.Key.Order)
            .Select(g => new LibraryModuleDto(
                g.Key.Id,
                g.Key.Title,
                g.Key.Order,
                g.OrderBy(le => le.Day.Order)
                 .Select(le => new LibraryEntryDto(
                     le.DayId,
                     le.Day.Title,
                     le.Day.Concept,
                     le.UnlockedAtUtc))
                 .ToList()))
            .ToList();

        return new LibraryResult(modules);
    }
}
