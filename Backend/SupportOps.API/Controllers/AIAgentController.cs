using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using SupportOps.Application.DTOs.AI;
using SupportOps.Application.Interfaces;

namespace SupportOps.API.Controllers;

[ApiController]
[Route("api/ai")]
[Authorize]
public class AIAgentController : ControllerBase
{
    private readonly IAIService _aiService;
    private readonly IAIAgentOrchestrator _aiAgentOrchestrator;

    public AIAgentController(
        IAIService aiService,
        IAIAgentOrchestrator aiAgentOrchestrator)
    {
        _aiService = aiService;
        _aiAgentOrchestrator = aiAgentOrchestrator;
    }

    [HttpPost("chat")]
    [Authorize(Roles = "Admin,SupportAgent")]
    public async Task<IActionResult> Chat(
        [FromBody] AIChatRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _aiService.GenerateResponseAsync(
            request.Message,
            cancellationToken);

        return Ok(new AIChatResponse
        {
            Response = result
        });
    }

    [HttpPost("agent")]
    [Authorize(Roles = "Admin,SupportAgent,Customer")]
    public async Task<IActionResult> Agent(
        [FromBody] AIChatRequest request,
        CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var role = User.FindFirstValue(ClaimTypes.Role);

        if (!int.TryParse(userIdClaim, out var userId) ||
            string.IsNullOrWhiteSpace(role))
        {
            return Unauthorized();
        }

        var result = await _aiAgentOrchestrator.ExecuteAsync(
            request.Message,
            userId,
            role,
            cancellationToken);

        return Ok(result);
    }
}