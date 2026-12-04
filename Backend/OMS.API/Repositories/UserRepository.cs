using Microsoft.EntityFrameworkCore;
using OMS.API.Data;
using OMS.API.Interfaces;
using OMS.API.Models;

namespace OMS.API.Repositories;

public class UserRepository : IUserRepository
{
    private readonly AppDbContext _context;

    public UserRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<User?> GetByUsernameAsync(string username)
    {
        return await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Username == username);
    }
}