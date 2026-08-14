using AssetManagement.Application.Abstractions;
using AssetManagement.Contracts.AssetRequests;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace AssetManagement.Application.Services;


/// Handles the business rules for creating and
/// submitting asset requests.

public sealed class AssetRequestService
    : IAssetRequestService
{
    private readonly IAssetRequestRepository
        _assetRequestRepository;

    private readonly TimeProvider
        _timeProvider;

    public AssetRequestService(
        IAssetRequestRepository assetRequestRepository,
        TimeProvider timeProvider)
    {
        _assetRequestRepository =
            assetRequestRepository;

        _timeProvider =
            timeProvider;
    }

    public async Task<AssetRequestResponse> CreateAsync(
        CreateAssetRequestRequest request,
        string currentUserId,
        string employeeId,
        CancellationToken cancellationToken = default)
    {
        // Identity information must come from authenticated
        // claims, not from values supplied by the browser.
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            throw new ValidationException(
                "The authenticated application user ID is missing.");
        }

        if (string.IsNullOrWhiteSpace(employeeId))
        {
            throw new ValidationException(
                "The authenticated employee ID is missing.");
        }

    // Verify that the selected department exists
    // and is currently active.
    var department =
            await _assetRequestRepository
                .GetActiveDepartmentByIdAsync(
                    request.DepartmentId,
                    cancellationToken);

        if (department is null)
        {
            throw new ValidationException(
                "The selected department does not exist " +
                "or is inactive.");
        }

        // CategoryId arrives as an integer from the client.
        // This prevents undefined enum values such as 999.
        if (!Enum.IsDefined(
                typeof(AssetCategory),
                request.CategoryId))
        {
            throw new ValidationException(
                "The selected asset category is invalid.");
        }

        if (!Enum.IsDefined(
                typeof(RequestPriority),
                request.PriorityId))
        {
            throw new ValidationException(
                "The selected request priority is invalid.");
        }

        var category =
            (AssetCategory)request.CategoryId;

        var priority =
            (RequestPriority)request.PriorityId;

        var currentUtc =
            _timeProvider.GetUtcNow().UtcDateTime;

        var requestNumber =
            await GenerateRequestNumberAsync(
                currentUtc,
                cancellationToken);

        var assetRequest =
            new AssetRequest
            {
                RequestNumber =
                    requestNumber,

                RequestedByUserId =
                    currentUserId,

                EmployeeId =
                    employeeId,

                DepartmentId =
                    department.Id,

                Category =
                    category,

                PreferredModel =
                    NormalizeOptionalText(
                        request.PreferredModel),

                BusinessJustification =
                    request.BusinessJustification.Trim(),

                Priority =
                    priority,

                Status =
                    AssetRequestStatus.Draft,

                CurrentApprovalStage =
                    null,

                ReturnToStage =
                    null,

                SubmittedAtUtc =
                    null,

                AssignedAssetId =
                    null,

                AssignedAtUtc =
                    null,

                CreatedAtUtc =
                    currentUtc,

                UpdatedAtUtc =
                    null
            };

        // Every request starts with a Created audit record.
        assetRequest.AuditHistory.Add(
            new AssetRequestAudit
            {
                Action = "Created",
                OldStatus = null,
                NewStatus =
                    AssetRequestStatus.Draft,
                PerformedByUserId =
                    currentUserId,
                Details =
                    "Asset request created.",
                PerformedAtUtc =
                    currentUtc
            });

        if (request.SubmitForApproval)
        {
            await SubmitNewRequestAsync(
                assetRequest,
                department,
                currentUserId,
                currentUtc,
                cancellationToken);
        }

        // Adds the root request and all attached child records
        // to EF Core's change tracker.
        await _assetRequestRepository.AddAsync(
            assetRequest,
            cancellationToken);

        // Inserts the request, approvals, audits and notification
        // together as one database operation.
        await _assetRequestRepository.SaveChangesAsync(
            cancellationToken);

        return MapToResponse(
            assetRequest,
            department);
    }

    public async Task<AssetRequestResponse>
    ProcessApprovalAsync(
        int assetRequestId,
        AssetApprovalActionRequest action,
        string currentUserId,
        CancellationToken cancellationToken = default)
    {
        if (assetRequestId <= 0)
        {
            throw new ValidationException(
                "A valid asset request ID is required.");
        }

        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            throw new ValidationException(
                "The authenticated application user ID is missing.");
        }

        // The client sends an integer. Verify that it represents
        // a valid ApprovalDecision enum value.
        if (!Enum.IsDefined(
                typeof(ApprovalDecision),
                action.DecisionId))
        {
            throw new ValidationException(
                "The selected approval decision is invalid.");
        }

        var decision =
            (ApprovalDecision)action.DecisionId;

        // Pending represents no action and cannot be submitted.
        if (decision == ApprovalDecision.Pending)
        {
            throw new ValidationException(
                "Pending is not a valid approval action.");
        }

        var comments =
            NormalizeOptionalText(
                action.Comments);

        // Return and rejection must explain why the request
        // cannot proceed.
        if ((decision == ApprovalDecision.Returned ||
             decision == ApprovalDecision.Rejected) &&
            string.IsNullOrWhiteSpace(comments))
        {
            throw new ValidationException(
                "Comments are required when returning " +
                "or rejecting a request.");
        }

        // This query must return a tracked request because
        // the service will update it and its approval record.
        var assetRequest =
            await _assetRequestRepository
                .GetForApprovalAsync(
                    assetRequestId,
                    cancellationToken);

        if (assetRequest is null)
        {
            throw new KeyNotFoundException(
                $"Asset request {assetRequestId} was not found.");
        }

        if (assetRequest.CurrentApprovalStage is null)
        {
            throw new ValidationException(
                "This request is not waiting for approval.");
        }

        // Verify that the request status and current stage agree.
        ValidateCurrentApprovalState(
            assetRequest);

        var currentStage =
            assetRequest.CurrentApprovalStage.Value;

        var currentApproval =
            assetRequest.Approvals
                .SingleOrDefault(approval =>
                    approval.Stage == currentStage);

        if (currentApproval is null)
        {
            throw new InvalidOperationException(
                $"The {currentStage} approval record " +
                "was not found.");
        }

        // A user may act only on an approval assigned to them.
        if (!string.Equals(
                currentApproval.ApproverUserId,
                currentUserId,
                StringComparison.Ordinal))
        {
            throw new UnauthorizedAccessException(
                "This approval is assigned to another user.");
        }

        if (currentApproval.Decision !=
            ApprovalDecision.Pending)
        {
            throw new ValidationException(
                "This approval has already been actioned.");
        }

        // This prevents an employee from approving
        // their own asset request.
        if (string.Equals(
                assetRequest.RequestedByUserId,
                currentUserId,
                StringComparison.Ordinal))
        {
            throw new UnauthorizedAccessException(
                "You cannot approve your own asset request.");
        }

        var currentUtc =
            _timeProvider.GetUtcNow().UtcDateTime;

        var oldStatus =
            assetRequest.Status;

        // Save the approver's decision on the current stage.
        currentApproval.Decision =
            decision;

        currentApproval.Comments =
            comments;

        currentApproval.ActionedAtUtc =
            currentUtc;

        switch (decision)
        {
            case ApprovalDecision.Approved:
                ProcessApprovedDecision(
                    assetRequest,
                    currentStage,
                    currentUserId,
                    oldStatus,
                    comments,
                    currentUtc);
                break;

            case ApprovalDecision.Returned:
                ProcessReturnedDecision(
                    assetRequest,
                    currentStage,
                    currentUserId,
                    oldStatus,
                    comments!,
                    currentUtc);
                break;

            case ApprovalDecision.Rejected:
                ProcessRejectedDecision(
                    assetRequest,
                    currentStage,
                    currentUserId,
                    oldStatus,
                    comments!,
                    currentUtc);
                break;

            default:
                throw new ValidationException(
                    "The selected approval decision is unsupported.");
        }

        await _assetRequestRepository.SaveChangesAsync(
            cancellationToken);

        return MapToResponse(
            assetRequest,
            assetRequest.Department);
    }

    private async Task SubmitNewRequestAsync(
        AssetRequest assetRequest,
        Department department,
        string currentUserId,
        DateTime currentUtc,
        CancellationToken cancellationToken)
    {
        // Load the users configured to approve requests
        // for the selected department.
        var approvers =
            await _assetRequestRepository
                .GetActiveApproversAsync(
                    department.Id,
                    cancellationToken);

        var reportingManager =
            approvers.SingleOrDefault(
                approver =>
                    approver.Stage ==
                    ApprovalStage.ReportingManager);

        if (reportingManager is null)
        {
            throw new ValidationException(
                $"A Reporting Manager is not configured " +
                $"for the {department.Name} department.");
        }

        var lanManager =
            approvers.SingleOrDefault(
                approver =>
                    approver.Stage ==
                    ApprovalStage.LanManager);

        if (lanManager is null)
        {
            throw new ValidationException(
                $"A LAN Manager is not configured " +
                $"for the {department.Name} department.");
        }

        var oldStatus =
            assetRequest.Status;

        // Move the request from Draft into the first
        // approval stage.
        assetRequest.Status =
            AssetRequestStatus.PendingManagerApproval;

        assetRequest.CurrentApprovalStage =
            ApprovalStage.ReportingManager;

        assetRequest.SubmittedAtUtc =
            currentUtc;

        assetRequest.UpdatedAtUtc =
            currentUtc;

        // Create the Manager approval stage.
        assetRequest.Approvals.Add(
            new AssetApproval
            {
                Stage =
                    ApprovalStage.ReportingManager,

                Sequence = 1,

                ApproverUserId =
                    reportingManager.ApproverUserId,

                Decision =
                    ApprovalDecision.Pending,

                CreatedAtUtc =
                    currentUtc
            });

        // Create the LAN approval stage now, but it remains
        // pending until the Reporting Manager approves.
        assetRequest.Approvals.Add(
            new AssetApproval
            {
                Stage =
                    ApprovalStage.LanManager,

                Sequence = 2,

                ApproverUserId =
                    lanManager.ApproverUserId,

                Decision =
                    ApprovalDecision.Pending,

                CreatedAtUtc =
                    currentUtc
            });

        assetRequest.AuditHistory.Add(
            new AssetRequestAudit
            {
                Action = "Submitted",
                OldStatus =
                    oldStatus,

                NewStatus =
                    assetRequest.Status,

                PerformedByUserId =
                    currentUserId,

                Details =
                    "Request submitted for Reporting " +
                    "Manager approval.",

                PerformedAtUtc =
                    currentUtc
            });

        // Notify only the current approver.
        // The LAN Manager will be notified after
        // the Reporting Manager approves.
        assetRequest.Notifications.Add(
            new Notification
            {
                UserId =
                    reportingManager.ApproverUserId,

                Title =
                    "Asset request approval required",

                Message =
                    $"{assetRequest.RequestNumber} requires " +
                    "your approval.",

                IsRead =
                    false,

                CreatedAtUtc =
                    currentUtc
            });
    }

    private async Task<string> GenerateRequestNumberAsync(
        DateTime currentUtc,
        CancellationToken cancellationToken)
    {
        // A random suffix reduces the chance of two requests
        // receiving the same number concurrently.
        for (var attempt = 1;
             attempt <= 5;
             attempt++)
        {
            var randomSuffix =
                Guid.NewGuid()
                    .ToString("N")[..6]
                    .ToUpperInvariant();

            var requestNumber =
                $"AR-{currentUtc:yyyyMMdd}-{randomSuffix}";

            var alreadyExists =
                await _assetRequestRepository
                    .RequestNumberExistsAsync(
                        requestNumber,
                        cancellationToken);

            if (!alreadyExists)
            {
                return requestNumber;
            }
        }

        throw new InvalidOperationException(
            "A unique asset request number could not be generated.");
    }

    private static string? NormalizeOptionalText(
        string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }

    private static AssetRequestResponse MapToResponse(
        AssetRequest request,
        Department department)
    {
        return new AssetRequestResponse(
            request.Id,
            request.RequestNumber,
            request.RequestedByUserId,
            request.EmployeeId,
            request.DepartmentId,
            department.Code,
            department.Name,
            (int)request.Category,
            request.Category.ToString(),
            request.PreferredModel,
            request.BusinessJustification,
            (int)request.Priority,
            request.Priority.ToString(),
            (int)request.Status,
            request.Status.ToString(),
            request.CurrentApprovalStage is null
                ? null
                : (int)request.CurrentApprovalStage.Value,
            request.CurrentApprovalStage?.ToString(),
            request.SubmittedAtUtc,
            request.AssignedAssetId,
            request.AssignedAtUtc,
            request.CreatedAtUtc,
            request.UpdatedAtUtc);
    }

