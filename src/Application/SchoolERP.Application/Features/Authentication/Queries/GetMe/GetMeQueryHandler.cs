using MediatR;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Features.Auth.DTOs;
using SchoolERP.Domain.Shared.Results;

namespace SchoolERP.Application.Features.Auth.Queries.GetMe;

public class GetMeQueryHandler : IRequestHandler<GetMeQuery, Result<GetMeResponse>>
{
    private readonly IDapperRepository<UserContextDto> _userRepo;
    private readonly IDapperRepository<TenantDto> _tenantRepo;
    private readonly IDapperRepository<BranchDto> _branchRepo;
    private readonly IDapperRepository<RoleDto> _roleRepo;
    private readonly IDapperRepository<PermissionDto> _permRepo;
    private readonly IDapperRepository<ScopeDto> _scopeRepo;

    public GetMeQueryHandler(
        IDapperRepository<UserContextDto> userRepo,
        IDapperRepository<TenantDto> tenantRepo,
        IDapperRepository<BranchDto> branchRepo,
        IDapperRepository<RoleDto> roleRepo,
        IDapperRepository<PermissionDto> permRepo,
        IDapperRepository<ScopeDto> scopeRepo)
    {
        _userRepo = userRepo;
        _tenantRepo = tenantRepo;
        _branchRepo = branchRepo;
        _roleRepo = roleRepo;
        _permRepo = permRepo;
        _scopeRepo = scopeRepo;
    }

    public async Task<Result<GetMeResponse>> Handle(GetMeQuery request, CancellationToken cancellationToken)
    {
        var today = DateTime.UtcNow.Date;
        var parameters = new { UserId = request.UserId, Today = today };

        // 1. Fetch User Context
        const string userSql = @"
            SELECT 
                u.Id, 
                u.Name, 
                u.Email, 
                u.TenantId, 
                u.BranchId AS DefaultBranchId, 
                u.IsPlatformAdmin, 
                u.PermissionsVersion
            FROM dbo.Users u
            WHERE u.Id = @UserId 
              AND u.IsDeleted = 0 
              AND u.Status = 'active';";

        var user = (await _userRepo.ExecuteRawSqlAsync(userSql, parameters, cancellationToken)).FirstOrDefault();

        if (user is null)
            return Result.Failure<GetMeResponse>(Error.Unauthorized("User not found, deleted, or suspended."));

        // 2. Fetch Tenant Details
        const string tenantSql = @"
            SELECT 
                Id, Name, Code, Subdomain, LogoUrl, FaviconUrl,
                [Plan], Status, Currency, TimeZone
            FROM dbo.Tenants
            WHERE Id = @TenantId
              AND IsDeleted = 0;";

        var tenant = (await _tenantRepo.ExecuteRawSqlAsync(tenantSql, new { user.TenantId }, cancellationToken)).FirstOrDefault();

        if (tenant is null)
            return Result.Failure<GetMeResponse>(Error.Unauthorized("Tenant not found or deleted."));

        // 3. Fetch Active Branches for this Tenant
        const string branchSql = @"
            SELECT 
                Id, TenantId, Name, Code, Email, Phone, Address,
                CAST(ISNULL(IsDefault, 0) AS BIT) AS IsDefault,
                Status
            FROM dbo.Branches
            WHERE TenantId = @TenantId
              AND IsDeleted = 0
              AND Status = 'active'
            ORDER BY IsDefault DESC, Name ASC;";

        var branches = (await _branchRepo.ExecuteRawSqlAsync(branchSql, new { user.TenantId }, cancellationToken)).ToList();

        // 4. Fetch Active Roles
        const string rolesSql = @"
            SELECT DISTINCT 
                r.Id, 
                r.Name, 
                r.Code, 
                br.Code AS BaseRoleCode
            FROM dbo.UserRoles ur
            INNER JOIN dbo.Roles r ON ur.RoleId = r.Id
            LEFT JOIN dbo.Roles br ON r.BaseRoleId = br.Id
            WHERE ur.UserId = @UserId 
              AND ur.ValidFrom <= @Today 
              AND (ur.ValidTo IS NULL OR ur.ValidTo >= @Today)
              AND r.IsDeleted = 0;";

        var roles = (await _roleRepo.ExecuteRawSqlAsync(rolesSql, parameters, cancellationToken)).ToList();

        // 5. Fetch Flattened Permissions
        const string permSql = @"
            SELECT DISTINCT p.[Key]
            FROM dbo.UserRoles ur
            INNER JOIN dbo.RolePermissions rp ON ur.RoleId = rp.RoleId
            INNER JOIN dbo.Permissions p ON rp.PermissionId = p.Id
            WHERE ur.UserId = @UserId
              AND ur.ValidFrom <= @Today
              AND (ur.ValidTo IS NULL OR ur.ValidTo >= @Today)
              AND rp.IsDeleted = 0;";

        var perms = (await _permRepo.ExecuteRawSqlAsync(permSql, parameters, cancellationToken)).ToList();

        // 6. Fetch Scopes
        const string scopeSql = @"
            SELECT ScopeType, ScopeValue
            FROM dbo.UserRoles
            WHERE UserId = @UserId
              AND ValidFrom <= @Today
              AND (ValidTo IS NULL OR ValidTo >= @Today);";

        var scopeRows = (await _scopeRepo.ExecuteRawSqlAsync(scopeSql, parameters, cancellationToken)).ToList();

        var scopes = new ScopesDto([], [], [], []);

        foreach (var row in scopeRows)
        {
            switch (row.ScopeType.ToLowerInvariant())
            {
                case "branch":
                    scopes.Branches.Add(row.ScopeValue);
                    break;
                case "class":
                    scopes.Classes.Add(row.ScopeValue);
                    break;
                case "student":
                    scopes.Students.Add(row.ScopeValue);
                    break;
                case "transport_route":
                    scopes.TransportRoutes.Add(row.ScopeValue);
                    break;
            }
        }

        // 7. Super Admin wildcard
        var permissionKeys = perms.Select(p => p.Key).ToList();
        if (user.IsPlatformAdmin && !permissionKeys.Contains("*.*"))
        {
            permissionKeys.Add("*.*");
        }

        // 8. Build Response
        var response = new GetMeResponse(
            User: user,
            Tenant: tenant,
            Branches: branches,
            Roles: roles,
            Permissions: permissionKeys,
            Scopes: scopes
        );

        return Result.Success(response);
    }
}