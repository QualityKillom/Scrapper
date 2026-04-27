using Domain.Entities.Marketplace;
using Infrastructure_Scrapper.DAL;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure_Scrapper.Repositories.Marketplace;

public class MarketplaceRepository
{
    private readonly ServiceDbContext _db;
    public MarketplaceRepository(ServiceDbContext db) => _db = db;

    public async Task<(List<PcListing> Items, int Total)> GetListingsAsync(
        int page, int pageSize, ListingStatus? status = null, string? search = null, CancellationToken ct = default)
    {
        var q = _db.PcListings.Include(l => l.Components).AsQueryable();
        if (status.HasValue) q = q.Where(l => l.Status == status.Value);
        else q = q.Where(l => l.Status == ListingStatus.Active);
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(l => l.Title.Contains(search) || l.Description.Contains(search));
        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(l => l.CreatedAt).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return (items, total);
    }

    public async Task<PcListing?> GetListingAsync(Guid id, CancellationToken ct = default)
    {
        var listing = await _db.PcListings.Include(l => l.Components)
            .FirstOrDefaultAsync(l => l.Id == id, ct);
        if (listing != null) { listing.IncrementViews(); await _db.SaveChangesAsync(ct); }
        return listing;
    }

    public async Task<List<PcListing>> GetUserListingsAsync(Guid sellerId, CancellationToken ct = default) =>
        await _db.PcListings.Include(l => l.Components)
            .Where(l => l.SellerId == sellerId)
            .OrderByDescending(l => l.CreatedAt).ToListAsync(ct);

    public async Task<PcListing> CreateListingAsync(
        Guid sellerId, string title, string description, decimal price, string condition,
        string? phone, string? city, string? imageUrl,
        List<(string Category, string Name, string? Url, Guid? ComponentId)> components,
        CancellationToken ct = default)
    {
        var listing = new PcListing(sellerId, title, description, price, condition);
        listing.Update(title, description, price, imageUrl, condition, phone, city);
        _db.PcListings.Add(listing);
        await _db.SaveChangesAsync(ct);
        foreach (var (cat, name, url, cid) in components)
            _db.ListingComponents.Add(new ListingComponent(listing.Id, cat, name, url, cid));
        await _db.SaveChangesAsync(ct);
        return listing;
    }

    public async Task<bool> UpdateStatusAsync(Guid id, ListingStatus status, CancellationToken ct = default)
    {
        var listing = await _db.PcListings.FindAsync(new object[] { id }, ct);
        if (listing == null) return false;
        listing.SetStatus(status);
        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> DeleteListingAsync(Guid id, CancellationToken ct = default)
    {
        var listing = await _db.PcListings.FindAsync(new object[] { id }, ct);
        if (listing == null) return false;
        _db.PcListings.Remove(listing);
        await _db.SaveChangesAsync(ct);
        return true;
    }
}
