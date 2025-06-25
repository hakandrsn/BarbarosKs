using Microsoft.EntityFrameworkCore;
using BarbarosKs.Infrastructure.Data;


var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<GameDbContext>(options =>
    options.UseNpgsql(connectionString));

// Diğer servisler...
builder.Services.AddControllers();
// ... Swagger/OpenAPI, Authentication vb.

var app = builder.Build();

app.UseHttpsRedirection();
app.UseAuthentication(); // Önce kimlik doğrulama
app.UseAuthorization();  // Sonra yetkilendirme
app.MapControllers();
app.Run();