private static void ProcessApprovedDecision(
    AssetRequest assetRequest,
    ApprovalStage currentStage,
    string currentUserId,
    AssetRequestStatus oldStatus,
    string? comments,
    DateTime currentUtc)
{
    switch (currentStage)
    {
        case ApprovalStage.ReportingManager:
            {
                var lanApproval =
                    assetRequest.Approvals
                        .SingleOrDefault(approval =>
                            approval.Stage ==
                                ApprovalStage.LanManager);

                if (lanApproval is null)
                {
                    throw new InvalidOperationException(
                        "The LAN Manager approval record " +
                        "was not found.");
                }

                assetRequest.Status =
                    AssetRequestStatus.PendingLanApproval;

                assetRequest.CurrentApprovalStage =
                    ApprovalStage.LanManager;

                assetRequest.UpdatedAtUtc =
                    currentUtc;

                AddAudit(
                    assetRequest,
                    "ManagerApproved",
                    oldStatus,
                    assetRequest.Status,
                    currentUserId,
                    comments ??
                        "Approved by Reporting Manager.",
                    currentUtc);

                // The Manager has finished. Notify the LAN Manager,
                // who now owns the next stage.
                assetRequest.Notifications.Add(
                    new Notification
                    {
                        UserId =
                            lanApproval.ApproverUserId,

                        Title =
                            "LAN approval required",

                        Message =
                            $"{assetRequest.RequestNumber} " +
                            "requires your LAN approval.",

                        IsRead = false,

                        CreatedAtUtc =
                            currentUtc
                    });

                break;
            }

        case ApprovalStage.LanManager:
            {
                assetRequest.Status =
                    AssetRequestStatus.ReadyToAssign;

                assetRequest.CurrentApprovalStage =
                    ApprovalStage.AssetAdministrator;

                assetRequest.UpdatedAtUtc =
                    currentUtc;

                AddAudit(
                    assetRequest,
                    "LanApproved",
                    oldStatus,
                    assetRequest.Status,
                    currentUserId,
                    comments ??
                        "Approved by LAN Manager.",
                    currentUtc);

                // We have not configured the Asset Administrator
                // recipient yet. We will add that mapping before
                // implementing final asset assignment.
                break;
            }

        default:
            throw new ValidationException(
                $"Approval is not supported for " +
                $"the {currentStage} stage.");
    }
}

