using Microsoft.EntityFrameworkCore;
using SocLite.Api.Data;
using SocLite.Api.Domain;
using SocLite.Api.Dtos;

namespace SocLite.Api.Services;

/// <summary>Desfecho de uma escrita (criação/atualização) de ativo.</summary>
public enum AssetWriteStatus
{
    Success,
    NotFound,
    DuplicateName
}

public record AssetWriteResult(AssetWriteStatus Status, AssetResponse? Asset);

public interface IAssetService
{
    Task<IReadOnlyList<AssetResponse>> GetAllAsync();
    Task<AssetResponse?> GetByIdAsync(Guid id);
    Task<AssetWriteResult> CreateAsync(CreateAssetRequest request);
    Task<AssetWriteResult> UpdateAsync(Guid id, UpdateAssetRequest request);
    Task<bool> DeleteAsync(Guid id);
}

/// <summary>
/// Lógica de CRUD de ativos (Tarefa 4). O controller permanece fino e delega aqui.
/// A unicidade de <c>Name</c> é garantida no serviço (case-insensitive), pois o
/// modelo atual não possui índice único — adequado ao volume do MVP (ADR-001).
/// </summary>
public class AssetService : IAssetService
{
    private readonly AppDbContext _db;

    public AssetService(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<AssetResponse>> GetAllAsync()
    {
        var assets = await _db.Assets
            .OrderBy(a => a.Name)
            .ToListAsync();

        return assets.Select(Map).ToList();
    }

    public async Task<AssetResponse?> GetByIdAsync(Guid id)
    {
        var asset = await _db.Assets.FindAsync(id);
        return asset is null ? null : Map(asset);
    }

    public async Task<AssetWriteResult> CreateAsync(CreateAssetRequest request)
    {
        var name = request.Name!.Trim();

        if (await NameExistsAsync(name))
            return new AssetWriteResult(AssetWriteStatus.DuplicateName, null);

        var asset = new Asset
        {
            Name = name,
            Type = Enum.Parse<AssetType>(request.Type!),
            IpAddress = Normalize(request.IpAddress),
            Hostname = Normalize(request.Hostname),
            Criticality = Enum.Parse<Criticality>(request.Criticality!),
            Owner = Normalize(request.Owner),
            CreatedAt = DateTime.UtcNow
        };

        _db.Assets.Add(asset);
        await _db.SaveChangesAsync();

        return new AssetWriteResult(AssetWriteStatus.Success, Map(asset));
    }

    public async Task<AssetWriteResult> UpdateAsync(Guid id, UpdateAssetRequest request)
    {
        var asset = await _db.Assets.FindAsync(id);
        if (asset is null)
            return new AssetWriteResult(AssetWriteStatus.NotFound, null);

        var name = request.Name!.Trim();

        if (await NameExistsAsync(name, exceptId: id))
            return new AssetWriteResult(AssetWriteStatus.DuplicateName, null);

        asset.Name = name;
        asset.Type = Enum.Parse<AssetType>(request.Type!);
        asset.IpAddress = Normalize(request.IpAddress);
        asset.Hostname = Normalize(request.Hostname);
        asset.Criticality = Enum.Parse<Criticality>(request.Criticality!);
        asset.Owner = Normalize(request.Owner);

        await _db.SaveChangesAsync();

        return new AssetWriteResult(AssetWriteStatus.Success, Map(asset));
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var asset = await _db.Assets.FindAsync(id);
        if (asset is null)
            return false;

        _db.Assets.Remove(asset);
        await _db.SaveChangesAsync();
        return true;
    }

    private Task<bool> NameExistsAsync(string name, Guid? exceptId = null)
    {
        var lowered = name.ToLower();
        return _db.Assets.AnyAsync(a =>
            a.Name.ToLower() == lowered &&
            (exceptId == null || a.Id != exceptId));
    }

    private static string? Normalize(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static AssetResponse Map(Asset a) => new(
        a.Id,
        a.Name,
        a.Type.ToString(),
        a.IpAddress,
        a.Hostname,
        a.Criticality.ToString(),
        a.Owner,
        a.CreatedAt);
}
