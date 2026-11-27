using ChemistryCardGame.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace ChemistryCardGame.WebApi.Controllers;

[ApiController]
[Route("api/decks")]
public sealed class DecksController : ControllerBase
{
    private readonly ICardCatalogProvider _catalog;

    public DecksController(ICardCatalogProvider catalog) => _catalog = catalog;

    [HttpGet("catalog")]
    public ActionResult<IReadOnlyList<CardDataDto>> GetCatalog()
        => Ok(_catalog.GetAllCards());

    [HttpGet("standard")]
    public ActionResult<StandardDeckConfig> GetStandardDeck()
        => Ok(_catalog.GetStandardDeckConfig());

    [HttpGet("rules")]
    public ActionResult<RuleConfig> GetRules()
        => Ok(_catalog.GetRuleConfig());
}
