var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/sales/ping", () => Results.Ok(new { service = "sales-api", message = "Hi Sales API here, Sample API" }));

app.Run();
