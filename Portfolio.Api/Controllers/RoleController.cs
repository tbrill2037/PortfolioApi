using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Portfolio.Application.Commands.Role.Create;
using Portfolio.Application.Commands.Role.Delete;
using Portfolio.Application.Commands.Role.Update;
using Portfolio.Application.Common.Responses;
using Portfolio.Application.Dtos;
using Portfolio.Application.Queries.Role;

namespace Portfolio.Api.Controllers;

/// <summary>
/// Handles role management operations.
/// </summary>
[Route("[controller]")]
[NonController]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Admin,Management")]
[EnableRateLimiting("ManagementPolicy")]
public class RoleController(IMediator mediator) : ControllerBase
{
    [HttpPost("Create")]
    [ProducesDefaultResponseType(typeof(ApiResponse))]
    public async Task<ActionResult> CreateRoleAsync(RoleCreateCommand command)
    {
        await mediator.Send(command);

        return Ok(ApiResponseFactory.Success("Role was created successfully.", HttpContext.TraceIdentifier));
    }

    [HttpGet("GetAll")]
    [ProducesDefaultResponseType(typeof(ApiResponse<IList<RoleResponseDto>>))]
    public async Task<ActionResult<ApiResponse<IList<RoleResponseDto>>>> GetRoleAsync()
    {
        var roleList = await mediator.Send(new GetRoleQuery());

        return Ok(
            ApiResponseFactory.Success(roleList, "All roles retrieved successfully.", HttpContext.TraceIdentifier)
        );
    }

    [HttpGet("{id}")]
    [ProducesDefaultResponseType(typeof(ApiResponse<RoleResponseDto>))]
    public async Task<IActionResult> GetRoleByIdAsync(string id)
    {
        var role = await mediator.Send(new GetRoleByIdQuery(id));

        return Ok(ApiResponseFactory.Success(role, "Role returned successfully.", HttpContext.TraceIdentifier));
    }

    [HttpDelete("Delete/{id}")]
    [ProducesDefaultResponseType(typeof(ApiResponse))]
    public async Task<ActionResult<ApiResponse>> DeleteRoleAsync(string id)
    {
        await mediator.Send(new DeleteRoleCommand { RoleId = id });

        return Ok(ApiResponseFactory.Success("Role deleted successfully.", HttpContext.TraceIdentifier));
    }

    [HttpPut("Edit/{id}")]
    [ProducesDefaultResponseType(typeof(ApiResponse))]
    public async Task<ActionResult<ApiResponse>> EditRole([FromBody] UpdateRoleCommand command)
    {
        await mediator.Send(command);

        return Ok(ApiResponseFactory.Success("Role updated successfully.", HttpContext.TraceIdentifier));
    }
}