private static void ProcessReturnedDecision(
    AssetRequest assetRequest,
    ApprovalStage currentStage,
    string currentUserId,
    AssetRequestStatus oldStatus,
    string comments,
    DateTime currentUtc)
{
    assetRequest.Status =
        AssetRequestStatus.ReturnedForCorrection;

    // Remember where processing should continue
    // after the employee corrects and resubmits.
    assetRequest.ReturnToStage =
        currentStage;

    assetRequest.CurrentApprovalStage =
        null;

    assetRequest.UpdatedAtUtc =
        currentUtc;

    AddAudit(
        assetRequest,
        "Returned",
        oldStatus,
        assetRequest.Status,
        currentUserId,
        comments,
        currentUtc);

    assetRequest.Comments.Add(
        new AssetRequestComment
        {
            CreatedByUserId =
                currentUserId,

            Comment =
                comments,

            IsSystemComment =
                false,

            CreatedAtUtc =
                currentUtc
        });

    // Notify the employee who originally created the request.
    assetRequest.Notifications.Add(
        new Notification
        {
            UserId =
                assetRequest.RequestedByUserId,

            Title =
                "Asset request returned",

            Message =
                $"{assetRequest.RequestNumber} was returned " +
                "for correction. Review the comments.",

            IsRead =
                false,

            CreatedAtUtc =
                currentUtc
        });
}

