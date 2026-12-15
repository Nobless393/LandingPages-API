namespace LandingPages.Application.Interfaces
{
    public interface ICurrentUser
    {
        string? Id { get; }

        Guid? UserId { get; }

        string? Name { get; }

        bool IsInRole(string role);

        /// <summary>Admin o Manager: pueden ver y gestionar todos los leads.</summary>
        bool IsSupervisor { get; }
    }
}
