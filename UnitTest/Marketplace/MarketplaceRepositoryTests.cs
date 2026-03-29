using Domain.Entities.Marketplace;
using Infrastructure_Scrapper.DAL;
using Infrastructure_Scrapper.Repositories.Marketplace;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace UnitTest.Marketplace;

public class MarketplaceRepositoryTests : IDisposable
{
    private readonly ServiceDbContext _db;
    private readonly MarketplaceRepository _repo;

    public MarketplaceRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<ServiceDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _db   = new ServiceDbContext(options);
        _repo = new MarketplaceRepository(_db);
    }

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task CreateListing_ShouldPersistWithComponents()
    {
        var sellerId   = Guid.NewGuid();
        var components = new List<(string, string, string?, Guid?)>
        {
            ("GPU", "RTX 4090", "https://example.com", null),
            ("CPU", "Ryzen 9 9950X", null, null),
        };

        var listing = await _repo.CreateListingAsync(
            sellerId, "Gaming Beast", "Top config", 50000m, "Used",
            "+373 111", "Chisinau", null, components);

        Assert.NotEqual(Guid.Empty, listing.Id);
        var saved = await _db.PcListings.Include(l => l.Components).FirstOrDefaultAsync(l => l.Id == listing.Id);
        Assert.NotNull(saved);
        Assert.Equal(2, saved.Components.Count);
    }

    [Fact]
    public async Task GetListings_ShouldReturnOnlyActiveByDefault()
    {
        var sellerId = Guid.NewGuid();
        await _repo.CreateListingAsync(sellerId, "Active PC", "desc", 10000m, "Used", null, null, null, new());
        var l2 = await _repo.CreateListingAsync(sellerId, "Sold PC", "desc", 8000m, "Used", null, null, null, new());
        await _repo.UpdateStatusAsync(l2.Id, ListingStatus.Sold);

        var (items, total) = await _repo.GetListingsAsync(1, 10);

        Assert.Equal(1, total);
        Assert.Equal("Active PC", items[0].Title);
    }

    [Fact]
    public async Task GetListings_SearchShouldFilter()
    {
        var sellerId = Guid.NewGuid();
        await _repo.CreateListingAsync(sellerId, "Gaming RTX PC", "desc", 20000m, "New", null, null, null, new());
        await _repo.CreateListingAsync(sellerId, "Office PC", "desc", 5000m, "Used", null, null, null, new());

        var (items, total) = await _repo.GetListingsAsync(1, 10, search: "RTX");

        Assert.Equal(1, total);
        Assert.Equal("Gaming RTX PC", items[0].Title);
    }

    [Fact]
    public async Task UpdateStatus_ShouldChangeListing()
    {
        var sellerId = Guid.NewGuid();
        var listing  = await _repo.CreateListingAsync(sellerId, "Test", "desc", 1000m, "Used", null, null, null, new());

        await _repo.UpdateStatusAsync(listing.Id, ListingStatus.Sold);

        var updated = await _db.PcListings.FindAsync(listing.Id);
        Assert.Equal(ListingStatus.Sold, updated!.Status);
    }

    [Fact]
    public async Task DeleteListing_ShouldRemoveFromDatabase()
    {
        var sellerId = Guid.NewGuid();
        var listing  = await _repo.CreateListingAsync(sellerId, "ToDelete", "desc", 500m, "Used", null, null, null, new());

        await _repo.DeleteListingAsync(listing.Id);

        Assert.False(await _db.PcListings.AnyAsync(l => l.Id == listing.Id));
    }

    [Fact]
    public async Task GetListing_ShouldIncrementViewCount()
    {
        var sellerId = Guid.NewGuid();
        var listing  = await _repo.CreateListingAsync(sellerId, "ViewTest", "desc", 1000m, "Used", null, null, null, new());

        await _repo.GetListingAsync(listing.Id);
        await _repo.GetListingAsync(listing.Id);

        var updated = await _db.PcListings.FindAsync(listing.Id);
        Assert.Equal(2, updated!.ViewCount);
    }
}
