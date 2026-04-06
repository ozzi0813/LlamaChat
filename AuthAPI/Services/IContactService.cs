using AuthAPI.Models;

namespace AuthAPI.Services
{
    public interface IContactService
    {
        Task<ApiResponse<ContactResponse>> AddContactAsync(string currentUserId, AddContactRequest request);
        Task<ApiResponse<List<ContactResponse>>> GetMyContactsAsync(string currentUserId);
        Task<ApiResponse<object>> RemoveContactAsync(string currentUserId, string contactUserId);
        Task<ApiResponse<List<ContactSearchResponse>>> SearchUsersAsync(string currentUserId, string searchTerm);
    }
}