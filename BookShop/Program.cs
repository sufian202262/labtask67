using System;
using BookShop.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// EF Core DbContext registration
builder.Services.AddDbContext<BookShop.Data.AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sql => sql.EnableRetryOnFailure(maxRetryCount: 5, maxRetryDelay: TimeSpan.FromSeconds(10), errorNumbersToAdd: null)
    )
);

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

// Health check
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

// Ensure database is created (lab-friendly; avoids needing migrations)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    // Apply pending migrations
    db.Database.Migrate();
    // Seed sample data for screenshots if none exist
    if (!db.Books.Any())
    {
        db.Books.AddRange(
            new BookShop.Models.Book { BookId = 1, Title = "Clean Code", Author = "Robert C. Martin", Price = 39.99m },
            new BookShop.Models.Book { BookId = 2, Title = "The Pragmatic Programmer", Author = "Andrew Hunt", Price = 44.50m },
            new BookShop.Models.Book { BookId = 3, Title = "Design Patterns", Author = "Erich Gamma", Price = 49.00m }
        );
        db.SaveChanges();
    }
}

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
