using AssetManagement.Application.Abstractions;
using AssetManagement.Application.Authorization;
using AssetManagement.Application.Exceptions;
using AssetManagement.Contracts.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Identity;

public sealed class UserManagementService
    : IUserManagementService
{
    private readonly UserManager<ApplicationUser>
        _userManager;

    public UserManagementService(
        UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<IReadOnlyList<UserResponse>>
        GetAllAsync(
            CancellationToken cancellationToken = default)
    {
        var users =
            await _userManager.Users
                .AsNoTracking()
                .OrderBy(user => user.FirstName)
                .ThenBy(user => user.LastName)
                .ToListAsync(cancellationToken);

        var responses =
            new List<UserResponse>();

        foreach (ApplicationUser user in users)
        {
            responses.Add(
                await CreateResponseAsync(user));
        }

        return responses;
    }

    public async Task<UserResponse> UpdateRolesAsync(
        string userId,
        UpdateUserRolesRequest request,
        CancellationToken cancellationToken = default)
    {
        var user =
            await _userManager.FindByIdAsync(
                userId);

        if (user is null)
        {
            throw new NotFoundException(
                $"User with ID '{userId}' was not found.");
        }

        List<string> requestedRoles =
            request.Roles
                .Where(role =>
                    !string.IsNullOrWhiteSpace(role))
                .Select(role => role.Trim())
                .Distinct(
                    StringComparer.OrdinalIgnoreCase)
                .ToList();

        if (requestedRoles.Count == 0)
        {
            throw new IdentityValidationException(
                new List<string>
                {
                    "Select at least one role."
                });
        }

        List<string> invalidRoles =
            requestedRoles
                .Where(role =>
                    !AppRoles.All.Contains(
                        role,
                        StringComparer.OrdinalIgnoreCase))
                .ToList();

        if (invalidRoles.Count > 0)
        {
            throw new IdentityValidationException(
                new List<string>
                {
                    $"Invalid roles: {string.Join(", ", invalidRoles)}."
                });
        }

        var currentRoles =
            await _userManager.GetRolesAsync(user);

        List<string> rolesToRemove =
            currentRoles
                .Except(
                    requestedRoles,
                    StringComparer.OrdinalIgnoreCase)
                .ToList();

        List<string> rolesToAdd =
            requestedRoles
                .Except(
                    currentRoles,
                    StringComparer.OrdinalIgnoreCase)
                .ToList();

        if (rolesToRemove.Count > 0)
        {
            IdentityResult removeResult =
                await _userManager
                    .RemoveFromRolesAsync(
                        user,
                        rolesToRemove);

            EnsureSucceeded(
                removeResult,
                "removing user roles");
        }

        if (rolesToAdd.Count > 0)
        {
            IdentityResult addResult =
                await _userManager
                    .AddToRolesAsync(
                        user,
                        rolesToAdd);

            EnsureSucceeded(
                addResult,
                "adding user roles");
        }

        return await CreateResponseAsync(user);
    }

    private async Task<UserResponse>
        CreateResponseAsync(
            ApplicationUser user)
    {
        var roles =
            await _userManager.GetRolesAsync(user);

        return new UserResponse
        {
            UserId = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email!,
            IsActive = user.IsActive,
            Roles = roles
                .OrderBy(role => role)
                .ToList()
        };
    }

    private static void EnsureSucceeded(
        IdentityResult result,
        string operation)
    {
        if (result.Succeeded)
        {
            return;
        }

        List<string> errors =
            result.Errors
                .Select(error =>
                    error.Description)
                .ToList();

        errors.Insert(
            0,
            $"An error occurred while {operation}.");

        throw new IdentityValidationException(
            errors);
    }

    public async Task<
    IReadOnlyList<AssignableUserResponse>>
    GetAssignableUsersAsync(
        CancellationToken cancellationToken = default)
    {
        return await _userManager.Users
            .AsNoTracking()
            .Where(user => user.IsActive)
            .OrderBy(user => user.FirstName)
            .ThenBy(user => user.LastName)
            .Select(user =>
                new AssignableUserResponse
                {
                    UserId = user.Id,

                    FullName =
                        user.FirstName + " " +
                        user.LastName,

                    Email = user.Email!
                })
            .ToListAsync(cancellationToken);
    }
}