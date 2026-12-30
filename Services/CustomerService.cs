using Car_Parking_Project.Interfaces;
using Microsoft.EntityFrameworkCore;
using SmartPark.Data.Business;
using SmartPark.Models.Business;
using SmartPark.ViewModels;

namespace Car_Parking_Project.Services;

public class CustomerService : ICustomerService
{
    private readonly SmartParkBusinessDbContext _db;
    public CustomerService(SmartParkBusinessDbContext db) => _db = db;

    public async Task<IReadOnlyList<Customer>> GetAllAsync(string? search = null)
    {
        var query = _db.Customers.AsNoTracking().Include(x => x.Vehicles).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.MemberNumber.Contains(term) || x.CustomerName.Contains(term) ||
                                     x.PhoneNumber.Contains(term) || (x.Email != null && x.Email.Contains(term)));
        }
        return await query.OrderByDescending(x => x.CustomerId).ToListAsync();
    }

    public async Task<PagedResult<Customer>> GetPagedAsync(
        string? search = null,
        int page = 1,
        int pageSize = 10)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 5, 100);

        var query = _db.Customers
            .AsNoTracking()
            .Include(x => x.Vehicles)
            .Where(x => x.DeletedAt == null);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x =>
                x.MemberNumber.Contains(term) ||
                x.CustomerName.Contains(term) ||
                x.PhoneNumber.Contains(term) ||
                (x.Email != null && x.Email.Contains(term)));
        }

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(x => x.CustomerId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<Customer>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        };
    }

    public Task<Customer?> GetByIdAsync(int id) => _db.Customers.AsNoTracking()
        .Include(x => x.Vehicles).FirstOrDefaultAsync(x => x.CustomerId == id);

    public async Task<Customer> CreateAsync(Customer customer)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        customer.MemberNumber = $"TMP-{Guid.NewGuid():N}"[..30];
        customer.CreatedAt = DateTime.UtcNow;
        _db.Customers.Add(customer);
        await _db.SaveChangesAsync();
        customer.MemberNumber = $"SPK-{DateTime.UtcNow:yyyy}-{customer.CustomerId:D6}";
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return customer;
    }

    public async Task<bool> UpdateAsync(Customer customer)
    {
        var existing = await _db.Customers.FirstOrDefaultAsync(x => x.CustomerId == customer.CustomerId);
        if (existing == null) return false;
        existing.CustomerName = customer.CustomerName.Trim();
        existing.NRCNumber = customer.NRCNumber?.Trim();
        existing.PhoneNumber = customer.PhoneNumber.Trim();
        existing.Email = customer.Email?.Trim();
        existing.Address = customer.Address?.Trim();
        existing.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> SoftDeleteAsync(int id)
    {
        var existing = await _db.Customers.FirstOrDefaultAsync(x => x.CustomerId == id);
        if (existing == null) return false;
        existing.DeletedAt = DateTime.UtcNow;
        existing.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return true;
    }
}