private static void ProcessRejectedDecision(
    AssetRequest assetRequest,
    ApprovalStage currentStage,
    string currentUserId,
    AssetRequestStatus oldStatus,
    string comments,
    DateTime currentUtc)
{
    assetRequest.Status =
        AssetRequestStatus.Rejected;

    assetRequest.CurrentApprovalStage =
        null;

    assetRequest.ReturnToStage =
        null;

    assetRequest.UpdatedAtUtc =
        currentUtc;

    AddAudit(
        assetRequest,
        "Rejected",
        oldStatus,
        assetRequest.Status,
        currentUserId,
        comments,
        currentUtc);

    assetRequest.Comments.Add(
        new AssetRequestComment
        {
            CreatedByUserId =
                currentUserId,

            Comment =
                comments,

            IsSystemComment =
                false,

            CreatedAtUtc =
                currentUtc
        });

    assetRequest.Notifications.Add(
        new Notification
        {
            UserId =
                assetRequest.RequestedByUserId,

            Title =
                "Asset request rejected",

            Message =
                $"{assetRequest.RequestNumber} was rejected.",

            IsRead =
                false,

            CreatedAtUtc =
                currentUtc
        });
}

private static void AddAudit(
    AssetRequest assetRequest,
    string action,
    AssetRequestStatus oldStatus,
    AssetRequestStatus newStatus,
    string performedByUserId,
    string details,
    DateTime performedAtUtc)
{
    assetRequest.AuditHistory.Add(
        new AssetRequestAudit
        {
            Action =
                action,

            OldStatus =
                oldStatus,

            NewStatus =
                newStatus,

            PerformedByUserId =
                performedByUserId,

            Details =
                details,

            PerformedAtUtc =
                performedAtUtc
        });
}

private static void ValidateCurrentApprovalState(
    AssetRequest assetRequest)
{
    var isManagerStageValid =
        assetRequest.Status ==
            AssetRequestStatus.PendingManagerApproval &&
        assetRequest.CurrentApprovalStage ==
            ApprovalStage.ReportingManager;

    var isLanStageValid =
        assetRequest.Status ==
            AssetRequestStatus.PendingLanApproval &&
        assetRequest.CurrentApprovalStage ==
            ApprovalStage.LanManager;

    if (!isManagerStageValid &&
        !isLanStageValid)
    {
        throw new ValidationException(
            "The request status and approval stage " +
            "are not in a valid approval state.");
    }
}
}