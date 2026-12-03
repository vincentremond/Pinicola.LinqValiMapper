using Microsoft.AspNetCore.Mvc;
using Pinicola.LinqValiMapper.AspNetCore;
using Pinicola.LinqValiMapper.Model;
using Pinicola.LinqValiMapper.Samples.Api.Domain;
using Pinicola.LinqValiMapper.Samples.Api.Dto;

namespace Pinicola.LinqValiMapper.Samples.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CampaignsController(
    IValiMapper<CreateCampaignDto, CreateCampaign> createCampaignMapper
) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<CreateCampaign>> Create(
        CreateCampaignDto dto,
        CancellationToken cancellationToken
    )
    {
        var result = await createCampaignMapper.ValiMap(dto, cancellationToken);
        return result switch
        {
            Mapped<CreateCampaign> mapped => Created($"/api/campaigns/{mapped.Value.CampaignId}", mapped.Value),
            Failed failed => ValidationProblemFrom(failed),
        };
    }

    private ActionResult ValidationProblemFrom(Failed failed)
    {
        failed.AddToModelState(ModelState);
        return ValidationProblem(ModelState);
    }
}
