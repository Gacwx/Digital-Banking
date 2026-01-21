using DigitalBanking.Domain.Interfaces;

namespace DigitalBanking.Infrastructure.Persistence;

public class UnitOfWork : IUnitOfWork
{
    private readonly DigitalBankingDbContext _context;

    public UnitOfWork(DigitalBankingDbContext context)
    {
        _context = context;
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }
}
