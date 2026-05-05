using HireMe.DomainModel.Base;
using HireMe.DomainModel.DTOs.RequestDTOs.Applications;
using HireMe.DomainModel.DTOs.ResponseDTOs.Applications;
using HireMe.DomainModel.Enums;
using HireMe.DomainModel.Filters;
using HireMe.Infrastructure.Contracts;
using HireMe.Persistence.Data.Context;
using HireMe.Persistence.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HireMe.BusinessLogic.Services;

/// <summary>
/// Service responsible for managing job applications throughout the recruitment process.
/// Handles application CRUD operations, status transitions, filtering, and validation.
/// </summary>
public partial class ApplicationService : IApplicationService
{
    private readonly HireMeDbContext _db;
    private readonly ILogger<ApplicationService> _logger;

    /// <summary>
    /// Initializes a new instance of the ApplicationService with database context and logger.
    /// </summary>
    /// <param name="db">The database context for data access.</param>
    /// <param name="logger">Logger for tracking operations and errors.</param>
    public ApplicationService(HireMeDbContext db, ILogger<ApplicationService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public IQueryable<ApplicationResponse> GetFiltered(BaseFilter<ApplicationFilter> filters)
    {
        var query = BuildFilteredQuery(filters);
        return ApplyMapping(query);
    }

    /// <summary>
    /// Retrieves all applications with optional filtering, searching, and pagination.
    /// </summary>
    /// <param name="filters">Filter criteria including free text search, pagination, and specific filters.</param>
    /// <returns>Queryable collection of application response DTOs.</returns>
    public IQueryable<ApplicationResponse> GetAll(BaseFilter<ApplicationFilter> filters)
    {
        _logger.LogInformation("Retrieving applications with filters: FreeTextSearch={Search}, Page={Page}, PageSize={PageSize}",
            filters.FreeTextSearch, filters.Page, filters.PageSize);

        var query = BuildFilteredQuery(filters);
        return ApplyMapping(ApplyPagination(query, filters.Page, filters.PageSize));
    }

    /// <summary>
    /// Retrieves a single application by its unique identifier.
    /// </summary>
    /// <param name="id">The unique identifier of the application.</param>
    /// <returns>Queryable collection containing the application or empty if not found.</returns>
    public IQueryable<ApplicationResponse> Get(int id)
    {
        _logger.LogDebug("Retrieving application with ID {ApplicationId}", id);
        return ApplyMapping(GetAllFromDatabase().Where(a => a.Id == id));
    }

    /// <summary>
    /// Creates a new job application for a candidate.
    /// </summary>
    /// <param name="dto">The application creation data transfer object.</param>
    /// <returns>The ID of the newly created application.</returns>
    /// <exception cref="InvalidOperationException">Thrown when application creation fails.</exception>
    public int Add(CreateApplicationRequest dto)
    {
        try
        {
            _logger.LogInformation("Creating application for candidate {CandidateId} to job position {JobPositionId}",
                dto.CandidateId, dto.JobPositionId);

            var application = new Application
            {
                CandidateId = dto.CandidateId,
                JobPositionId = dto.JobPositionId,
                Status = ApplicationStatus.Applied.ToString(),
                Source = dto.Source,
                EducationLevel = ResolveEducationLevel(dto.CandidateId, dto.EducationLevel),
                RelevantExperienceYears = dto.RelevantExperienceYears,
                AppliedAt = DateTime.Now
            };

            _db.Applications.Add(application);
            _db.SaveChanges();

            _logger.LogInformation("Successfully created application with ID {ApplicationId}", application.Id);
            return application.Id;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating application for candidate {CandidateId}", dto.CandidateId);
            throw new InvalidOperationException("Неуспешно създаване на кандидатура. Вижте вътрешното изключение за подробности.", ex);
        }
    }

    /// <summary>
    /// Updates the status of an application with validation of allowed status transitions.
    /// Implements the status transition validation algorithm from the thesis requirements.
    /// </summary>
    /// <param name="id">The unique identifier of the application.</param>
    /// <param name="dto">The status update data transfer object.</param>
    /// <returns>True if the update was successful, false if application not found.</returns>
    /// <exception cref="InvalidOperationException">Thrown when status transition is not valid.</exception>
    public bool UpdateStatus(int id, UpdateApplicationStatusRequest dto)
    {
        try
        {
            _logger.LogInformation("Updating status for application {ApplicationId} to {NewStatus}",
                id, dto.Status);

            var application = GetAllFromDatabase().Where(a => a.Id == id).SingleOrDefault();
            if (application is null)
            {
                _logger.LogWarning("Application {ApplicationId} not found for status update", id);
                return false;
            }

            var currentStatus = Enum.Parse<ApplicationStatus>(application.Status);
            var newStatus = dto.Status;

            // Validate status transition
            if (!IsValidStatusTransition(currentStatus, newStatus))
            {
                _logger.LogWarning("Invalid status transition from {CurrentStatus} to {NewStatus} for application {ApplicationId}",
                    currentStatus, newStatus, id);
                throw new InvalidOperationException(
                    $"Невалиден преход на статус от {currentStatus} към {newStatus}. " +
                    $"Валидни преходи: {string.Join(", ", GetValidNextStatuses(currentStatus))}");
            }

            if (RequiresReviewBeforeForwardProgress(currentStatus, newStatus))
            {
                var hasReview = _db.ApplicationReviews.Any(r => r.ApplicationId == id);
                if (!hasReview)
                {
                    _logger.LogWarning("Application {ApplicationId} cannot move from Interview to {NewStatus} without HR review",
                        id, newStatus);
                    throw new InvalidOperationException("Не може да преминете напред от статус 'Интервю' без поставено ревю от HR.");
                }

                var hasScheduledInterview = _db.Interviews.Any(i => i.ApplicationId == id);
                if (!hasScheduledInterview)
                {
                    _logger.LogWarning("Application {ApplicationId} cannot move from Interview to {NewStatus} without scheduled interview",
                        id, newStatus);
                    throw new InvalidOperationException("Не може да преминете напред от статус 'Интервю' без насрочено интервю.");
                }

                var hasCompletedInterview = _db.Interviews.Any(i => i.ApplicationId == id && i.CompletedAt.HasValue);
                if (!hasCompletedInterview)
                {
                    _logger.LogWarning("Application {ApplicationId} cannot move from Interview to {NewStatus} without completed interview",
                        id, newStatus);
                    throw new InvalidOperationException("Не може да преминете напред от статус 'Интервю' без отбелязано завършено интервю.");
                }
            }

            application.Status = newStatus.ToString();
            var result = _db.SaveChanges() > 0;

            if (result)
            {
                _logger.LogInformation("Successfully updated application {ApplicationId} status to {NewStatus}",
                    id, newStatus);
            }

            return result;
        }
        catch (InvalidOperationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating status for application {ApplicationId}", id);
            throw new InvalidOperationException("Неуспешно обновяване на статуса на кандидатурата. Вижте вътрешното изключение за подробности.", ex);
        }
    }

    /// <summary>
    /// Deletes an application from the system.
    /// </summary>
    /// <param name="id">The unique identifier of the application to delete.</param>
    /// <returns>True if deletion was successful, false if application not found.</returns>
    /// <exception cref="InvalidOperationException">Thrown when deletion fails.</exception>
    public bool Delete(int id)
    {
        try
        {
            _logger.LogInformation("Deleting application {ApplicationId}", id);

            var application = GetAllFromDatabase().Where(a => a.Id == id).SingleOrDefault();
            if (application is null)
            {
                _logger.LogWarning("Application {ApplicationId} not found for deletion", id);
                return false;
            }

            _db.Applications.Remove(application);
            var result = _db.SaveChanges() > 0;

            if (result)
            {
                _logger.LogInformation("Successfully deleted application {ApplicationId}", id);
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting application {ApplicationId}", id);
            throw new InvalidOperationException("Неуспешно изтриване на кандидатурата. Вижте вътрешното изключение за подробности.", ex);
        }
    }

}
