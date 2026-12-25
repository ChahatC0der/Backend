using SchoolERP.Application.Features.Rbac.DTOs;

namespace SchoolERP.Application.Features.Auth.DTOs;

public record LoginRequest(string Email, string Password);
public record LoginResponse(string Token, UserResponse User);

public record GetMeResponse(
    UserContextDto User,
    TenantDto Tenant,
    List<BranchDto> Branches,
    List<RoleDto> Roles,
    List<string> Permissions,
    ScopesDto Scopes
);

public class UserContextDto
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public Guid TenantId { get; set; }
    public Guid? DefaultBranchId { get; set; }
    public bool IsPlatformAdmin { get; set; }
    public int PermissionsVersion { get; set; }
}

public class TenantDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Subdomain { get; set; } = string.Empty;
    public string? LogoUrl { get; set; }
    public string? FaviconUrl { get; set; }
    public string Plan { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Currency { get; set; } = "INR";
    public string TimeZone { get; set; } = "India Standard Time";
}

public class BranchDto
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public bool IsDefault { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class RoleDto
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? BaseRoleCode { get; set; }
}

public class PermissionDto
{
    public string Key { get; set; } = string.Empty;
}

public class ScopeDto
{
    public string ScopeType { get; set; } = string.Empty;
    public string ScopeValue { get; set; } = string.Empty;
}

public record ScopesDto(
    List<string> Branches,
    List<string> Classes,
    List<string> Students,
    List<string> TransportRoutes
);