using LunchDeliveryManagement.Api.Configuration;
using LunchDeliveryManagement.Api.Endpoints;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Info.Title = "Lunch Delivery Management API";
        document.Info.Description = "Manages lunch subscriptions and the deliveries registered for each one.";
        return Task.CompletedTask;
    });
});
builder.Services.AddProblemDetails();
builder.Services.AddValidation();

builder.ResolveDependencies();

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options => options.WithTitle("Lunch Delivery Management API"));
}

app.UseHttpsRedirection();

app.MapSubscriptionEndpoints();

app.Run();
