using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Application.Interfaces;
using LandingPages.Contracts.Leads.Errors;
using LandingPages.Domain.Common.Result;
using LandingPages.Domain.Identities;
using LandingPages.Domain.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LandingPages.Application.Feature.Leads
{
    public class AssignUserToLeadCommandHandler(
        ILeadRepository leadRepository,
        UserManager<User> userManager,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser) : ICommandHandler<AssignUserToLeadCommand, string>
    {
        public async Task<Result<string>> Handle(AssignUserToLeadCommand command, CancellationToken cancellationToken)
        {
            var request = command.Request;

            var lead = await leadRepository
                .FindAsQueryable(l => l.Id == request.LeadId)
                .FirstOrDefaultAsync(cancellationToken);

            if (lead is null)
                return LeadErrors.LeadNotFound;

            // Solo se asigna a usuarios activos que trabajan en la campaña del lead.
            var userCanTakeLead = await userManager.Users.AnyAsync(u =>
                u.Id == request.UserId
                && u.IsActive
                && (lead.CampaignId == null || u.UserCampaigns.Any(uc => uc.CampaignId == lead.CampaignId)),
                cancellationToken);

            if (!userCanTakeLead)
                return LeadErrors.UserNotAssignable;

            lead.AssignedTo = request.UserId;
            lead.LastModified = DateTimeOffset.UtcNow;
            lead.LastModifiedBy = currentUser.Id;

            await unitOfWork.SaveChangesAsync(cancellationToken);

            return Result.Success("Asesor asignado correctamente al lead.");
        }
    }
}
