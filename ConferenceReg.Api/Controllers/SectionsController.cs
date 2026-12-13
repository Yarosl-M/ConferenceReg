using ConferenceReg.Contracts;
using ConferenceReg.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ConferenceReg.Api.Controllers;

[ApiController, Route("api/sections")]
public class SectionsController(ConferenceDb db) : ControllerBase
{
    [HttpGet]
    public Task<List<SectionInfo>> List() => db.Sections.OrderBy(s => s.OrdinalNumber)
        .Select(s => new SectionInfo(s.Id, s.Name, s.Place, s.StartDateTime, s.EndDateTime)).ToListAsync();
}
