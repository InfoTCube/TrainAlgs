using API.Interfaces;

namespace API.Data;
public class UnitOfWork : IUnitOfWork
{
    private readonly DataContext _context;
    public UnitOfWork(DataContext context)
    {
        _context = context;
    }

    public IUserRepository UserRepository => new UserRepository(_context);

    public ITaskRepository TaskRepository => new TaskRepository(_context);

    public ISolutionRepository SolutionRepository => new SolutionRepository(_context);

    public ICompetitionRepository CompetitionRepository => new CompetitionRepository(_context);

    public async Task<bool> Complete()
    {
        return await _context.SaveChangesAsync() > 0;
    }

    public bool HasChanges()
    {
        return _context.ChangeTracker.HasChanges();
    }
}