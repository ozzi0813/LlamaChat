using AuthAPI.Data;
using AuthAPI.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AuthAPI.Data
{
    public static class SeedData
    {
        public static async Task Initialize(IServiceProvider serviceProvider)
        {
            using var context = new ApplicationDbContext(
                serviceProvider.GetRequiredService<DbContextOptions<ApplicationDbContext>>());
            var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            if (await context.Users.AnyAsync()) return;

            var users = new List<ApplicationUser>
            {
                new ApplicationUser { FirstName = "Олександр", LastName = "Коваленко", Email = "alex@test.com", UserName = "alex@test.com", LlamaId = "alex_dev", PhoneNumber = "+380671112233", Bio = "Backend розробник." },
                new ApplicationUser { FirstName = "Марія", LastName = "Петренко", Email = "maria@test.com", UserName = "maria@test.com", LlamaId = "maria_ui", PhoneNumber = "+380934445566", Bio = "UI/UX Дизайнер." },
                new ApplicationUser { FirstName = "Андрій", LastName = "Сидоренко", Email = "andriy@test.com", UserName = "andriy@test.com", LlamaId = "andriy_qa", PhoneNumber = "+380507778899", Bio = "QA Automation." },
                new ApplicationUser { FirstName = "Олена", LastName = "Мельник", Email = "olena@test.com", UserName = "olena@test.com", LlamaId = "helena_pm", PhoneNumber = "+380631110022", Bio = "Project Manager." },
                new ApplicationUser { FirstName = "Ігор", LastName = "Шевченко", Email = "igor@test.com", UserName = "igor@test.com", LlamaId = "igor_dev", PhoneNumber = "+380995556677", Bio = "Frontend Lead." }
            };

            foreach (var u in users) await userManager.CreateAsync(u, "Password123!");

            var devChat = new Chat { Name = "🚀 Команда Розробки", CreatedAt = DateTime.UtcNow };
            var coffeeChat = new Chat { Name = "☕ Кава-брейк", CreatedAt = DateTime.UtcNow };
            context.Chats.AddRange(devChat, coffeeChat);
            await context.SaveChangesAsync();

            foreach (var u in users)
            {
                context.ChatUsers.Add(new ChatUser { ChatId = devChat.Id, UserId = u.Id, JoinedAt = DateTime.UtcNow });
                context.ChatUsers.Add(new ChatUser { ChatId = coffeeChat.Id, UserId = u.Id, JoinedAt = DateTime.UtcNow });
            }
            await context.SaveChangesAsync();

            var m1 = new ChatMessage
            {
                ChatId = devChat.Id,
                UserId = users[0].Id,
                Content = "Привіт! Я видалив це повідомлення для себе.",
                SentAt = DateTime.UtcNow.AddMinutes(-20)
            };
            var m2 = new ChatMessage
            {
                ChatId = devChat.Id,
                UserId = users[4].Id, // Від Ігоря
                Content = $"@{users[0].LlamaId}, прийнято!",
                SentAt = DateTime.UtcNow.AddMinutes(-10)
            };
            context.ChatMessages.AddRange(m1, m2);
            await context.SaveChangesAsync();

            context.MessageTags.Add(new MessageTag { MessageId = m2.Id, TaggedUserId = users[0].Id });


            context.HiddenMessages.Add(new HiddenMessage { MessageId = m1.Id, UserId = users[0].Id, HiddenAt = DateTime.UtcNow });

            context.MessageReads.Add(new MessageRead { MessageId = m1.Id, UserId = users[1].Id, ReadAt = DateTime.UtcNow });
            context.MessageReads.Add(new MessageRead { MessageId = m1.Id, UserId = users[2].Id, ReadAt = DateTime.UtcNow });

            context.FileAttachments.Add(new FileAttachment
            {
                MessageId = m2.Id,
                UserId = users[4].Id,
                FileName = "task.png",
                FilePath = "uploads/task.png",
                FileSize = 2048
            });

            for (int i = 1; i < users.Count; i++)
            {
                context.Contacts.Add(new Contact { OwnerUserId = users[0].Id, ContactUserId = users[i].Id, CreatedAt = DateTime.UtcNow });
                context.Contacts.Add(new Contact { OwnerUserId = users[i].Id, ContactUserId = users[0].Id, CreatedAt = DateTime.UtcNow });
            }

            await context.SaveChangesAsync();
        }
    }
}