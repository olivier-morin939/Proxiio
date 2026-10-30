using Entities;
using Entities.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ServiceContracts;
using ServiceContracts.DTO.Comunities;
using System.Data;

namespace Services;

public class ComunityMembersService : IComunityMembersService
{
    private readonly ApplicationDbContext _db;
    private readonly ILogger<ComunityMembersService>? _logger;
    public ComunityMembersService(ApplicationDbContext db, ILogger<ComunityMembersService>? logger = null) { _db = db; _logger = logger; }


    private void LogOperation(string method, string operation, string arguments)
    {
        _logger?.LogInformation("[+][{Method}] {Operation} reached.", method, operation);
        _logger?.LogInformation("[+][{Method}] {Operation} received arguments: {Arguments}.", method, operation, arguments);
    }

    public async Task<ComunityMemberResponse> AddComunityMember(AddComunityMemberRequest? request)
    {
        LogOperation("POST", nameof(AddComunityMember), $"Request:{request?.GetType().Name}, CommunityId:{request?.ComunityId}, UserId:{request?.UserId}");
        
        ArgumentNullException.ThrowIfNull(request);

       
        Helpers.HelpersValidation.ModelValidation(request);

        
        if (!await _db.Comunities.AnyAsync(c => c.Id == request.ComunityId))
            throw new ArgumentNullException(nameof(request.ComunityId));

        if (!await _db.Users.AnyAsync(u => u.UserId == request.UserId)) 
            throw new ArgumentNullException(nameof(request.UserId));

  
        if (await _db.ComunityMembers.AnyAsync(m => m.ComunityId == request.ComunityId && m.UserId == request.UserId))
            throw new DuplicateNameException("Member already exists in the community.");

        
        ComunityMember member = new ComunityMember { ComunityId = request.ComunityId, UserId = request.UserId, Role = request.Role };

        _db.ComunityMembers.Add(member);
        await _db.SaveChangesAsync();

       
        return member.ToComunityMemberResponse();
    }

    public async Task<List<ComunityMemberResponse>> GetComunityMembers(Guid comunityId)
    {
        LogOperation("GET", nameof(GetComunityMembers), $"CommunityId:{comunityId}");
        return (await _db.ComunityMembers.AsNoTracking().Where(m => m.ComunityId == comunityId).OrderBy(m => m.JoinedAt).ToListAsync()).Select(m => m.ToComunityMemberResponse()).ToList();
    }

    public async Task<bool> IsComunityMember(Guid comunityId, Guid userId)
    {
        LogOperation("GET", nameof(IsComunityMember), $"CommunityId:{comunityId}, UserId:{userId}");
        return await _db.ComunityMembers.AnyAsync(m => m.ComunityId == comunityId && m.UserId == userId);
    }

    public async Task<int> GetComunityMembersCount(Guid comunityId)
    {
        LogOperation("GET", nameof(GetComunityMembersCount), $"CommunityId:{comunityId}");
        return await _db.ComunityMembers.CountAsync(m => m.ComunityId == comunityId);
    }

    public async Task<bool> RemoveComunityMember(Guid comunityId, Guid userId)
    {
        LogOperation("POST", nameof(RemoveComunityMember), $"CommunityId:{comunityId}, UserId:{userId}");

        ComunityMember? member = await _db.ComunityMembers.FirstOrDefaultAsync(m => m.ComunityId == comunityId && m.UserId == userId); 
   
        if (member is null) 
            return false;

        _db.ComunityMembers.Remove(member);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<ComunityMemberResponse> UpdateComunityMember(UpdateComunityMemberRequest request)
    {
        LogOperation("POST", nameof(UpdateComunityMember), $"Request:{request?.GetType().Name}, CommunityId:{request?.ComunityId}, UserId:{request?.UserId}");
        ArgumentNullException.ThrowIfNull(request);

        Helpers.HelpersValidation.ModelValidation(request);

        ComunityMember member = await _db.ComunityMembers.FirstOrDefaultAsync(m => m.ComunityId == request.ComunityId && m.UserId == request.UserId) ?? throw new ArgumentNullException("Member not found");

        member.Role = request.Role;
        await _db.SaveChangesAsync();

        return member.ToComunityMemberResponse();
    }
}
