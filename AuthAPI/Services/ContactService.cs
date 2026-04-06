using AuthAPI.Models;
using AuthAPI.Data;
using Microsoft.AspNetCore.Identity; 
using Microsoft.EntityFrameworkCore;

namespace AuthAPI.Services
{
    public class ContactService : IContactService
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ContactService(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<ApiResponse<ContactResponse>> AddContactAsync(string currentUserId, AddContactRequest request)
        {
            try
            {
                if (currentUserId == request.ContactUserId)
                    return new ApiResponse<ContactResponse> { Success = false, Message = "Не можна додати себе до контактів" };

                var contactUser = await _userManager.FindByIdAsync(request.ContactUserId);
                if (contactUser == null)
                    return new ApiResponse<ContactResponse> { Success = false, Message = "Користувач не знайдений" };

                var existingContact = await _context.Contacts
                    .FirstOrDefaultAsync(c => c.OwnerUserId == currentUserId && c.ContactUserId == request.ContactUserId);

                if (existingContact != null)
                    return new ApiResponse<ContactResponse> { Success = false, Message = "Користувач вже є у ваших контактах" };

                var contact = new Contact
                {
                    OwnerUserId = currentUserId,
                    ContactUserId = request.ContactUserId,
                    DisplayName = request.DisplayName,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Contacts.Add(contact);
                await _context.SaveChangesAsync();

                var responseDto = new ContactResponse
                {
                    Id = contact.Id,
                    ContactUserId = contactUser.Id,
                    FirstName = contactUser.FirstName ?? "",
                    LastName = contactUser.LastName ?? "",
                    Email = contactUser.Email ?? "",
                    LlamaId = contactUser.LlamaId,
                    DisplayName = contact.DisplayName,
                    CreatedAt = contact.CreatedAt,
                    AvatarPath = contactUser.AvatarPath
                };

                return new ApiResponse<ContactResponse>
                {
                    Success = true,
                    Message = "Контакт успішно додано",
                    Data = responseDto
                };
            }
            catch (Exception ex)
            {
                return new ApiResponse<ContactResponse> { Success = false, Message = $"Помилка сервера: {ex.Message}" };
            }
        }

        public async Task<ApiResponse<List<ContactResponse>>> GetMyContactsAsync(string currentUserId)
        {
            try
            {
                var contacts = await _context.Contacts
                    .Where(c => c.OwnerUserId == currentUserId)
                    .Include(c => c.ContactUser)
                    .OrderBy(c => c.ContactUser.FirstName)
                    .ThenBy(c => c.ContactUser.LastName)
                    .Select(c => new ContactResponse
                    {
                        Id = c.Id,
                        ContactUserId = c.ContactUserId,
                        FirstName = c.ContactUser.FirstName ?? string.Empty,
                        LastName = c.ContactUser.LastName ?? string.Empty,
                        Email = c.ContactUser.Email ?? string.Empty,
                        LlamaId = c.ContactUser.LlamaId,
                        DisplayName = c.DisplayName,
                        CreatedAt = c.CreatedAt,
                        AvatarPath = c.ContactUser.AvatarPath
                    })
                    .ToListAsync();

                return new ApiResponse<List<ContactResponse>> { Success = true, Data = contacts };
            }
            catch (Exception ex)
            {
                return new ApiResponse<List<ContactResponse>> { Success = false, Message = $"Помилка: {ex.Message}" };
            }
        }

        public async Task<ApiResponse<object>> RemoveContactAsync(string currentUserId, string contactUserId)
        {
            try
            {
                var contact = await _context.Contacts
                    .FirstOrDefaultAsync(c => c.OwnerUserId == currentUserId && c.ContactUserId == contactUserId);

                if (contact == null)
                    return new ApiResponse<object> { Success = false, Message = "Контакт не знайдений" };

                _context.Contacts.Remove(contact);
                await _context.SaveChangesAsync();

                return new ApiResponse<object> { Success = true, Message = "Контакт успішно видалено" };
            }
            catch (Exception ex)
            {
                return new ApiResponse<object> { Success = false, Message = $"Помилка: {ex.Message}" };
            }
        }

        public async Task<ApiResponse<List<ContactSearchResponse>>> SearchUsersAsync(string currentUserId, string searchTerm)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(searchTerm) || searchTerm.Length < 2)
                    return new ApiResponse<List<ContactSearchResponse>> { Success = true, Data = new List<ContactSearchResponse>() };

                var userContacts = await _context.Contacts
                    .Where(c => c.OwnerUserId == currentUserId)
                    .Select(c => c.ContactUserId)
                    .ToListAsync();

                var searchTermLower = searchTerm.ToLower();

                var users = await _userManager.Users
                    .Where(u => u.Id != currentUserId &&
                               (u.Email != null && u.Email.ToLower().Contains(searchTermLower) ||
                                u.FirstName != null && u.FirstName.ToLower().Contains(searchTermLower) ||
                                u.LastName != null && u.LastName.ToLower().Contains(searchTermLower) ||
                                u.LlamaId != null && u.LlamaId.ToLower().Contains(searchTermLower)))
                    .OrderBy(u => u.FirstName)
                    .ThenBy(u => u.LastName)
                    .Select(u => new ContactSearchResponse
                    {
                        Id = u.Id ?? string.Empty,
                        FirstName = u.FirstName ?? string.Empty,
                        LastName = u.LastName ?? string.Empty,
                        Email = u.Email ?? string.Empty,
                        LlamaId = u.LlamaId,
                        IsContact = userContacts.Contains(u.Id ?? string.Empty),
                        AvatarPath = u.AvatarPath
                    })
                    .Take(20)
                    .ToListAsync();

                return new ApiResponse<List<ContactSearchResponse>> { Success = true, Data = users };
            }
            catch (Exception ex)
            {
                return new ApiResponse<List<ContactSearchResponse>> { Success = false, Message = $"Помилка пошуку: {ex.Message}" };
            }
        }
    }
}