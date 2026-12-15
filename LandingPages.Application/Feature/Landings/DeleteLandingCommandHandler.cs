using LandingPages.Application.Abstractions.Messaging;
using LandingPages.Application.Common;
using LandingPages.Application.Interfaces;
using LandingPages.Contracts.Landings.Errors;
using LandingPages.Domain.Common.Result;
using LandingPages.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LandingPages.Application.Feature.Landings
{
    public class DeleteLandingCommandHandler(
        ILandingRepository landingRepository,
        ILeadRepository leadRepository,
        IUnitOfWork unitOfWork) : ICommandHandler<DeleteLandingCommand>
    {
        public async Task<Result> Handle(DeleteLandingCommand request, CancellationToken cancellationToken)
        {
            var landing = await landingRepository
                .FindAsQueryable(x => x.Id == request.LandingId)
                .FirstOrDefaultAsync(cancellationToken);

            if (landing is null)
                return LandingErrors.LandingNotFound;

            // Los leads son datos de clientes: no se borra una landing que ya los tiene.
            var hasLeads = await leadRepository
                .FindAsQueryable(l => l.LandingId == landing.Id)
                .AnyAsync(cancellationToken);
            if (hasLeads)
                return LandingErrors.LandingHasLeads;

            var image = landing.Image;
            landingRepository.Delete(landing);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            LandingImageStorage.Delete(image);

            return Result.Success();
        }
    }
}
