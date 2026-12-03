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
        Ok(_engine.Preview(shelf).Select(c => new PreviewItem(c.Id, c.Name, c.Year)));

    /// <summary>Refresh one shelf, or all enabled shelves when shelfId is omitted.</summary>
    [HttpPost("Refresh")]
    public async Task<ActionResult<IEnumerable<RefreshResult>>> Refresh([FromQuery] Guid? shelfId, CancellationToken ct) =>
        Ok(await _engine.RefreshAllAsync(shelfId, ct).ConfigureAwait(false));

    public sealed record PreviewItem(Guid Id, string Name, int? Year);
}
