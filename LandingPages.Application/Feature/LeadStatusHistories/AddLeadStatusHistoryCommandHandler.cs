using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Application.Common;
using LandingPages.Application.Interfaces;
using LandingPages.Contracts.Leads.Errors;
using LandingPages.Contracts.LeadStatusHistories.Errors;
using LandingPages.Domain.Common.Result;
using LandingPages.Domain.Entities;
using LandingPages.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LandingPages.Application.Feature.LeadStatusHistories
{
    public class AddLeadStatusHistoryCommandHandler(
        ILeadStatusHistoryRepository repository,
        ILeadRepository leadRepository,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser) : ICommandHandler<AddLeadStatusHistoryCommand, int>
    {
        public async Task<Result<int>> Handle(AddLeadStatusHistoryCommand request, CancellationToken cancellationToken)
        {
            var lead = await leadRepository
                .FindAsQueryable(src => src.Id == request.Request.LeadId)
                .FirstOrDefaultAsync(cancellationToken);

            if (lead is null)
                return LeadErrors.LeadNotFound;

            if (!LeadAccess.CanAccess(currentUser, lead))
                return LeadErrors.Forbidden;

            var newStatus = request.Request.ManagementLeadId;

            if (!LeadStatus.Exists(newStatus))
                return LeadHistoriesErrors.StatusNotFound;

            if (!LeadStatus.CanTransition(lead.ManagementLeadId, newStatus))
                return LeadHistoriesErrors.InvalidStateTransition;

            var now = DateTimeOffset.UtcNow;

            var history = new LeadStatusHistory
            {
                LeadId = lead.Id,
                ManagementLeadId = newStatus,
                Description = request.Request.Description,
                Created = now,
                CreatedBy = currentUser.Id
            };

            repository.AddEntity(history);

            lead.ManagementLeadId = newStatus;
            lead.LastModified = now;
            lead.LastModifiedBy = currentUser.Id;

            await unitOfWork.SaveChangesAsync(cancellationToken);

            return Result.Success(history.Id);
        }
    }
}
