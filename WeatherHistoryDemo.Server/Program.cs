using WeatherHistoryDemo.Server.Configuration;
using WeatherHistoryDemo.Server.Repositories;
using WeatherHistoryDemo.Server.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

builder.Services.AddOptions<OpenMeteoOptions>()
    .Bind(builder.Configuration.GetSection(OpenMeteoOptions.SectionName))
    .Validate(options => Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out _),
        "OpenMeteo:BaseUrl must be a valid absolute URL.")
    .Validate(options => options.Latitude is >= -90 and <= 90,
        "OpenMeteo:Latitude must be between -90 and 90.")
    .Validate(options => options.Longitude is >= -180 and <= 180,
        "OpenMeteo:Longitude must be between -180 and 180.")
    .Validate(options => options.TimeoutSeconds > 0,
        "OpenMeteo:TimeoutSeconds must be greater than zero.")
    .ValidateOnStart();

builder.Services.AddCors(options =>
{
    options.AddPolicy("WeatherUi", policy =>
    {
        var origins = builder.Configuration
            .GetSection("CorsOrigins")
            .Get<string[]>() ?? [];

        policy.WithOrigins(origins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services.AddScoped<IDateParser, DateParser>();
builder.Services.AddScoped<IWeatherRepository, WeatherRepository>();
builder.Services.AddScoped<IWeatherService, WeatherService>();

builder.Services.AddHttpClient("OpenMeteo", (serviceProvider, client) =>
{
    var options = serviceProvider
        .GetRequiredService<Microsoft.Extensions.Options.IOptions<OpenMeteoOptions>>()
        .Value;
    client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("WeatherHistoryDemo/1.0");
});

var app = builder.Build();

app.UseDefaultFiles();
app.MapStaticAssets();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseCors("WeatherUi");

app.UseAuthorization();

app.MapControllers();

app.MapFallbackToFile("/index.html");

app.Run();
