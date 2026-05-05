using BlazorFrontend.Models;

namespace BlazorFrontend.Services
{
    public interface IContactService
    {
        Task<ApiResponse<ContactResponse>> AddContactAsync(AddContactRequest request);
        Task<List<ContactResponse>> GetMyContactsAsync();
        Task<ApiResponse<object>> RemoveContactAsync(string contactUserId);
        Task<List<UserDto>> SearchUsersAsync(string searchTerm);
    }
}