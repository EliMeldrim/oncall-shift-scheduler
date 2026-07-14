using Microsoft.EntityFrameworkCore;
using OnCallScheduler.Api.Data;
using OnCallScheduler.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<SchedulerDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default") ?? "Data Source=scheduler.db"));

builder.Services.AddSingleton<SchedulingService>();

var app = builder.Build();

// Create the SQLite database on first run (demo-friendly; swap for migrations in production).
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<SchedulerDbContext>().Database.EnsureCreated();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();

app.Run();
