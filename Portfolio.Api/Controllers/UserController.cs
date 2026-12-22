using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Portfolio.Application.Commands.User.Create;
using Portfolio.Application.Commands.User.Delete;
using Portfolio.Application.Commands.User.Update.AssignUsersRole;
using Portfolio.Application.Commands.User.Update.EditUserProfile;
using Portfolio.Application.Commands.User.Update.UpdateUserRoles;
using Portfolio.Application.Common.Responses;
using Portfolio.Application.Dtos;
using Portfolio.Application.Queries.User;

namespace Portfolio.Api.Controllers;

/// <summary>
/// Handles user management operations.
/// </summary>
[Route("[controller]")]
[NonController]
[EnableRateLimiting("ManagementPolicy")]
public class UserController(IMediator mediator) : ControllerBase
{
    [HttpPost("Create")]
    [ProducesDefaultResponseType(typeof(ApiResponse))]
    public async Task<ActionResult<ApiResponse>> CreateUser(CreateUserCommand command)
    {
        await mediator.Send(command);

        return Ok(ApiResponseFactory.Success("User was created successfully.", HttpContext.TraceIdentifier));
    }

    [HttpGet("GetAll")]
    [ProducesDefaultResponseType(typeof(ApiResponse<List<UserResponseDto>>))]
    public async Task<ActionResult<List<UserResponseDto>>> GetAllUserAsync()
    {
        var userList = await mediator.Send(new GetUserQuery());

        return Ok(
            ApiResponseFactory.Success(userList, "All users retrieved successfully.", HttpContext.TraceIdentifier)
        );
    }

    [HttpDelete("Delete/{userId}")]
    [ProducesDefaultResponseType(typeof(ApiResponse))]
    public async Task<ActionResult<ApiResponse>> DeleteUser(string userId)
    {
        await mediator.Send(new DeleteUserCommand { Id = userId });

        return Ok(ApiResponseFactory.Success("User deleted successfully.", HttpContext.TraceIdentifier));
    }

    [HttpGet("GetUserDetails/{userId}")]
    [ProducesDefaultResponseType(typeof(ApiResponse<UserDetailsResponseDto>))]
    public async Task<ActionResult<UserDetailsResponseDto>> GetUserDetails(string userId)
    {
        var userDetails = await mediator.Send(new GetUserDetailsQuery(userId));

        return Ok(
            ApiResponseFactory.Success(userDetails, "User details retrieved successfully.", HttpContext.TraceIdentifier)
        );
    }

    [HttpGet("GetUserDetailsByUserName/{userName}")]
    [ProducesDefaultResponseType(typeof(ApiResponse<UserDetailsResponseDto>))]
    public async Task<ActionResult<UserDetailsResponseDto>> GetUserDetailsByUserName(string userName)
    {
        var userDetails = await mediator.Send(new GetUserDetailsByUserNameQuery(userName));

        return Ok(
            ApiResponseFactory.Success(userDetails, "User details retrieved successfully.", HttpContext.TraceIdentifier)
        );
    }

    [HttpPost("AssignRoles")]
    [ProducesDefaultResponseType(typeof(ApiResponse))]
    public async Task<ActionResult<ApiResponse>> AssignRoles(AssignUsersRoleCommand command)
    {
        await mediator.Send(command);

        return Ok(ApiResponseFactory.Success("Role assigned successfully.", HttpContext.TraceIdentifier));
    }

    [HttpPut("EditUserRoles")]
    [ProducesDefaultResponseType(typeof(ApiResponse))]
    public async Task<ActionResult<ApiResponse>> EditUserRoles(UpdateUserRolesCommand command)
    {
        await mediator.Send(command);

        return Ok(ApiResponseFactory.Success("User role edited successfully.", HttpContext.TraceIdentifier));
    }

    [HttpGet("GetAllUserDetails")]
    [ProducesDefaultResponseType(typeof(ApiResponse<UserDetailsResponseDto>))]
    public async Task<ActionResult<ApiResponse<UserDetailsResponseDto>>> GetAllUserDetails()
    {
        var userDetailsList = await mediator.Send(new GetAllUsersDetailsQuery());

        return Ok(
            ApiResponseFactory.Success(
                userDetailsList,
                "All user details retrieved successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    [HttpPut("EditUserProfile/{id}")]
    [ProducesDefaultResponseType(typeof(ApiResponse))]
    public async Task<ActionResult<ApiResponse>> EditUserProfile([FromBody] EditUserProfileCommand command)
    {
        await mediator.Send(command);

        return Ok(ApiResponseFactory.Success("User profile edited successfully.", HttpContext.TraceIdentifier));
    }
}
