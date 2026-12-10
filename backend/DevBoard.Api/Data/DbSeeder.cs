using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DevBoard.Api.Data;

public static class DbSeeder
{
    public const string DemoEmail = "demo@devboard.local";
    public const string DemoPassword = "Demo1234";

    public static async Task SeedAsync(IServiceProvider services)
    {
        var users = services.GetRequiredService<UserManager<AppUser>>();
        var db = services.GetRequiredService<AppDbContext>();

        var user = await users.FindByEmailAsync(DemoEmail);
        if (user is null)
        {
            user = new AppUser
            {
                Email = DemoEmail,
                UserName = DemoEmail,
                DisplayName = "Demo User",
                EmailConfirmed = true,
            };

            var result = await users.CreateAsync(user, DemoPassword);
            if (!result.Succeeded)
            {
                return;
            }
        }

        if (await db.Tasks.AnyAsync(task => task.UserId == user.Id))
        {
            return;
        }

        var now = DateTime.UtcNow;

        db.Tasks.AddRange(
            new TaskItem
            {
                UserId = user.Id,
                Title = "Diseñar el tablero de tareas",
                Description = "Definir columnas, estados y jerarquía visual.",
                Status = TaskItemStatus.Done,
                Priority = TaskPriority.High,
                CompletedAtUtc = now.AddDays(-3),
                CreatedAtUtc = now.AddDays(-6),
                UpdatedAtUtc = now.AddDays(-3),
            },
            new TaskItem
            {
                UserId = user.Id,
                Title = "Implementar autenticación JWT",
                Description = "Access token + refresh token con rotación y revocación.",
                Status = TaskItemStatus.Done,
                Priority = TaskPriority.High,
                CompletedAtUtc = now.AddDays(-1),
                CreatedAtUtc = now.AddDays(-4),
                UpdatedAtUtc = now.AddDays(-1),
            },
            new TaskItem
            {
                UserId = user.Id,
                Title = "Agregar filtros y paginación",
                Description = "Filtrar por estado, prioridad y texto.",
                Status = TaskItemStatus.InProgress,
                Priority = TaskPriority.Medium,
                DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2)),
                CreatedAtUtc = now.AddDays(-2),
                UpdatedAtUtc = now.AddHours(-5),
            },
            new TaskItem
            {
                UserId = user.Id,
                Title = "Escribir tests de integración",
                Description = "Cubrir registro, login, refresh y CRUD de tareas.",
                Status = TaskItemStatus.Todo,
                Priority = TaskPriority.High,
                DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(4)),
                CreatedAtUtc = now.AddDays(-1),
                UpdatedAtUtc = now.AddDays(-1),
            },
            new TaskItem
            {
                UserId = user.Id,
                Title = "Configurar despliegue con Docker",
                Description = "Postgres + API + frontend servido por Nginx.",
                Status = TaskItemStatus.Todo,
                Priority = TaskPriority.Low,
                DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(7)),
            });

        await db.SaveChangesAsync();
    }
}


