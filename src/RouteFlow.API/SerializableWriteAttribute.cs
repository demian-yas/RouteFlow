using System.Data;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using RouteFlow.Infrastructure;

namespace RouteFlow.API;

// Keep reads that authorize a state transition in the same snapshot as its writes.
[AttributeUsage(AttributeTargets.Method)]
internal sealed class SerializableWriteAttribute : ActionFilterAttribute
{
    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var db = context.HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>();
        var ct = context.HttpContext.RequestAborted;
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var result = await next();
        if (result.Exception == null && !result.Canceled)
            await tx.CommitAsync(ct);
    }
}
