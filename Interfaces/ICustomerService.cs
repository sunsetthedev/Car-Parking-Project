using SmartPark.Models.Business;
using SmartPark.ViewModels;

namespace Car_Parking_Project.Interfaces;

public interface ICustomerService
{
    Task<IReadOnlyList<Customer>> GetAllAsync(string? search = null);
    Task<PagedResult<Customer>> GetPagedAsync(string? search = null, int page = 1, int pageSize = 10);
    Task<Customer?> GetByIdAsync(int id);
    Task<Customer> CreateAsync(Customer customer);
    Task<bool> UpdateAsync(Customer customer);
    Task<bool> SoftDeleteAsync(int id);
}
