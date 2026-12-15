using LandingPages.Contracts.Roles;
using LandingPages.Contracts.Users;
using LandingPages.Contracts.Users.Auth;
using LandingPages.Domain.Common.Result;

namespace LandingPages.Application.Interfaces
{
    public interface IAuthService
    {
        Task<Result<AuthResponse>> Login(AuthRequest request);
        Task<Result<AuthResponse>> RefreshToken(RefreshTokenRequest request);
        Task<Result> ChangePassword(ChangePasswordRequest request);
        Task<Result<RegisterUserResponse>> DomainRegister(DomainRegisterRequest request);
        Task<Result<List<UserResponse>>> GetAllUsers();
        Task<Result<List<RoleResponse>>> GetAllRoles();
        Task<Result<UpdateUserResponse>> UpdateUser(UpdateUserRequest request);
    }
}
