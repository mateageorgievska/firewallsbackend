using Firewall.Clients;
using Firewall.Repositories;
using Firewall.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Identity.Web;
using Microsoft.IdentityModel.Tokens;
using Models;
using Models.Interfaces;
using Persistence;

DotNetEnv.Env.Load(); 

var builder = WebApplication.CreateBuilder(args);

// mongodb
var mongoSettings = builder.Configuration.GetSection("MongoDbSettings");
var mongoConnectionString = mongoSettings["ConnectionString"];
var mongoDatabaseName = mongoSettings["DatabaseName"];

builder.Services.AddSingleton<MongoDbContext>(sp =>
    new MongoDbContext(mongoConnectionString, mongoDatabaseName));

// env variables
var projects = new[] { "AFRICAP", "PROXIMA", "IFOD_SOFIBANQUE", "ADSL" };

var tenantId = Environment.GetEnvironmentVariable("AZURE_AD_TENANT_ID");
var clientId = Environment.GetEnvironmentVariable("AZURE_AD_CLIENT_ID");
var tokens = new Dictionary<string, string>();
foreach (var project in projects)
{
    tokens[$"{project}_TST"] = Environment.GetEnvironmentVariable($"{project}_DEV_TOKEN")
        ?? throw new Exception($"Missing env var {project}_DEV_TOKEN");
    tokens[$"{project}_PRD"] = Environment.GetEnvironmentVariable($"{project}_PROD_TOKEN")
        ?? throw new Exception($"Missing env var {project}_PROD_TOKEN");
}

builder.Services.AddSingleton(new HetznerTokens { Tokens = tokens });
// cors
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontEnd", builder =>
    {
        builder.WithOrigins("http://localhost:3000")
               .AllowAnyHeader()
               .AllowAnyMethod();
        //.AllowCredentials(); 
    });
});

// hetzner
builder.Services.AddHttpClient<IFirewallsRepository, FirewallsRepository>(client =>
{
    client.BaseAddress = new Uri("https://api.hetzner.cloud/v1/");

});

// repos
builder.Services.AddScoped<IFirewallRequestRepository, FirewallRequestRepository>();
builder.Services.AddSingleton<IUserRepository, UserRepository>();
builder.Services.AddSingleton<IApproverRepository, ApproverRepository>();


// email
builder.Services
    .AddOptions<EmailOptions>()
    .Bind(builder.Configuration.GetSection("Email"))
    .Validate(o => !string.IsNullOrWhiteSpace(o.ApiKey), "Email:ApiKey is required")
    .Validate(o => !string.IsNullOrWhiteSpace(o.SenderEmail), "Email:SenderEmail is required")
    .Validate(o => !string.IsNullOrWhiteSpace(o.BaseUrl), "Email:BaseUrl is required")
    .ValidateOnStart();

builder.Services.AddHttpClient<IEmailService, EmailClient>();
builder.Services.AddHttpClient("BpmnService", c =>
{
    c.BaseAddress = new Uri(builder.Configuration["BpmnService:BaseUrl"]!);
});
// azure ad
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = $"https://login.microsoftonline.com/{tenantId}";
        options.Audience = clientId;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = $"https://sts.windows.net/{tenantId}/",
            ValidateAudience = true,
            ValidAudience = clientId,
            ValidateLifetime = true
        };
    });

// controllers and swagger
builder.Services.AddControllers().AddDapr();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.WebHost.UseUrls("http://0.0.0.0:5000");

var app = builder.Build();
app.UseRouting();

app.UseCloudEvents();

app.MapSubscribeHandler(); 


if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}


app.UseCors("AllowFrontEnd");

app.UseAuthentication(); 
app.UseAuthorization();

app.MapControllers();

app.Run();
