using Microsoft.EntityFrameworkCore;
using SocLite.Api.Data;
using SocLite.Api.Domain;
using SocLite.Api.Dtos;

namespace SocLite.Api.Services;

public interface IPlaybookService
{
    Task<IReadOnlyList<PlaybookResponse>> GetAllAsync();
    Task<PlaybookResponse?> GetByIdAsync(Guid id);
}

/// <summary>Consulta de playbooks de resposta (Tarefa 8).</summary>
public class PlaybookService : IPlaybookService
{
    private readonly AppDbContext _db;

    public PlaybookService(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<PlaybookResponse>> GetAllAsync()
    {
        var playbooks = await _db.Playbooks
            .OrderBy(p => p.Title)
            .ToListAsync();

        return playbooks.Select(Map).ToList();
    }

    public async Task<PlaybookResponse?> GetByIdAsync(Guid id)
    {
        var playbook = await _db.Playbooks.FindAsync(id);
        return playbook is null ? null : Map(playbook);
    }

    private static PlaybookResponse Map(Playbook p) => new(
        p.Id,
        p.Key,
        p.Title,
        p.Description,
        p.Steps,
        p.CreatedAt);
}
