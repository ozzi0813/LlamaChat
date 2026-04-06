using BlazorFrontend.Models;

namespace BlazorFrontend.Services
{
    public interface IContactService
    {
        Task<ApiResponse> AddContactAsync(AddContactRequest request);
        Task<List<ContactResponse>> GetMyContactsAsync();
        Task<ApiResponse> RemoveContactAsync(string contactUserId);
        Task<List<ContactSearchResponse>> SearchUsersAsync(string searchTerm);
    }
}