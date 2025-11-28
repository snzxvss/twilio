using TwilioWhatsApp.Models;
using TwilioWhatsApp.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers();

// Configure Twilio settings
builder.Services.Configure<TwilioSettings>(
    builder.Configuration.GetSection("Twilio")
);

// Configure Ngrok settings
builder.Services.Configure<NgrokSettings>(
    builder.Configuration.GetSection("Ngrok")
);

// Register ngrok hosted service
builder.Services.AddHostedService<NgrokService>();

// Add Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Note: HTTPS redirection disabled for ngrok compatibility
// app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
