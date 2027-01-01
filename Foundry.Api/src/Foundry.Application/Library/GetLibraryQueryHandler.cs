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
            .AsNoTracking()
            .Where(le => le.UserId == request.UserId)
            .Include(le => le.Day)
                .ThenInclude(d => d.Module)
            .OrderBy(le => le.Day.Module.Order)
                .ThenBy(le => le.Day.Order)
            .ToListAsync(cancellationToken);

        var modules = entries
            .GroupBy(le => le.Day.Module.Id)
            .Select(g =>
            {
                var mod = g.First().Day.Module;
                return new LibraryModuleDto(
                    mod.Id,
                    mod.Title,
                    mod.Order,
                    g.OrderBy(le => le.Day.Order)
                     .Select(le => new LibraryEntryDto(
                         le.DayId,
                         le.Day.Title,
                         le.Day.Concept,
                         le.UnlockedAtUtc))
                     .ToList());
            })
            .OrderBy(m => m.Order)
            .ToList();

        return new LibraryResult(modules);
    }
}
