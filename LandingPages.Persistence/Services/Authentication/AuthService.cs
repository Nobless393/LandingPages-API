using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using LandingPages.Application.Interfaces;
using LandingPages.Contracts.Campaigns;
using LandingPages.Contracts.Campaigns.Errors;
using LandingPages.Contracts.Common.Constants;
using LandingPages.Contracts.Product;
using LandingPages.Contracts.Roles;
using LandingPages.Contracts.Settings;
using LandingPages.Contracts.Users;
using LandingPages.Contracts.Users.Auth;
using LandingPages.Domain.Common.Result;
using LandingPages.Domain.Identities;
using LandingPages.Domain.Identities.Errors;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace LandingPages.Persistence.Services.Authentication
{
    public class AuthService(
        ApplicationDbContext context,
        IOptions<JwtSettings> jwtSettings,
        UserManager<User> userManager,
        ICurrentUser currentUser,
        TimeProvider timeProvider) : IAuthService
    {
        private readonly ApplicationDbContext _context = context;
        private readonly JwtSettings _jwtSettings = jwtSettings.Value;
        private readonly UserManager<User> _userManager = userManager;
        private readonly ICurrentUser _currentUser = currentUser;
        private readonly TimeProvider _timeProvider = timeProvider;

        private DateTime UtcNow => _timeProvider.GetUtcNow().UtcDateTime;

        public async Task<Result<AuthResponse>> Login(AuthRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.UserName) || string.IsNullOrWhiteSpace(request.Password))
                return AuthErrors.InvalidCredentials;

            var user = await FindUserWithTokensAsync(u => u.NormalizedUserName == _userManager.NormalizeName(request.UserName));

            if (user is null)
                return AuthErrors.InvalidCredentials;

            if (await _userManager.IsLockedOutAsync(user))
                return AuthErrors.AccountLocked;

            if (!await _userManager.CheckPasswordAsync(user, request.Password))
            {
                await _userManager.AccessFailedAsync(user);
                return AuthErrors.InvalidCredentials;
            }

            // Se comprueba después de la contraseña para no revelar qué cuentas existen.
            if (!user.IsActive)
                return AuthErrors.InvalidCredentials;

            await _userManager.ResetAccessFailedCountAsync(user);

            return await IssueTokensAsync(user);
        }

        public async Task<Result<AuthResponse>> RefreshToken(RefreshTokenRequest request)
        {
            var identity = await GetIdentityFromExpiredTokenAsync(request.AccessToken);
            var userIdValue = identity?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!Guid.TryParse(userIdValue, out var userId))
                return AuthErrors.InvalidRefreshToken;

            var user = await FindUserWithTokensAsync(u => u.Id == userId);

            if (user is null || !user.IsActive || await _userManager.IsLockedOutAsync(user)
                || !user.IsValidRefreshToken(Hash(request.RefreshToken), UtcNow))
            {
                return AuthErrors.InvalidRefreshToken;
            }

            return await IssueTokensAsync(user);
        }

        public async Task<Result> ChangePassword(ChangePasswordRequest request)
        {
            if (_currentUser.UserId is not Guid userId)
                return AuthErrors.NotAuthenticated;

            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user is null)
                return AuthErrors.UserNotFound;

            var result = await _userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
            if (!result.Succeeded)
                return Error.BadRequest(string.Join(" ", result.Errors.Select(e => e.Description)));

            return Result.Success();
        }

        public async Task<Result<RegisterUserResponse>> DomainRegister(DomainRegisterRequest request)
        {
            // Primero el permiso: un manager que intenta crear otro rol recibe 403 sin más detalles.
            var role = await _context.Roles.FirstOrDefaultAsync(r => r.Id == request.RoleId);
            if (role is null)
                return AuthErrors.RoleNotFound;

            if (!CanAssignRole(role.Name))
                return AuthErrors.ManagerCanOnlyManageAgents;

            var duplicateError = await CheckDuplicatesAsync(request.UserName, request.Email, excludeUserId: null);
            if (duplicateError is not null)
                return duplicateError;

            var campaignIds = (request.CampaignIds ?? []).Where(id => id > 0).Distinct().ToList();
            if (campaignIds.Count > 0)
            {
                var validCount = await _context.Campaigns.CountAsync(c => campaignIds.Contains(c.Id));
                if (validCount != campaignIds.Count)
                    return CampaignErrors.CampaignNotFound;
            }

            var user = new User
            {
                Names = request.Names,
                LastNames = request.LastNames,
                UserName = request.UserName,
                Email = request.Email,
                EmailConfirmed = false,
                LockoutEnabled = true,
                IsActive = true
            };

            var temporaryPassword = GenerateTemporaryPassword();

            await using var transaction = await _context.Database.BeginTransactionAsync();

            var result = await _userManager.CreateAsync(user, temporaryPassword);
            if (!result.Succeeded)
                return Error.BadRequest(string.Join(" ", result.Errors.Select(e => e.Description)));

            var roleResult = await _userManager.AddToRoleAsync(user, role.Name!);
            if (!roleResult.Succeeded)
                return Error.BadRequest(string.Join(" ", roleResult.Errors.Select(e => e.Description)));

            if (campaignIds.Count > 0)
            {
                _context.UserCampaign.AddRange(campaignIds.Select(campaignId => new UserCampaign
                {
                    UserId = user.Id,
                    CampaignId = campaignId
                }));
                await _context.SaveChangesAsync();
            }

            await transaction.CommitAsync();

            return new RegisterUserResponse(user.Id, user.UserName!, temporaryPassword);
        }

        public async Task<Result<List<UserResponse>>> GetAllUsers()
        {
            var users = await _context.Users
                .AsNoTracking()
                .Include(u => u.UserRoles)
                    .ThenInclude(ur => ur.Role)
                .Include(u => u.Tokens)
                .Include(u => u.UserCampaigns)
                    .ThenInclude(uc => uc.Campaign)
                        .ThenInclude(c => c.ProductCampaigns)
                            .ThenInclude(pc => pc.Product)
                .AsSplitQuery()
                .ToListAsync();

            var response = users.Select(user => new UserResponse(
                user.Id,
                user.Names,
                user.LastNames,
                user.UserName!,
                user.Email!,
                user.Tokens.FirstOrDefault(t => t.Name == UserToken.RefreshTokenName)?.ExpiryTime,
                user.UserRoles.Select(ur => new RoleName(ur.Role.Name!)).ToList(),
                user.IsActive,
                user.UserCampaigns.Select(uc =>
                {
                    var productCampaign = uc.Campaign.ProductCampaigns.FirstOrDefault();
                    return new CampaignDto(
                        uc.Campaign.Id,
                        uc.Campaign.Name,
                        uc.Campaign.IsActive,
                        productCampaign != null
                            ? new ProductVm(productCampaign.ProductId, productCampaign.Product.Name)
                            : null);
                }).ToList()
            )).ToList();

            return Result.Success(response);
        }

        public async Task<Result<List<RoleResponse>>> GetAllRoles()
        {
            var roles = await _context.Roles
                .AsNoTracking()
                .OrderBy(r => r.Name)
                .Select(role => new RoleResponse(role.Id, role.Name!))
                .ToListAsync();

            return Result.Success(roles);
        }

        public async Task<Result<UpdateUserResponse>> UpdateUser(UpdateUserRequest request)
        {
            var user = await _userManager.Users
                .Include(u => u.UserRoles)
                .FirstOrDefaultAsync(u => u.Id == request.UserId);

            if (user is null)
                return AuthErrors.UserNotFound;

            var role = await _context.Roles.FindAsync(request.RoleId);
            if (role is null)
                return AuthErrors.RoleNotFound;

            // Un manager solo toca a quien ya es Agent, y solo puede dejarlo como Agent.
            if (!_currentUser.IsInRole(Roles.Admin))
            {
                var currentRoles = await _userManager.GetRolesAsync(user);
                var targetIsOnlyAgent = currentRoles.Count > 0 && currentRoles.All(r => r == Roles.Agent);
                if (!targetIsOnlyAgent || !CanAssignRole(role.Name))
                    return AuthErrors.ManagerCanOnlyManageAgents;
            }

            // El sistema nunca se queda sin un Admin activo (si no, nadie podría volver a gestionar usuarios).
            var losesAdmin = role.Name != Roles.Admin || !request.IsActive;
            if (losesAdmin && await _userManager.IsInRoleAsync(user, Roles.Admin))
            {
                var otherActiveAdmins = (await _userManager.GetUsersInRoleAsync(Roles.Admin))
                    .Count(u => u.Id != user.Id && u.IsActive);
                if (otherActiveAdmins == 0)
                    return AuthErrors.LastActiveAdmin;
            }

            var duplicateError = await CheckDuplicatesAsync(request.UserName, request.Email, excludeUserId: user.Id);
            if (duplicateError is not null)
                return duplicateError;

            var requestedCampaignIds = (request.CampaignIds ?? []).Where(id => id > 0).Distinct().ToList();
            if (requestedCampaignIds.Count > 0)
            {
                var validCount = await _context.Campaigns.CountAsync(c => requestedCampaignIds.Contains(c.Id));
                if (validCount != requestedCampaignIds.Count)
                    return CampaignErrors.CampaignNotFound;
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();

            // UserManager mantiene sincronizados NormalizedUserName / NormalizedEmail y el SecurityStamp.
            user.Names = request.Name;
            user.LastNames = request.LastName;
            user.IsActive = request.IsActive;

            var identityResults = new List<IdentityResult>
            {
                await _userManager.SetUserNameAsync(user, request.UserName),
                await _userManager.SetEmailAsync(user, request.Email)
            };

            var failed = identityResults.FirstOrDefault(r => !r.Succeeded);
            if (failed is not null)
                return Error.BadRequest(string.Join(" ", failed.Errors.Select(e => e.Description)));

            user.UserRoles.Clear();
            user.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = role.Id });

            // null = no tocar las campañas; lista vacía = quitarlas todas.
            List<int> newlyAssignedCampaigns = [];
            if (request.CampaignIds is not null)
            {
                var existing = await _context.UserCampaign
                    .Where(uc => uc.UserId == user.Id)
                    .ToListAsync();

                _context.UserCampaign.RemoveRange(existing.Where(uc => !requestedCampaignIds.Contains(uc.CampaignId)));

                newlyAssignedCampaigns = requestedCampaignIds
                    .Where(id => existing.All(uc => uc.CampaignId != id))
                    .ToList();

                _context.UserCampaign.AddRange(newlyAssignedCampaigns.Select(campaignId => new UserCampaign
                {
                    UserId = user.Id,
                    CampaignId = campaignId
                }));
            }

            var updateResult = await _userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
                return Error.BadRequest(string.Join(" ", updateResult.Errors.Select(e => e.Description)));

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return new UpdateUserResponse(
                UserId: user.Id,
                RoleId: role.Id,
                Email: user.Email!,
                Name: user.Names,
                LastName: user.LastNames,
                UserName: user.UserName!,
                NewlyAssignedCampaigns: newlyAssignedCampaigns);
        }

        /// <summary>El Admin asigna cualquier rol; el resto (un Manager) solo el de Agent.</summary>
        private bool CanAssignRole(string? roleName)
            => _currentUser.IsInRole(Roles.Admin) || roleName == Roles.Agent;

        private Task<User?> FindUserWithTokensAsync(System.Linq.Expressions.Expression<Func<User, bool>> predicate)
            => _context.Users
                .Include(u => u.Tokens)
                .FirstOrDefaultAsync(predicate);

        private async Task<Error?> CheckDuplicatesAsync(string userName, string email, Guid? excludeUserId)
        {
            var normalizedUserName = _userManager.NormalizeName(userName);
            var normalizedEmail = _userManager.NormalizeEmail(email);

            var duplicated = await _context.Users
                .AsNoTracking()
                .Where(u => u.Id != excludeUserId
                    && (u.NormalizedUserName == normalizedUserName || u.NormalizedEmail == normalizedEmail))
                .Select(u => new { u.NormalizedUserName, u.NormalizedEmail })
                .FirstOrDefaultAsync();

            if (duplicated is null)
                return null;

            return duplicated.NormalizedUserName == normalizedUserName
                ? AuthErrors.UserNameAlreadyExist
                : AuthErrors.EmailAlreadyExist;
        }

        private async Task<Result<AuthResponse>> IssueTokensAsync(User user)
        {
            var userRoles = (await _userManager.GetRolesAsync(user)).ToList();

            var roleIds = await _context.Roles
                .Where(r => userRoles.Contains(r.Name!))
                .Select(r => r.Id)
                .ToListAsync();

            var permissionsByModule = await _context.RolePermissions
                .AsNoTracking()
                .Where(rp => roleIds.Contains(rp.RoleId) && rp.State)
                .Select(rp => new { Module = rp.Module.Name, Permission = rp.Permission.Name })
                .ToListAsync();

            var permissions = permissionsByModule
                .GroupBy(p => p.Module)
                .Select(group => new ModulePermission(
                    ModuleName: group.Key,
                    Actions: group.Select(p => p.Permission).Distinct().ToList()))
                .ToList();

            var refreshToken = CreateRefreshToken();
            user.SetRefreshToken(Hash(refreshToken), UtcNow.AddMinutes(_jwtSettings.RefreshTokenValidityInMinutes!.Value));
            await _context.SaveChangesAsync();

            var accessToken = GenerateAccessToken(user, userRoles);

            return new AuthResponse(
                UserId: user.Id,
                Name: user.Names,
                LastName: user.LastNames,
                UserName: user.UserName!,
                Email: user.Email!,
                AccessToken: accessToken,
                RefreshToken: refreshToken,
                ExpiresIn: _jwtSettings.TokenValidityInMinutes!.Value * 60L,
                Roles: userRoles.Select(r => new RoleName(r)).ToList(),
                Permissions: permissions);
        }

        private string GenerateAccessToken(User user, IEnumerable<string> roles)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.Name, user.UserName!),
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };
            claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

            var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.Secret!));

            var descriptor = new SecurityTokenDescriptor
            {
                Issuer = _jwtSettings.ValidIssuer,
                Audience = _jwtSettings.ValidAudience,
                Subject = new ClaimsIdentity(claims),
                NotBefore = UtcNow,
                IssuedAt = UtcNow,
                Expires = UtcNow.AddMinutes(_jwtSettings.TokenValidityInMinutes!.Value),
                SigningCredentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256)
            };

            return new JsonWebTokenHandler().CreateToken(descriptor);
        }

        private async Task<ClaimsIdentity?> GetIdentityFromExpiredTokenAsync(string? token)
        {
            if (string.IsNullOrWhiteSpace(token))
                return null;

            // Se valida firma, emisor y audiencia, pero no la caducidad: el access token ya puede haber expirado.
            var parameters = JwtTokenParameters.Create(_jwtSettings, validateLifetime: false);
            var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, parameters);
            return result.IsValid ? result.ClaimsIdentity : null;
        }

        private static string CreateRefreshToken()
            => Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

        private static string Hash(string value)
            => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

        private static string GenerateTemporaryPassword()
        {
            // Cumple la política de Identity: mayúscula, minúscula, dígito y símbolo.
            var random = Convert.ToBase64String(RandomNumberGenerator.GetBytes(12))
                .Replace("+", "x").Replace("/", "y").Replace("=", string.Empty);
            return $"Tmp-{random}7a!";
        }
    }
}
