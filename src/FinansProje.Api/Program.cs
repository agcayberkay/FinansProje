using System.Text.Json.Serialization;
using FinansProje.Api.ExceptionHandling;
using FinansProje.Application;
using FinansProje.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Connection string şifre içerdiği için appsettings'te değil:
// lokalde user-secrets, Docker'da ConnectionStrings__Default ortam değişkeni.
var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("'ConnectionStrings:Default' ayarı bulunamadı.");

builder.Services.AddApplication();
builder.Services.AddInfrastructure(connectionString);

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddControllers()
    .AddJsonOptions(o =>
    {
        // Enum'lar JSON'da da sayı değil okunabilir metin: "Active", "Completed".
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        // Tutar "1250.50" gibi string olarak da gönderilebilir: JS number (double) hassasiyet kaybını önler.
        o.JsonSerializerOptions.NumberHandling = JsonNumberHandling.AllowReadingFromString;
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();

// Integration testlerde WebApplicationFactory<Program> için.
public partial class Program;
