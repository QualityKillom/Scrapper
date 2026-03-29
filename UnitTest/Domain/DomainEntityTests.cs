using Domain.Entities.Forum;
using Domain.Entities.Marketplace;
using ForumThread = Domain.Entities.Forum.Thread;
using Xunit;

namespace UnitTest.Domain;

public class DomainEntityTests
{
    [Fact]
    public void ForumCategory_Deactivate_SetsIsActiveFalse()
    {
        var cat = new ForumCategory("Tech", "Tech discussion");
        cat.Deactivate();
        Assert.False(cat.IsActive);
    }

    [Fact]
    public void ForumCategory_Activate_SetsIsActiveTrue()
    {
        var cat = new ForumCategory("Tech", "Tech discussion");
        cat.Deactivate();
        cat.Activate();
        Assert.True(cat.IsActive);
    }

    [Fact]
    public void Thread_Pin_SetsIsPinnedTrue()
    {
        var thread = new ForumThread(Guid.NewGuid(), Guid.NewGuid(), "Title", "Content");
        thread.Pin();
        Assert.True(thread.IsPinned);
    }

    [Fact]
    public void Thread_Lock_SetsIsLockedTrue()
    {
        var thread = new ForumThread(Guid.NewGuid(), Guid.NewGuid(), "Title", "Content");
        thread.Lock();
        Assert.True(thread.IsLocked);
    }

    [Fact]
    public void Thread_IncrementViews_IncrementsCount()
    {
        var thread = new ForumThread(Guid.NewGuid(), Guid.NewGuid(), "T", "C");
        thread.IncrementViews();
        thread.IncrementViews();
        Assert.Equal(2, thread.ViewCount);
    }

    [Fact]
    public void PcListing_SetStatus_UpdatesStatus()
    {
        var listing = new PcListing(Guid.NewGuid(), "Gaming PC", "desc", 10000m, "Used");
        listing.SetStatus(ListingStatus.Sold);
        Assert.Equal(ListingStatus.Sold, listing.Status);
    }

    [Fact]
    public void PcListing_IncrementViews_IncrementsCount()
    {
        var listing = new PcListing(Guid.NewGuid(), "PC", "desc", 5000m, "New");
        listing.IncrementViews();
        Assert.Equal(1, listing.ViewCount);
    }

    [Fact]
    public void Tag_CreatesWithColorAndName()
    {
        var tag = new Tag("GPU", "#ff5252");
        Assert.Equal("GPU", tag.Name);
        Assert.Equal("#ff5252", tag.Color);
    }
}
