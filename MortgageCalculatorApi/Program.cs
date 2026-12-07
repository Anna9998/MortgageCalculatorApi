using MortgageApi.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// наши сервисы
builder.Services.AddSingleton<ProgramService>();
builder.Services.AddSingleton<MortgageValidator>();
builder.Services.AddSingleton<MortgageCalculator>();
builder.Services.AddHttpClient<RateService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(10);
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();