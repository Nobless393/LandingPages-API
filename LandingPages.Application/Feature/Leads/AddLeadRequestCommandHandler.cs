using System.Net;
using System.Text;
using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Application.Interfaces;
using LandingPages.Contracts.Leads;
using LandingPages.Contracts.Leads.Errors;
using LandingPages.Domain.Common.Result;
using LandingPages.Domain.Entities;
using LandingPages.Domain.Identities;
using LandingPages.Domain.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;

namespace LandingPages.Application.Feature.Leads
{
    public class AddLeadRequestCommandHandler(
        ILeadRepository leadRepository,
        ICampaignRepository campaignRepository,
        ILandingRepository landingRepository,
        ILeadConsentRepository leadConsentRepository,
        ILeadStatusHistoryRepository leadStatusHistory,
        IProductCampaignRepository productCampaignRepository,
        IUnitOfWork unitOfWork,
        UserManager<User> userManager,
        IEmailSender emailSender,
        ILogger<AddLeadRequestCommandHandler> logger) : ICommandHandler<AddLeadRequestCommand, LeadResponse>
    {
        public async Task<Result<LeadResponse>> Handle(AddLeadRequestCommand request, CancellationToken cancellationToken)
        {
            var leadRequest = request.leadRequest;

            // El validador ya comprobó que es un objeto JSON válido.
            var formData = JObject.Parse(leadRequest.ResponseDataJson);

            var (landingId, campaignId) = await ResolveLandingAndCampaignAsync(leadRequest, cancellationToken);
            if (campaignId is null)
                return LeadErrors.CampaignNotResolved;

            var now = DateTimeOffset.UtcNow;

            // El formulario público no puede elegir asesor ni estado: siempre entra como "Nuevo" y sin asignar.
            var lead = new Lead
            {
                LandingId = landingId,
                CampaignId = campaignId,
                ManagementLeadId = LeadStatus.New,
                AssignedTo = null,
                ResponseDataJson = leadRequest.ResponseDataJson,
                ProductId = leadRequest.ProductId,
                Created = now
            };

            leadRepository.AddEntity(lead);

            if (leadRequest.HasAcceptedTerms)
            {
                leadConsentRepository.AddEntity(new LeadConsent
                {
                    LeadId = lead.Id,
                    IpAddress = request.IpAdress ?? "0.0.0.0",
                    AcceptedTerms = true,
                    ConsentDate = now,
                    Created = now
                });
            }

            leadStatusHistory.AddEntity(new LeadStatusHistory
            {
                LeadId = lead.Id,
                ManagementLeadId = lead.ManagementLeadId,
                Description = "Nuevo registro",
                Created = now
            });

            // El lead se guarda SIEMPRE, aunque la campaña aún no tenga asesores.
            await unitOfWork.SaveChangesAsync(cancellationToken);

            await NotifyAdvisorsAsync(campaignId.Value, formData, cancellationToken);

            return new LeadResponse(
                lead.Id,
                lead.LandingId,
                lead.CampaignId,
                lead.AssignedTo,
                lead.ManagementLeadId,
                lead.ResponseDataJson,
                lead.ProductId);
        }

        private async Task<(Guid? LandingId, int? CampaignId)> ResolveLandingAndCampaignAsync(
            LeadRequest leadRequest, CancellationToken cancellationToken)
        {
            // 1. Si llega la landing, manda la campaña de esa landing.
            if (leadRequest.LandingId is Guid landingId)
            {
                var landing = await landingRepository.FindAsQueryable(l => l.Id == landingId)
                    .Select(l => new { l.Id, l.CampaignId })
                    .FirstOrDefaultAsync(cancellationToken);

                return landing is null ? (null, null) : (landing.Id, landing.CampaignId);
            }

            // 2. Si llega la campaña, se comprueba que exista.
            if (leadRequest.CampaignId is int campaignId)
            {
                var exists = await campaignRepository.FindAsQueryable(c => c.Id == campaignId)
                    .AnyAsync(cancellationToken);
                return exists ? (null, campaignId) : (null, null);
            }

            // 3. Si solo llega el producto, se busca su campaña y su landing visible.
            if (leadRequest.ProductId is int productId)
            {
                int? productCampaignId = await productCampaignRepository
                    .FindAsQueryable(pc => pc.ProductId == productId)
                    .Select(pc => (int?)pc.CampaignId)
                    .FirstOrDefaultAsync(cancellationToken);

                if (productCampaignId is null)
                    return (null, null);

                var landingForCampaign = await landingRepository
                    .FindAsQueryable(l => l.CampaignId == productCampaignId && l.IsVisible)
                    .Select(l => (Guid?)l.Id)
                    .FirstOrDefaultAsync(cancellationToken);

                return (landingForCampaign, productCampaignId);
            }

            return (null, null);
        }

        private async Task NotifyAdvisorsAsync(int campaignId, JObject formData, CancellationToken cancellationToken)
        {
            var emails = await userManager.Users
                .Where(u => u.IsActive && u.Email != null && u.UserCampaigns.Any(uc => uc.CampaignId == campaignId))
                .Select(u => u.Email!)
                .ToListAsync(cancellationToken);

            if (emails.Count == 0)
            {
                logger.LogWarning("La campaña {CampaignId} no tiene asesores activos: el lead queda sin notificar.", campaignId);
                return;
            }

            var campaignName = await campaignRepository.FindAsQueryable(c => c.Id == campaignId)
                .Select(c => c.Name)
                .FirstOrDefaultAsync(cancellationToken) ?? string.Empty;

            var subject = $"Nuevo lead recibido - {campaignName}";
            await emailSender.SendAsync(emails, subject, BuildHtml(campaignName, formData), cancellationToken);
        }

        private static string BuildHtml(string campaignName, JObject formData)
        {
            var html = new StringBuilder();
            html.Append("<div style='font-family: Arial, sans-serif; font-size: 14px; line-height: 1.6; color: #333333;'>");
            html.Append($"<h2 style='color:#111111;'>Nuevo lead: {WebUtility.HtmlEncode(campaignName)}</h2>");

            foreach (var property in formData.Properties())
            {
                var name = WebUtility.HtmlEncode(property.Name);
                var value = WebUtility.HtmlEncode(property.Value?.ToString() ?? "N/A");
                html.Append($"<p><strong>{name}:</strong> {value}</p>");
            }

            html.Append("</div>");
            return html.ToString();
        }
    }
}
