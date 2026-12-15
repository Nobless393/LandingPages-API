using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Application.Interfaces;
using LandingPages.Contracts.Leads;
using LandingPages.Contracts.Leads.Errors;
using LandingPages.Contracts.LeadStatusHistories.Errors;
using LandingPages.Domain.Common.Result;
using LandingPages.Domain.Entities;
using LandingPages.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LandingPages.Application.Feature.Leads
{
    /// <summary>
    /// Edición completa de un lead (solo Admin y Manager). Si cambia el estado,
    /// se aplican las mismas reglas de transición que en el historial y se registra el cambio.
    /// </summary>
    public class UpdateLeadStatusCommandHandler(
        ILeadRepository leadRepository,
        ILeadStatusHistoryRepository leadStatusHistoryRepository,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser) : ICommandHandler<UpdateLeadStatusCommand, LeadResponse>
    {
        public async Task<Result<LeadResponse>> Handle(UpdateLeadStatusCommand request, CancellationToken cancellationToken)
        {
            var lead = await leadRepository
                .FindAsQueryable(l => l.Id == request.LeadId)
                .FirstOrDefaultAsync(cancellationToken);

            if (lead is null)
                return LeadErrors.LeadNotFound;

            var data = request.LeadRequest;
            var now = DateTimeOffset.UtcNow;

            if (data.ManagementLeadId != lead.ManagementLeadId)
            {
                if (!LeadStatus.Exists(data.ManagementLeadId))
                    return LeadHistoriesErrors.StatusNotFound;

                if (!LeadStatus.CanTransition(lead.ManagementLeadId, data.ManagementLeadId))
                    return LeadHistoriesErrors.InvalidStateTransition;

                leadStatusHistoryRepository.AddEntity(new LeadStatusHistory
                {
                    LeadId = lead.Id,
                    ManagementLeadId = data.ManagementLeadId,
                    Description = "Cambio de estado desde la edición del lead",
                    Created = now,
                    CreatedBy = currentUser.Id
                });

                lead.ManagementLeadId = data.ManagementLeadId;
            }

            lead.LandingId = data.LandingId;
            lead.CampaignId = data.CampaignId;
            lead.AssignedTo = data.AssignedTo;
            lead.ResponseDataJson = data.ResponseDataJson;
            lead.LastModifiedBy = currentUser.Id;
            lead.LastModified = now;

            await unitOfWork.SaveChangesAsync(cancellationToken);

            return new LeadResponse(
                lead.Id,
                lead.LandingId,
                lead.CampaignId,
                lead.AssignedTo,
                lead.ManagementLeadId,
                lead.ResponseDataJson,
                lead.ProductId);
        }
    }
}
