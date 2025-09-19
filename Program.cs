using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using MinhaApiLivros.Data;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Adiciona o contexto em memória
builder.Services.AddDbContext<ApiDbContext>(options =>
    options.UseInMemoryDatabase("MinhaApiDB"));

// Adiciona suporte a controllers
builder.Services.AddControllers();

// Configura Swagger para documentação
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    //Define informações de apresentação da API no swagger
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Projeto de API de Livros - Iuri Batista", Version = "v1" });

    // Configura JWT Bearer no Swagger, inclusive com informações de como usar o token
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Digite 'Bearer {seu_token}' para autenticação"
    });

    // Adiciona o requerimento de segurança
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference 
                { 
                    Type = ReferenceType.SecurityScheme, 
                    Id = "Bearer" 
                }
            },
            new string[] {}
        }
    });
});

// Configuração básica de autenticação JWT
var key = Encoding.ASCII.GetBytes("MinhaChaveSecretaMuitoSegura123!");
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false;
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(key),
        ValidateIssuer = false,
        ValidateAudience = false
    };
});

builder.Services.AddAuthorization();

// Chave secreta, cria e valida tokens jwt. *Em produção essa chave deveria vir de variáveis de ambiente!
builder.Configuration["JwtKey"] = "MinhaChaveSecretaMuitoSegura123!";

var app = builder.Build();

// Middleware
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Redireciona para utilizar https
//app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
