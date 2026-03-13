using Dapper;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Oralink.DTOs.Dashboard;
using Oralink.Services;
using System.ComponentModel;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

//////////////////////////////////////////////////////////////
// Services
//////////////////////////////////////////////////////////////

builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<JwtService>();
builder.Services.AddScoped<IPatientFileService, PatientFileService>();

//////////////////////////////////////////////////////////////
// JWT Authentication
//////////////////////////////////////////////////////////////

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            ValidIssuer = builder.Configuration["JwtSettings:Issuer"],
            ValidAudience = builder.Configuration["JwtSettings:Audience"],

            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(
                    builder.Configuration["JwtSettings:Key"]!
                ))
        };
    });

//////////////////////////////////////////////////////////////
// Swagger
//////////////////////////////////////////////////////////////

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(c =>
{
    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Enter ONLY your token"
    });

    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            new string[] {}
        }
    });
});

//////////////////////////////////////////////////////////////
// Controllers + JSON + DateOnly
//////////////////////////////////////////////////////////////

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(
            new System.Text.Json.Serialization.JsonStringEnumConverter());

        options.JsonSerializerOptions.Converters.Add(
            new DateOnlyJsonConverter());

        options.JsonSerializerOptions.Converters.Add(new Oralink.Services.DateTimeConverter());

    })
    .AddMvcOptions(options =>
    {
        options.ModelBinderProviders.Insert(
            0,
            new DateOnlyModelBinderProvider());
    });

//////////////////////////////////////////////////////////////
// Dapper DateOnly
//////////////////////////////////////////////////////////////

SqlMapper.AddTypeHandler(new DateOnlyTypeHandler());

//////////////////////////////////////////////////////////////
// CORS (IMPORTANT)
//////////////////////////////////////////////////////////////

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy
            .SetIsOriginAllowed(origin => true)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

//////////////////////////////////////////////////////////////
// File upload limit
//////////////////////////////////////////////////////////////

builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 104857600;
});

//////////////////////////////////////////////////////////////
// Database
//////////////////////////////////////////////////////////////

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

//////////////////////////////////////////////////////////////
// Build app
//////////////////////////////////////////////////////////////
builder.Services.AddScoped<IUserService, UserService>();
/****///*******/////*****/***9
builder.Services.AddScoped<IDashboardService, DashboardService>();

//*******/////
builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles);
//***
builder.Services.AddScoped<DashboardService>();
builder.Services.AddScoped<IUserService, UserService>();


var app = builder.Build();

//////////////////////////////////////////////////////////////
// Middleware order (VERY IMPORTANT)
//////////////////////////////////////////////////////////////

app.UseSwagger();
app.UseSwaggerUI();

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseRouting();
app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        context.Response.StatusCode = 500;
        context.Response.ContentType = "text/plain";

        var error = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>();

        if (error != null)
            await context.Response.WriteAsync(error.Error.ToString());
    });
});

app.UseCors("AllowAll"); // MUST be here

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();