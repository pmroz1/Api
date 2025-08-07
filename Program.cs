using FluentValidation;
using MediatR;
using StarboundHorizons.Application.Mappings;
using StarboundHorizons.Infrastructure;
using StarboundHorizons.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngularApp", policy =>
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials()
    );
});

builder.Services.AddMediatR(cfg => 
    cfg.RegisterServicesFromAssembly(typeof(StarboundHorizons.Application.Features.Players.Queries.GetPlayerQuery).Assembly));

builder.Services.AddAutoMapper(typeof(MappingProfile));

builder.Services.AddValidatorsFromAssembly(typeof(StarboundHorizons.Application.Features.Players.Commands.CreatePlayerCommand).Assembly);

builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddHostedService<GameTickService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseCors("AllowAngularApp");

app.UseAuthorization();

app.MapControllers();

app.Run();
