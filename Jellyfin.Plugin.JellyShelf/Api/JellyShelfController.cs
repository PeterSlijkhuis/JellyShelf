using Jellyfin.Plugin.JellyShelf.Configuration;
using Jellyfin.Plugin.JellyShelf.Engine;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.JellyShelf.Api;

[ApiController]
[Authorize(Policy = "RequiresElevation")]
[Route("JellyShelf")]
public class JellyShelfController : ControllerBase
{
    private readonly ShelfEngine _engine;

    public JellyShelfController(ShelfEngine engine)
    {
        _engine = engine;
    }

    /// <summary>Items a shelf would hold right now. Takes the unsaved shelf from the editor; writes nothing.</summary>
    [HttpPost("Preview")]
    public ActionResult<IEnumerable<PreviewItem>> Preview([FromBody] ShelfDefinition shelf) =>
        Ok(_engine.Preview(shelf).Select(c => new PreviewItem(c.Id, c.Name, c.Year, c.Reason)));

    /// <summary>Title search for the Always include and Never include pickers.</summary>
    [HttpGet("Search")]
    public ActionResult<IEnumerable<ShelfPick>> Search([FromQuery] string q, [FromQuery] ShelfItemType type = ShelfItemType.Movie) =>
        string.IsNullOrWhiteSpace(q) ? Ok(Array.Empty<ShelfPick>()) : Ok(_engine.Search(q.Trim(), type));

    /// <summary>The built-in artwork, so the settings page can show it. Public, because an img tag cannot send a token.</summary>
    [AllowAnonymous]
    [HttpGet("Artwork/{key}")]
    public ActionResult Artwork(string key)
    {
        var image = ArtworkCatalog.Open(key);
        return image is null ? NotFound() : File(image, "image/jpeg");
    }

    /// <summary>Refresh one shelf, or all enabled shelves when shelfId is omitted.</summary>
    [HttpPost("Refresh")]
    public async Task<ActionResult<IEnumerable<RefreshResult>>> Refresh([FromQuery] Guid? shelfId, CancellationToken ct) =>
        Ok(await _engine.RefreshAllAsync(shelfId, ct).ConfigureAwait(false));

    public sealed record PreviewItem(Guid Id, string Name, int? Year, string? Reason);
}
