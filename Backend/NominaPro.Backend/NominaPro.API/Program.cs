using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;
using NominaPro.API.Entities;
using NominaPro.API.Repositories;
using NominaPro.API.Repositories.Interfaces;
using NominaPro.API.Services;
using NominaPro.API.Services.Interfaces;
using NominaPro.API.Settings;
using Scalar.AspNetCore;
using NominaPro.API.Services.Nomina;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// 1. Serialización global de decimal a Decimal128 para MongoDB
BsonSerializer.RegisterSerializer(new DecimalSerializer(BsonType.Decimal128));
BsonSerializer.RegisterSerializer(new NullableSerializer<decimal>(new DecimalSerializer(BsonType.Decimal128)));

// 2. Configuración de MongoDB
builder.Services.Configure<MongoDbSettings>(
    builder.Configuration.GetSection("MongoDbSettings"));

builder.Services.AddSingleton<IMongoClient>(sp =>
{
    var settings = sp.GetRequiredService<IOptions<MongoDbSettings>>().Value;
    return new MongoClient(settings.ConnectionString);
});

builder.Services.AddSingleton<IMongoDatabase>(sp =>
{
    var settings = sp.GetRequiredService<IOptions<MongoDbSettings>>().Value;
    var client = sp.GetRequiredService<IMongoClient>();
    return client.GetDatabase(settings.DatabaseName);
});

// 3. Configuración de Autenticación JWT
builder.Services.Configure<JwtSettings>(
    builder.Configuration.GetSection("JwtSettings"));

var jwtSettings = builder.Configuration.GetSection("JwtSettings").Get<JwtSettings>()!;
if (string.IsNullOrWhiteSpace(jwtSettings?.SecretKey) || Encoding.UTF8.GetByteCount(jwtSettings.SecretKey) < 32)
    throw new InvalidOperationException("Configure JwtSettings:SecretKey con una clave privada de al menos 32 bytes.");
var key = Encoding.UTF8.GetBytes(jwtSettings.SecretKey);

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings.Issuer,
        ValidAudience = jwtSettings.Audience,
        IssuerSigningKey = new SymmetricSecurityKey(key)
    };
});

builder.Services.AddAuthorization();

// 4. Inyección de Dependencias (Repositorios y Servicios)
builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();
builder.Services.AddScoped<IBaseRepository<Departamento>>(sp =>
    new BaseRepository<Departamento>(sp.GetRequiredService<IMongoDatabase>(), "departamentos"));
builder.Services.AddScoped<IBaseRepository<TipoPermiso>>(sp =>
    new BaseRepository<TipoPermiso>(sp.GetRequiredService<IMongoDatabase>(), "tiposPermiso"));
builder.Services.AddScoped<IBaseRepository<TipoHoraExtra>>(sp =>
    new BaseRepository<TipoHoraExtra>(sp.GetRequiredService<IMongoDatabase>(), "tiposHoraExtra"));
builder.Services.AddScoped<IBaseRepository<MotivoLiquidacion>>(sp =>
    new BaseRepository<MotivoLiquidacion>(sp.GetRequiredService<IMongoDatabase>(), "motivosLiquidacion"));
builder.Services.AddScoped<IBaseRepository<Feriado>>(sp =>
    new BaseRepository<Feriado>(sp.GetRequiredService<IMongoDatabase>(), "feriados"));
builder.Services.AddScoped<IBaseRepository<ParametroLey>>(sp =>
    new BaseRepository<ParametroLey>(sp.GetRequiredService<IMongoDatabase>(), "parametrosLey"));

builder.Services.AddScoped<IEmpleadoRepository, EmpleadoRepository>();
builder.Services.AddScoped<IEmpleadoService, EmpleadoService>();
builder.Services.AddScoped<IUsuarioService, UsuarioService>();
builder.Services.AddScoped<ICatalogoService, CatalogoService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IMarcaAsistenciaRepository, MarcaAsistenciaRepository>();
builder.Services.AddScoped<IAsistenciaService, AsistenciaService>();
builder.Services.AddScoped<ISolicitudRepository, SolicitudRepository>();
builder.Services.AddScoped<ISolicitudConsultaService, SolicitudConsultaService>();
builder.Services.AddScoped<ISolicitudService, SolicitudService>();
builder.Services.AddScoped<DataSeederService>();
builder.Services.AddScoped<NominaService>();
builder.Services.AddScoped<NominaRepository>();
builder.Services.AddSingleton<AlmacenComprobantes>();

// 5. CORS para Angular
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngular", policy =>
    {
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

// Ejecutar sembrado inicial de datos en MongoDB
using (var scope = app.Services.CreateScope())
{
    var seeder = scope.ServiceProvider.GetRequiredService<DataSeederService>();
    await seeder.SeedAsync();
    await scope.ServiceProvider.GetRequiredService<NominaRepository>().PrepararAsync();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();
app.UseCors("AllowAngular");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();