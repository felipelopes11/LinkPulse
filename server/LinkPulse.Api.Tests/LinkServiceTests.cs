using LinkPulse.Api.Data;
using LinkPulse.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace LinkPulse.Api.Tests;

public class LinkServiceTests
{
    private static LinkPulseDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<LinkPulseDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new LinkPulseDbContext(options);
    }

    [Fact]
    public async Task CreateShortLinkAsync_PersistsLinkWithGeneratedCode()
    {
        await using var db = CreateInMemoryContext();
        var service = new LinkService(db);

        var link = await service.CreateShortLinkAsync("https://example.com/some/long/path");

        Assert.NotNull(link.Code);
        Assert.Equal(ShortCodeGenerator.DefaultLength, link.Code.Length);
        Assert.Equal("https://example.com/some/long/path", link.OriginalUrl);
        Assert.Equal(1, await db.ShortLinks.CountAsync());
    }

    [Fact]
    public async Task CreateShortLinkAsync_GeneratesUniqueCodesForMultipleLinks()
    {
        await using var db = CreateInMemoryContext();
        var service = new LinkService(db);

        var first = await service.CreateShortLinkAsync("https://example.com/a");
        var second = await service.CreateShortLinkAsync("https://example.com/b");

        Assert.NotEqual(first.Code, second.Code);
    }

    [Fact]
    public async Task GetTargetUrlAsync_ReturnsOriginalUrl_WhenCodeExists()
    {
        await using var db = CreateInMemoryContext();
        var service = new LinkService(db);
        var link = await service.CreateShortLinkAsync("https://example.com/target");

        var target = await service.GetTargetUrlAsync(link.Code);

        Assert.Equal("https://example.com/target", target);
    }

    [Fact]
    public async Task GetTargetUrlAsync_ReturnsNull_WhenCodeDoesNotExist()
    {
        await using var db = CreateInMemoryContext();
        var service = new LinkService(db);

        var target = await service.GetTargetUrlAsync("doesnotexist");

        Assert.Null(target);
    }
}
