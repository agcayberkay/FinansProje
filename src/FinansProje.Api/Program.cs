using FinansProje.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Connection string şifre içerdiği için appsettings'te değil:
// lokalde user-secrets, Docker'da ConnectionStrings__Default ortam değişkeni.
var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("'ConnectionStrings:Default' ayarı bulunamadı.");

builder.Services.AddInfrastructure(connectionString);

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
