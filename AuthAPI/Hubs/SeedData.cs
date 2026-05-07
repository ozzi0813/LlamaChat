using AuthAPI.Data;
using AuthAPI.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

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
                new ApplicationUser { FirstName = "Олександр", LastName = "Коваленко", Email = "alex@test.com", UserName = "alex@test.com", LlamaId = "alex_dev", PhoneNumber = "+380671112233", Bio = "Backend розробник (C#)." },
                new ApplicationUser { FirstName = "Марія", LastName = "Петренко", Email = "maria@test.com", UserName = "maria@test.com", LlamaId = "maria_ui", PhoneNumber = "+380934445566", Bio = "UI/UX Дизайнер." },
                new ApplicationUser { FirstName = "Андрій", LastName = "Сидоренко", Email = "andriy@test.com", UserName = "andriy@test.com", LlamaId = "andriy_qa", PhoneNumber = "+380507778899", Bio = "QA Automation." },
                new ApplicationUser { FirstName = "Олена", LastName = "Мельник", Email = "olena@test.com", UserName = "olena@test.com", LlamaId = "helena_pm", PhoneNumber = "+380631110022", Bio = "Project Manager." },
                new ApplicationUser { FirstName = "Ігор", LastName = "Шевченко", Email = "igor@test.com", UserName = "igor@test.com", LlamaId = "igor_dev", PhoneNumber = "+380995556677", Bio = "Frontend Lead (React)." },
                new ApplicationUser { FirstName = "Іван", LastName = "Ткаченко", Email = "ivan@test.com", UserName = "ivan@test.com", LlamaId = "ivan_devops", PhoneNumber = "+380661122334", Bio = "DevOps Engineer." },
                new ApplicationUser { FirstName = "Дар'я", LastName = "Лисенко", Email = "daria@test.com", UserName = "daria@test.com", LlamaId = "daria_hr", PhoneNumber = "+380503334455", Bio = "HR Manager." },
                new ApplicationUser { FirstName = "Сергій", LastName = "Бондар", Email = "serhiy@test.com", UserName = "serhiy@test.com", LlamaId = "serhiy_ceo", PhoneNumber = "+380679998877", Bio = "CEO & Founder." },
                new ApplicationUser { FirstName = "Наталія", LastName = "Кравчук", Email = "natalia@test.com", UserName = "natalia@test.com", LlamaId = "natalia_mark", PhoneNumber = "+380932221100", Bio = "Marketing Specialist." },
                new ApplicationUser { FirstName = "Павло", LastName = "Григоренко", Email = "pavlo@test.com", UserName = "pavlo@test.com", LlamaId = "pavlo_support", PhoneNumber = "+380687776655", Bio = "Customer Support." }
            };

            foreach (var u in users) await userManager.CreateAsync(u, "Password123!");

            var chats = new List<Chat>
            {
                new Chat { Name = "Команда Розробки", Description = "Обговорення коду", CreatedAt = DateTime.UtcNow.AddDays(-10) },
                new Chat { Name = "Дизайн Відділ", Description = "Макети та Figma", CreatedAt = DateTime.UtcNow.AddDays(-9) },
                new Chat { Name = "Кава-брейк", Description = "Неформальне спілкування", CreatedAt = DateTime.UtcNow.AddDays(-8) },
                new Chat { Name = "Маркетинг", Description = "Обговорення реклами", CreatedAt = DateTime.UtcNow.AddDays(-7) },
                new Chat { Name = "DevOps Alert", Description = "Моніторинг серверів", CreatedAt = DateTime.UtcNow.AddDays(-6) },
                new Chat { Name = "Олександр - Марія", Description = "Особистий чат", CreatedAt = DateTime.UtcNow.AddDays(-5) },
                new Chat { Name = "Олена - Сергій", Description = "Особистий чат", CreatedAt = DateTime.UtcNow.AddDays(-4) },
                new Chat { Name = "Спорт та Здоров'я", Description = "Обговорення тренувань", CreatedAt = DateTime.UtcNow.AddDays(-3) },
                new Chat { Name = "Книжковий клуб", Description = "Що почитати", CreatedAt = DateTime.UtcNow.AddDays(-2) },
                new Chat { Name = "Ідеї для проекту", Description = "Брейншторм", CreatedAt = DateTime.UtcNow.AddDays(-1) }
            };
            context.Chats.AddRange(chats);
            await context.SaveChangesAsync();

            for (int i = 0; i < 10; i++)
            {
                context.ChatUsers.Add(new ChatUser { ChatId = chats[i].Id, UserId = users[i].Id, JoinedAt = DateTime.UtcNow });
                context.ChatUsers.Add(new ChatUser { ChatId = chats[i].Id, UserId = users[(i + 1) % 10].Id, JoinedAt = DateTime.UtcNow });
            }
            await context.SaveChangesAsync();

            var messages = new List<ChatMessage>();
            for (int i = 0; i < 15; i++)
            {
                messages.Add(new ChatMessage
                {
                    ChatId = chats[i % 10].Id,
                    UserId = users[i % 10].Id,
                    Content = $"Тестове повідомлення №{i + 1} у чаті. Як ваші справи?",
                    SentAt = DateTime.UtcNow.AddMinutes(-100 + i),
                    IsDeleted = false
                });
            }
            context.ChatMessages.AddRange(messages);
            await context.SaveChangesAsync();

            for (int i = 0; i < 10; i++)
            {
                context.FileAttachments.Add(new FileAttachment
                {
                    MessageId = messages[i].Id,
                    UserId = users[i].Id,
                    FileName = $"document_{i + 1}.pdf",
                    FilePath = $"uploads/document_{i + 1}.pdf",
                    FileSize = 1024 * (i + 1),
                    UploadedAt = DateTime.UtcNow.AddMinutes(-50 + i)
                });
            }

            for (int i = 0; i < 10; i++)
            {
                context.MessageReads.Add(new MessageRead
                {
                    MessageId = messages[i].Id,
                    UserId = users[(i + 1) % 10].Id,
                    ReadAt = DateTime.UtcNow.AddMinutes(-40 + i)
                });
            }

            for (int i = 0; i < 10; i++)
            {
                context.HiddenMessages.Add(new HiddenMessage
                {
                    MessageId = messages[i].Id,
                    UserId = users[i].Id,
                    HiddenAt = DateTime.UtcNow.AddMinutes(-30 + i)
                });
            }
            for (int i = 0; i < 10; i++)
            {
                context.MessageTags.Add(new MessageTag
                {
                    MessageId = messages[i].Id,
                    TaggedUserId = users[(i + 1) % 10].Id 
                });
            }
            for (int i = 0; i < 10; i++)
            {
                context.Contacts.Add(new Contact
                {
                    OwnerUserId = users[i].Id,
                    ContactUserId = users[(i + 1) % 10].Id,
                    DisplayName = $"Мій колега {users[(i + 1) % 10].FirstName}",
                    CreatedAt = DateTime.UtcNow.AddDays(-1)
                });
            }

            await context.SaveChangesAsync();
        }
    }
}