#if (useSwagger)
using Asp.Versioning;
#endif
using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Company.SampleService.WebApi.Controllers.v1;

#if (useSwagger)
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/[controller]")]
#else
[ApiController]
[Route("api/v1/[controller]")]
#endif
public abstract class BaseApiController : ControllerBase
{
    /// <summary>Trace of the current request, logged by the controllers so the whole flow can be correlated.</summary>
    protected string CurrentTraceId()
    {
        return Activity.Current?.TraceId.ToString() ?? HttpContext.TraceIdentifier;
    }
}
